"use client";

import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useMemo, useRef, useSyncExternalStore } from "react";
import { ApiError } from "@/shared/api/errors";
import { useOrdersHub } from "@/shared/hooks/useOrdersHub";
import { UNDO_COLLECT_SECONDS } from "@/shared/lib/orders";
import { fetchGuestOrder, type GuestOrder } from "../api/guestApi";

import { demoRequest } from "@/features/demo/api/demoApi";

const POLL_MS = 15000;
const guestKey = (token: string, demo: boolean) => ["guest", token, demo];

export type GuestProblem = "invalid" | "offline" | "temporary" | null;

const subscribeOnline = (notify: () => void) => {
  window.addEventListener("online", notify);
  window.addEventListener("offline", notify);
  return () => {
    window.removeEventListener("online", notify);
    window.removeEventListener("offline", notify);
  };
};

/** Live order state: SignalR when connected, a 15-second poll as the safety net. Older revisions are ignored. */
export function useGuestOrder(token: string, demo = false) {
  const client = useQueryClient();
  const key = useMemo(() => guestKey(token, demo), [token, demo]);
  const collectedSince = useRef<number | undefined>(undefined);

  const query = useQuery({
    queryKey: guestKey(token, demo),
    queryFn: async () => {
      const next = await (demo ? demoRequest<GuestOrder>(`guest/orders/${token}`) : fetchGuestOrder(token));
      const previous = client.getQueryData<GuestOrder>(guestKey(token, demo));
      return previous && next.revision < previous.revision ? previous : next;
    },
    refetchOnWindowFocus: true,
    // A following guest's page stays awake in the background; READY must still be noticed there.
    refetchIntervalInBackground: true,
    refetchInterval: (current) => {
      const { data, error } = current.state;
      if (error instanceof ApiError && error.status === 404) return false;
      if (demo) return 3000;
      // Other orders change the queue without changing this order's revision.
      if (data?.status === "PREPARING") return 3000;
      if (data?.status === "CANCELLED") return false;
      // Collection can still be undone at the counter, so keep watching until that window has passed.
      if (data?.status === "COLLECTED") {
        const since = collectedSince.current;
        return since !== undefined && Date.now() - since > UNDO_COLLECT_SECONDS * 1000 ? false : POLL_MS;
      }
      return POLL_MS;
    },
  });

  const order = query.data;
  const status = order?.status;

  useEffect(() => {
    if (status !== "COLLECTED") collectedSince.current = undefined;
    else collectedSince.current ??= Date.now();
  }, [status]);

  const online = useSyncExternalStore(
    subscribeOnline,
    () => navigator.onLine,
    () => true,
  );
  const invalid = query.error instanceof ApiError && query.error.status === 404;

  useEffect(() => {
    if (!demo || typeof BroadcastChannel === "undefined") return;
    const channel = new BroadcastChannel("qubell-demo");
    channel.onmessage = () => {
      void client.invalidateQueries({ queryKey: key });
    };
    return () => channel.close();
  }, [demo, client, key]);

  useOrdersHub({
    enabled: !demo && Boolean(order) && !invalid && status !== "CANCELLED",
    join: ["FollowOrder", token],
    onChanged: (orderId, revision) => {
      const current = client.getQueryData<GuestOrder>(key);
      if (!current || (orderId === current.orderId ? revision > current.revision : current.status === "PREPARING")) {
        void client.invalidateQueries({ queryKey: key });
      }
    },
    onQueueChanged: () => {
      const current = client.getQueryData<GuestOrder>(key);
      if (!current || current.status === "PREPARING") void client.invalidateQueries({ queryKey: key });
    },
    onSync: () => {
      void client.invalidateQueries({ queryKey: key });
    },
  });

  let problem: GuestProblem = null;
  if (invalid) problem = "invalid";
  else if (!online) problem = "offline";
  else if (query.isError) problem = "temporary";

  return {
    order: invalid ? undefined : order,
    problem,
    checking: query.isFetching,
    retry: () => void query.refetch(),
  };
}

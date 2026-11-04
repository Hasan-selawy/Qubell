"use client";

import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useSyncExternalStore } from "react";
import { ApiError } from "@/shared/api/errors";
import { useOrdersHub } from "@/shared/hooks/useOrdersHub";
import { UNDO_COLLECT_SECONDS } from "@/shared/lib/orders";
import { fetchGuestOrder, type GuestOrder } from "../api/guestApi";

const POLL_MS = 15000;
const guestKey = (token: string) => ["guest", token];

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
export function useGuestOrder(token: string) {
  const client = useQueryClient();
  const key = guestKey(token);
  const collectedSince = useRef<number | undefined>(undefined);

  const query = useQuery({
    queryKey: guestKey(token),
    queryFn: async () => {
      const next = await fetchGuestOrder(token);
      const previous = client.getQueryData<GuestOrder>(guestKey(token));
      return previous && next.revision < previous.revision ? previous : next;
    },
    refetchOnWindowFocus: true,
    refetchInterval: (current) => {
      const { data, error } = current.state;
      if (error instanceof ApiError && error.status === 404) return false;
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

  useOrdersHub({
    enabled: Boolean(order) && !invalid && status !== "CANCELLED",
    join: ["FollowOrder", token],
    onChanged: (_orderId, revision) => {
      const current = client.getQueryData<GuestOrder>(key);
      if (!current || revision > current.revision) void client.invalidateQueries({ queryKey: key });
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

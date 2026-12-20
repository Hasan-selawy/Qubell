"use client";

import { useEffect, useRef, useState } from "react";
import { createOrdersConnection } from "@/shared/api/signalr";

export type HubState = "connecting" | "live" | "offline";

interface Options {
  enabled: boolean;
  /** The hub method that joins this client's group, with its argument list. */
  join: readonly [method: "FollowOrder" | "JoinBranch" | "JoinRestaurant", ...args: string[]];
  onChanged: (orderId: string, revision: number) => void;
  onQueueChanged?: () => void;
  /** Runs when the connection joins (initial or reconnect) and when the tab becomes visible while live. */
  onSync?: () => void;
}

const RECONNECT_RETRY_MS = 3000;

/** Live group membership. Polling in the caller remains the safety net whenever this is not "live". */
export function useOrdersHub({ enabled, join, onChanged, onQueueChanged, onSync }: Options): HubState {
  const [state, setState] = useState<HubState>("connecting");
  const changedRef = useRef(onChanged);
  const queueChangedRef = useRef(onQueueChanged);
  const syncRef = useRef(onSync);
  useEffect(() => {
    changedRef.current = onChanged;
    queueChangedRef.current = onQueueChanged;
    syncRef.current = onSync;
  });
  const key = join.join(":");

  useEffect(() => {
    if (!enabled) return;
    let stopped = false;
    let live = false;
    let retry: ReturnType<typeof setTimeout> | undefined;
    let current: Awaited<ReturnType<typeof createOrdersConnection>> | undefined;
    const [method, ...args] = key.split(":") as [string, ...string[]];

    async function enter(connection: NonNullable<typeof current>) {
      const accepted = await connection.invoke<boolean>(method, ...args);
      if (stopped) return;
      live = accepted;
      setState(accepted ? "live" : "offline");
      if (accepted) syncRef.current?.();
      else await connection.stop();
    }

    function scheduleRetry() {
      clearTimeout(retry);
      retry = setTimeout(() => void open(), RECONNECT_RETRY_MS);
    }

    async function open() {
      clearTimeout(retry);
      retry = undefined;
      try {
        const connection = await createOrdersConnection();
        if (stopped) return;
        current = connection;
        connection.on("Changed", (orderId: string, revision: number) => changedRef.current(orderId, revision));
        connection.on("QueueChanged", () => queueChangedRef.current?.());
        connection.onreconnecting(() => {
          live = false;
          setState("connecting");
        });
        connection.onreconnected(() => void enter(connection).catch(() => connection.stop()));
        connection.onclose(() => {
          if (stopped) return;
          live = false;
          setState("offline");
          scheduleRetry();
        });
        await connection.start();
        if (stopped) {
          await connection.stop();
          return;
        }
        await enter(connection);
      } catch {
        if (stopped) return;
        live = false;
        setState("offline");
        await current?.stop().catch(() => undefined);
        if (!stopped) scheduleRetry();
      }
    }

    function resumeNow() {
      if (stopped) return;
      if (live) {
        syncRef.current?.();
      } else if (retry !== undefined) {
        clearTimeout(retry);
        retry = undefined;
        void open();
      }
    }

    function onVisibility() {
      if (document.visibilityState === "visible") resumeNow();
    }

    window.addEventListener("online", resumeNow);
    document.addEventListener("visibilitychange", onVisibility);
    void open();
    return () => {
      stopped = true;
      live = false;
      clearTimeout(retry);
      window.removeEventListener("online", resumeNow);
      document.removeEventListener("visibilitychange", onVisibility);
      void current?.stop().catch(() => undefined);
    };
  }, [enabled, key]);

  return enabled ? state : "offline";
}

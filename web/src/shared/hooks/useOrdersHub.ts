"use client";

import { useEffect, useRef, useState } from "react";
import { createOrdersConnection } from "@/shared/api/signalr";

export type HubState = "connecting" | "live" | "offline";

interface Options {
  enabled: boolean;
  /** The hub method that joins this client's group, with its argument list. */
  join: readonly [method: "FollowOrder" | "JoinBranch", ...args: string[]];
  onChanged: (orderId: string, revision: number) => void;
}

/** Live group membership. Polling in the caller remains the safety net whenever this is not "live". */
export function useOrdersHub({ enabled, join, onChanged }: Options): HubState {
  const [state, setState] = useState<HubState>("connecting");
  const handler = useRef(onChanged);
  useEffect(() => {
    handler.current = onChanged;
  });
  const key = join.join(":");

  useEffect(() => {
    if (!enabled) return;
    let stopped = false;
    let retry: ReturnType<typeof setTimeout> | undefined;
    let current: Awaited<ReturnType<typeof createOrdersConnection>> | undefined;
    const [method, ...args] = key.split(":") as [string, ...string[]];

    async function enter(connection: NonNullable<typeof current>) {
      const accepted = await connection.invoke<boolean>(method, ...args);
      if (!stopped) setState(accepted ? "live" : "offline");
    }

    async function open() {
      try {
        const connection = await createOrdersConnection();
        current = connection;
        connection.on("Changed", (orderId: string, revision: number) => handler.current(orderId, revision));
        connection.onreconnecting(() => setState("connecting"));
        connection.onreconnected(() => void enter(connection).catch(() => setState("offline")));
        connection.onclose(() => {
          if (stopped) return;
          setState("offline");
          retry = setTimeout(() => void open(), 30000);
        });
        await connection.start();
        if (stopped) {
          await connection.stop();
          return;
        }
        await enter(connection);
      } catch {
        if (stopped) return;
        setState("offline");
        retry = setTimeout(() => void open(), 30000);
      }
    }

    void open();
    return () => {
      stopped = true;
      clearTimeout(retry);
      void current?.stop().catch(() => undefined);
    };
  }, [enabled, key]);

  return enabled ? state : "offline";
}

"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ApiError } from "@/shared/api/errors";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { useOrdersHub } from "@/shared/hooks/useOrdersHub";
import { useTenant } from "@/shared/ui/TenantProvider";
import { changeOrder, fetchActiveOrders, fetchNumberingMode, type Order, type OrderAction } from "../api/counterApi";

export const ACTIVE_KEY = ["counter", "active"];
export const HISTORY_KEY = ["counter", "history"];
const POLL_MS = 5000;

/** Active orders over SignalR, with a 5-second poll as the safety net. */
export function useActiveOrders() {
  const client = useQueryClient();
  const query = useQuery({ queryKey: ACTIVE_KEY, queryFn: fetchActiveOrders, refetchInterval: POLL_MS });
  const hub = useOrdersHub({
    enabled: query.isSuccess,
    join: ["JoinBranch"],
    onChanged: () => {
      void client.invalidateQueries({ queryKey: ["counter"] });
    },
    onSync: () => {
      void client.invalidateQueries({ queryKey: ["counter"] });
    },
  });
  return { query, hub };
}

export function useNumberingMode() {
  const { slug } = useTenant();
  return useQuery({ queryKey: ["numbering-mode", slug], queryFn: () => fetchNumberingMode(slug), staleTime: 30000 });
}

/** Every transition sends the revision on screen. A stale revision means another till moved first. */
export function useOrderAction(onError: (message: string) => void) {
  const client = useQueryClient();
  const errorText = useApiErrorText();
  return useMutation({
    mutationFn: ({ order, action }: { order: Order; action: OrderAction }) =>
      changeOrder(order.id, action, order.revision),
    onError: (error) => {
      onError(errorText(error));
      if (error instanceof ApiError && error.status === 409) void client.invalidateQueries({ queryKey: ["counter"] });
    },
    onSuccess: () => client.invalidateQueries({ queryKey: ["counter"] }),
  });
}

"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { ApiError } from "@/shared/api/errors";
import { useWorkspacePrefix } from "@/shared/ui/Providers";
import { fetchAccount, logout, type Account } from "../api/authApi";

export const ACCOUNT_KEY = ["account"];

/** The signed-in account, or null when there is none. */
export function useAccount() {
  return useQuery<Account | null>({
    queryKey: ACCOUNT_KEY,
    queryFn: async () => {
      try {
        return await fetchAccount();
      } catch (error) {
        if (error instanceof ApiError && error.status === 401) return null;
        throw error;
      }
    },
    staleTime: 30000,
  });
}

export function useSignOut(loginPath: string) {
  const client = useQueryClient();
  const router = useRouter();
  const scope = useWorkspacePrefix();
  return useMutation({
    mutationFn: logout,
    onSettled: () => {
      client.clear();
      router.replace(scope + loginPath);
    },
  });
}

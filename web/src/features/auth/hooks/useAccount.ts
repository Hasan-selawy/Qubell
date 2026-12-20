"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useTranslations } from "next-intl";
import { ApiError } from "@/shared/api/errors";
import { useHomeDomain } from "@/shared/ui/Providers";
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

export const LAST_RESTAURANT = "qubell-last-restaurant";

export function useSignOut() {
  const client = useQueryClient();
  const homeDomain = useHomeDomain();
  const t = useTranslations("auth");
  return useMutation({
    mutationFn: logout,
    onSuccess: () => {
      client.clear();
      try {
        localStorage.removeItem(LAST_RESTAURANT);
      } catch {
        /* Storage may be disabled. */
      }
      const home = new URL("/", window.location.href);
      if (homeDomain) home.hostname = homeDomain;
      window.location.replace(home.href);
    },
    onError: () => window.alert(t("logoutFailed")),
  });
}

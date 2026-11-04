"use client";

import { useTranslations } from "next-intl";
import { ApiError } from "@/shared/api/errors";

export function useApiErrorText(): (error: unknown) => string {
  const t = useTranslations("errors");
  return (error) => {
    const code = error instanceof ApiError ? error.code : "network";
    return t.has(code) ? t(code) : t("unknown");
  };
}

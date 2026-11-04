"use client";

import { useLocale } from "next-intl";
import { useRouter } from "next/navigation";
import { useTransition } from "react";
import { LOCALE_COOKIE, YEAR_SECONDS } from "@/shared/config/preferences";

/** Saved in a cookie and never in the URL, so printed QR links stay valid. */
export function LanguageSwitch({ className }: { className?: string }) {
  const locale = useLocale();
  const router = useRouter();
  const [pending, startTransition] = useTransition();
  const next = locale === "ar" ? "en" : "ar";
  return (
    <button
      type="button"
      lang={next}
      className={className}
      disabled={pending}
      onClick={() => {
        document.cookie = `${LOCALE_COOKIE}=${next}; path=/; max-age=${YEAR_SECONDS}; samesite=lax`;
        startTransition(() => router.refresh());
      }}
    >
      {next === "ar" ? "العربية" : "English"}
    </button>
  );
}

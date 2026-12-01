"use client";

import { Globe } from "lucide-react";
import { useLocale } from "next-intl";
import { useRouter } from "next/navigation";
import { useTransition } from "react";
import { LOCALE_COOKIE, YEAR_SECONDS } from "@/shared/config/preferences";

/** Saved in a cookie and never in the URL, so printed QR links stay valid. */
export function LanguageSwitch({ className, iconOnly = false }: { className?: string; iconOnly?: boolean }) {
  const locale = useLocale();
  const router = useRouter();
  const [pending, startTransition] = useTransition();
  const next = locale === "ar" ? "en" : "ar";
  const label = next === "ar" ? "العربية" : "English";
  return (
    <button
      type="button"
      lang={next}
      aria-label={iconOnly ? label : undefined}
      className={className}
      disabled={pending}
      onClick={() => {
        document.cookie = `${LOCALE_COOKIE}=${next}; path=/; max-age=${YEAR_SECONDS}; samesite=lax`;
        startTransition(() => router.refresh());
      }}
    >
      {iconOnly ? <Globe size={20} aria-hidden="true" /> : label}
    </button>
  );
}

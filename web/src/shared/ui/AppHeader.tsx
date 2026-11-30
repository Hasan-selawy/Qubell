/* eslint-disable @next/next/no-img-element */
import { LogOut } from "lucide-react";
import { useTranslations } from "next-intl";
import type { ReactNode } from "react";
import { restaurantInitials } from "@/shared/lib/brand";
import { LanguageSwitch } from "./LanguageSwitch";
import { ThemeSwitch } from "./ThemeSwitch";

const toolClass =
  "inline-flex min-h-tap min-w-tap items-center justify-center rounded-control px-3 font-semibold text-strong hover:bg-surface-2";

/** The restaurant a staff screen belongs to: its logo (or initials) and colour lead the header. */
export interface HeaderBrand {
  logoUrl: string | null;
  branded: boolean;
  twoTone: boolean;
}

interface Props {
  title: string;
  brand?: HeaderBrand | undefined;
  subtitle?: string | undefined;
  status?: ReactNode;
  onSignOut: () => void;
  className?: string;
}

export function AppHeader({ title, brand, subtitle, status, onSignOut, className = "" }: Props) {
  const t = useTranslations("common");
  return (
    <header
      className={`lb-header flex flex-wrap items-center gap-x-4 gap-y-2 border-b border-line bg-surface px-4 py-3 ${className}`}
      data-branded={brand?.branded ? (brand.twoTone ? "two" : "one") : undefined}
      data-testid="app-header"
    >
      {brand ? (
        brand.logoUrl ? (
          <img
            src={brand.logoUrl}
            alt=""
            width={48}
            height={48}
            className="lb-header-mark object-contain"
            data-testid="header-logo"
          />
        ) : (
          <span className="lb-header-mark lb-header-initials" aria-hidden="true" data-testid="header-initials">
            {restaurantInitials(title)}
          </span>
        )
      ) : null}
      <div className="grid min-w-0 flex-1">
        <strong className="text-lg leading-snug text-strong [overflow-wrap:anywhere]">{title}</strong>
        <span className="text-sm text-muted">{subtitle ?? t("powered")}</span>
      </div>
      {status}
      <div className="flex items-center gap-1">
        <ThemeSwitch className={toolClass} />
        <LanguageSwitch className={toolClass} />
        <button type="button" className={toolClass} aria-label={t("signOut")} title={t("signOut")} onClick={onSignOut}>
          <LogOut size={20} aria-hidden="true" className="rtl:-scale-x-100" />
        </button>
      </div>
    </header>
  );
}

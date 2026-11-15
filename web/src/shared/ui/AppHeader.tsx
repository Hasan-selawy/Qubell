import { LogOut } from "lucide-react";
import { useTranslations } from "next-intl";
import type { ReactNode } from "react";
import { LanguageSwitch } from "./LanguageSwitch";
import { ThemeSwitch } from "./ThemeSwitch";

const toolClass =
  "inline-flex min-h-tap min-w-tap items-center justify-center rounded-control px-3 font-semibold text-strong hover:bg-surface-2";

interface Props {
  title: string;
  subtitle?: string | undefined;
  status?: ReactNode;
  onSignOut: () => void;
  className?: string;
}

export function AppHeader({ title, subtitle, status, onSignOut, className = "" }: Props) {
  const t = useTranslations("common");
  return (
    <header
      className={`lb-header flex flex-wrap items-center gap-x-4 gap-y-2 border-b border-line bg-surface px-4 py-3 ${className}`}
    >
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

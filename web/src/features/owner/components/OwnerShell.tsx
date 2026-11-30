"use client";

import { BarChart3, ClipboardList, Palette, Store } from "lucide-react";
import { useTranslations } from "next-intl";
import Link from "next/link";
import { usePathname } from "next/navigation";
import type { ReactNode } from "react";
import { RequireAccount } from "@/features/auth/components/RequireAccount";
import { useSignOut } from "@/features/auth/hooks/useAccount";
import { AppHeader } from "@/shared/ui/AppHeader";
import { useWorkspacePrefix } from "@/shared/ui/Providers";
import { useTenant } from "@/shared/ui/TenantProvider";

const tabs = [
  { href: "/owner", label: "orders", icon: ClipboardList },
  { href: "/owner/reports", label: "reports", icon: BarChart3 },
  { href: "/owner/branding", label: "branding", icon: Palette },
  { href: "/owner/branches", label: "branches", icon: Store },
] as const;

function Workspace({ title, children }: { title: string; children: ReactNode }) {
  const t = useTranslations("owner");
  const tenant = useTenant();
  const signOut = useSignOut("/owner/login");
  const scope = useWorkspacePrefix();
  const pathname = usePathname();
  return (
    <div className="min-h-svh pb-20 md:pb-0">
      <AppHeader title={tenant.name} brand={tenant} onSignOut={() => signOut.mutate()} />
      <nav
        aria-label={t("navigation")}
        className="lb-tabs fixed inset-x-0 bottom-0 z-10 grid grid-cols-4 border-t border-line bg-surface md:static md:flex md:gap-1 md:border-t-0 md:px-4"
      >
        {tabs.map(({ href, label, icon: Icon }) => {
          const current = pathname.endsWith(href);
          return (
            <Link
              key={href}
              href={scope + href}
              aria-current={current ? "page" : undefined}
              className={`flex min-h-tap-lg flex-col items-center justify-center gap-1 px-2 text-sm font-semibold no-underline md:flex-row md:rounded-t-control md:px-4 ${
                current ? "" : "text-strong hover:bg-surface-2"
              }`}
            >
              <Icon size={20} aria-hidden="true" />
              {t(`tabs.${label}`)}
            </Link>
          );
        })}
      </nav>
      <main className="mx-auto grid w-full max-w-6xl gap-6 p-4 md:p-6">
        <h1 className="text-3xl font-extrabold [overflow-wrap:anywhere]">{title}</h1>
        {children}
      </main>
    </div>
  );
}

export function OwnerShell({ title, children }: { title: string; children: ReactNode }) {
  return (
    <RequireAccount kind="Owner" loginPath="/owner/login">
      <Workspace title={title}>{children}</Workspace>
    </RequireAccount>
  );
}

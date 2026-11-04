"use client";

import { useTranslations } from "next-intl";
import Link from "next/link";
import { usePathname } from "next/navigation";
import type { ReactNode } from "react";
import { RequireAccount } from "@/features/auth/components/RequireAccount";
import { useSignOut } from "@/features/auth/hooks/useAccount";
import { AppHeader } from "@/shared/ui/AppHeader";

const tabs = ["restaurants", "owners", "branches"] as const;

function Workspace({ title, children }: { title: string; children: ReactNode }) {
  const t = useTranslations("admin");
  const signOut = useSignOut("/login");
  const pathname = usePathname();
  return (
    <div className="min-h-svh">
      <AppHeader title={t("console")} onSignOut={() => signOut.mutate()} />
      <nav aria-label={t("navigation")} className="flex gap-1 overflow-x-auto border-b border-line bg-surface px-2">
        {tabs.map((tab) => {
          const current = pathname.endsWith(`/${tab}`);
          return (
            <Link
              key={tab}
              href={`/${tab}`}
              aria-current={current ? "page" : undefined}
              className={`flex min-h-tap items-center px-4 font-semibold no-underline ${
                current ? "bg-brand-soft text-brand-text" : "text-strong hover:bg-surface-2"
              }`}
            >
              {t(`tabs.${tab}`)}
            </Link>
          );
        })}
      </nav>
      <main className="mx-auto grid w-full max-w-5xl gap-6 p-4 md:p-6">
        <h1 className="text-3xl font-extrabold">{title}</h1>
        {children}
      </main>
    </div>
  );
}

export function AdminShell({ title, children }: { title: string; children: ReactNode }) {
  return (
    <RequireAccount kind="Admin" loginPath="/login">
      <Workspace title={title}>{children}</Workspace>
    </RequireAccount>
  );
}

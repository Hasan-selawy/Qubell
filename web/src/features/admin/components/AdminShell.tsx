"use client";

import { Store, Users, MapPin } from "lucide-react";
import { useTranslations } from "next-intl";
import Link from "next/link";
import { usePathname } from "next/navigation";
import type { ReactNode } from "react";
import { RequireAccount } from "@/features/auth/components/RequireAccount";
import { useSignOut } from "@/features/auth/hooks/useAccount";
import { AppHeader } from "@/shared/ui/AppHeader";
import { useWorkspacePrefix } from "@/shared/ui/Providers";

const icons = { restaurants: Store, owners: Users, branches: MapPin };
const tabs = ["restaurants", "owners", "branches"] as const;

function Workspace({ title, children }: { title: string; children: ReactNode }) {
  const t = useTranslations("admin");
  const signOut = useSignOut();
  const scope = useWorkspacePrefix();
  const pathname = usePathname();
  return (
    <div className="min-h-svh">
      <AppHeader title={t("console")} onSignOut={() => signOut.mutate()} />
      <nav aria-label={t("navigation")} className="lb-tabs flex gap-1 overflow-x-auto bg-surface px-2">
        {tabs.map((tab) => {
          const Icon = icons[tab];
          const current = pathname.endsWith(`/${tab}`);
          return (
            <Link
              key={tab}
              href={`${scope}/${tab}`}
              aria-current={current ? "page" : undefined}
              className={`flex min-h-tap items-center gap-2 rounded-t-control px-3 font-semibold no-underline ${
                current ? "" : "text-strong hover:bg-surface-2"
              }`}
            >
              <Icon className="hidden sm:block" size={18} aria-hidden="true" />
              {t(`tabs.${tab}`)}
            </Link>
          );
        })}
      </nav>
      <main className="mx-auto grid w-full max-w-[94rem] gap-4 p-3 md:p-5">
        <h1 className="text-2xl font-extrabold">{title}</h1>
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

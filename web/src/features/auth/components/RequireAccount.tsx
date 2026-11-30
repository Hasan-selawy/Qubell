"use client";

import { useTranslations } from "next-intl";
import { useRouter } from "next/navigation";
import { useEffect, type ReactNode } from "react";
import { Button } from "@/shared/ui/Button";
import { Notice } from "@/shared/ui/Notice";
import { useWorkspacePrefix } from "@/shared/ui/Providers";
import { useAccount, useSignOut } from "../hooks/useAccount";

interface Props {
  kind: "Admin" | "Owner" | "Branch";
  loginPath: string;
  children: ReactNode;
}

/** Client-side guard for signed-in pages. The API still authorizes every request. */
export function RequireAccount({ kind, loginPath, children }: Props) {
  const t = useTranslations("auth");
  const router = useRouter();
  const { data: account, isPending, isError, refetch } = useAccount();
  const signOut = useSignOut(loginPath);
  const destination = useWorkspacePrefix() + loginPath;

  useEffect(() => {
    if (account === null) router.replace(destination);
  }, [account, destination, router]);

  if (isError) {
    return (
      <main className="mx-auto grid max-w-md gap-4 p-6">
        <Notice>{t("loadFailed")}</Notice>
        <Button onClick={() => void refetch()}>{t("retry")}</Button>
      </main>
    );
  }
  if (isPending || account === null) {
    return (
      <p className="p-6 text-muted" role="status">
        {t("loading")}
      </p>
    );
  }
  if (account.kind !== kind) {
    return (
      <main className="mx-auto grid max-w-md gap-4 p-6">
        <Notice tone="warning">{t("wrongAccount")}</Notice>
        <Button variant="secondary" onClick={() => signOut.mutate()}>
          {t("signOut")}
        </Button>
      </main>
    );
  }
  return children;
}

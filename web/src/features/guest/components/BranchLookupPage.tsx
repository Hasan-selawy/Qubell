"use client";

import { useQuery } from "@tanstack/react-query";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { ApiError } from "@/shared/api/errors";
import { Button } from "@/shared/ui/Button";
import { Field } from "@/shared/ui/Field";
import { LanguageSwitch } from "@/shared/ui/LanguageSwitch";
import { ThemeSwitch } from "@/shared/ui/ThemeSwitch";
import { Notice } from "@/shared/ui/Notice";
import { fetchBranch, lookupBranchOrder } from "../api/guestApi";

export function BranchLookupPage({ branchId }: { branchId: string }) {
  const t = useTranslations("branchQr");
  const branch = useQuery({ queryKey: ["guest-branch", branchId], queryFn: () => fetchBranch(branchId), retry: false });
  const [number, setNumber] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  return (
    <main className="mx-auto grid min-h-dvh max-w-md content-center gap-6 p-6">
      <div className="flex justify-end gap-2">
        <ThemeSwitch />
        <LanguageSwitch />
      </div>
      {branch.isPending ? (
        <p role="status">{t("loading")}</p>
      ) : branch.isError ? (
        <Notice>{t("unavailable")}</Notice>
      ) : (
        <>
          <header>
            <p className="text-muted">{branch.data.restaurantName}</p>
            <h1 className="text-3xl font-bold">{branch.data.branchName}</h1>
          </header>
          <p>{t("instructions")}</p>
          <form
            className="grid gap-4"
            onSubmit={async (event) => {
              event.preventDefault();
              setBusy(true);
              setError(null);
              try {
                const result = await lookupBranchOrder(branchId, number);
                window.location.assign(result.guestUrl);
              } catch (failure) {
                setError(
                  t(
                    failure instanceof ApiError && failure.status === 429
                      ? "throttled"
                      : failure instanceof ApiError && failure.status === 404
                        ? "notFound"
                        : "failed",
                  ),
                );
              } finally {
                setBusy(false);
              }
            }}
          >
            <Field
              label={t("number")}
              inputMode="numeric"
              autoComplete="off"
              required
              maxLength={10}
              value={number}
              onChange={(e) => setNumber(e.target.value)}
              hint={t("receiptHint")}
            />
            {error ? <Notice>{error}</Notice> : null}
            <Button type="submit" disabled={busy || !number.trim()}>
              {t(busy ? "loading" : "view")}
            </Button>
          </form>
        </>
      )}
    </main>
  );
}

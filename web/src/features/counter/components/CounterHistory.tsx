"use client";

import { keepPreviousData, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft } from "lucide-react";
import { useFormatter, useTranslations } from "next-intl";
import Link from "next/link";
import { useState } from "react";
import { useSignOut } from "@/features/auth/hooks/useAccount";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { useNow } from "@/shared/hooks/useNow";
import { useOrdersHub } from "@/shared/hooks/useOrdersHub";
import { undoSecondsLeft } from "@/shared/lib/orders";
import { AppHeader } from "@/shared/ui/AppHeader";
import { Button } from "@/shared/ui/Button";
import { Notice } from "@/shared/ui/Notice";
import { useWorkspacePrefix } from "@/shared/ui/Providers";
import { StatusBadge } from "@/shared/ui/StatusBadge";
import { useTenant } from "@/shared/ui/TenantProvider";
import { fetchOrderHistory } from "../api/counterApi";
import { HISTORY_KEY, useOrderAction } from "../hooks/useCounter";

const PAGE_SIZE = 25;

export function CounterHistory() {
  const t = useTranslations("counter");
  const common = useTranslations("common");
  const format = useFormatter();
  const errorText = useApiErrorText();
  const tenant = useTenant();
  const scope = useWorkspacePrefix();
  const signOut = useSignOut("/counter/login");
  const client = useQueryClient();
  const [page, setPage] = useState(1);
  const [error, setError] = useState<string | null>(null);
  const action = useOrderAction(setError);
  const history = useQuery({
    queryKey: [...HISTORY_KEY, page],
    queryFn: () => fetchOrderHistory(page, PAGE_SIZE),
    placeholderData: keepPreviousData,
    refetchInterval: 15000,
  });
  useOrdersHub({
    enabled: history.isSuccess,
    join: ["JoinBranch"],
    onChanged: () => {
      void client.invalidateQueries({ queryKey: HISTORY_KEY });
    },
    onSync: () => {
      void client.invalidateQueries({ queryKey: HISTORY_KEY });
    },
  });

  const items = history.data?.items ?? [];
  const anyUndoable = items.some((order) => order.status === "COLLECTED");
  const now = useNow(anyUndoable);
  const hasNext = (history.data?.total ?? 0) > page * PAGE_SIZE;

  return (
    <div className="min-h-svh">
      <AppHeader title={tenant.name} brand={tenant} onSignOut={() => signOut.mutate()} />
      <main className="mx-auto grid max-w-3xl gap-4 p-4">
        <Link href={scope + "/counter"} className="inline-flex min-h-tap items-center gap-2 font-semibold no-underline">
          <ArrowLeft size={18} aria-hidden="true" className="rtl:-scale-x-100" />
          {t("backToBoard")}
        </Link>
        <h1 className="text-2xl font-extrabold">{t("history")}</h1>
        {error ? <Notice>{error}</Notice> : null}
        {history.isError ? <Notice>{errorText(history.error)}</Notice> : null}
        {items.length > 0 ? (
          <ul className="grid gap-3">
            {items.map((order) => {
              const seconds = order.status === "COLLECTED" ? undoSecondsLeft(order.collectedAt, now) : 0;
              const finishedAt = order.collectedAt ?? order.cancelledAt ?? order.createdAt;
              return (
                <li
                  key={order.id}
                  className="flex flex-wrap items-center gap-3 rounded-card border border-line bg-surface p-4"
                  data-testid={`history-${order.number}`}
                >
                  <strong className="text-2xl font-extrabold text-strong" dir="ltr">
                    #{order.number}
                  </strong>
                  <StatusBadge status={order.status} />
                  <time className="text-sm text-muted" dateTime={finishedAt}>
                    {format.dateTime(new Date(finishedAt), { hour: "numeric", minute: "numeric" })}
                  </time>
                  {seconds > 0 ? (
                    <Button
                      variant="secondary"
                      className="ms-auto"
                      disabled={action.isPending}
                      onClick={() => action.mutate({ order, action: "undo-collect" })}
                    >
                      {t("undoCollect", { seconds })}
                    </Button>
                  ) : null}
                </li>
              );
            })}
          </ul>
        ) : (
          <p className="rounded-card border border-dashed border-line-strong p-4 text-sm text-muted">
            {history.isPending ? common("loading") : t("emptyHistory")}
          </p>
        )}
        {page > 1 || hasNext ? (
          <nav className="flex justify-between gap-2" aria-label={t("historyPages")}>
            <Button variant="secondary" disabled={page === 1} onClick={() => setPage(page - 1)}>
              {common("previous")}
            </Button>
            <Button variant="secondary" disabled={!hasNext} onClick={() => setPage(page + 1)}>
              {common("next")}
            </Button>
          </nav>
        ) : null}
      </main>
    </div>
  );
}

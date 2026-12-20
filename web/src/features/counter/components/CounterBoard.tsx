"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { History, Plus, RotateCcw } from "lucide-react";
import { useTranslations } from "next-intl";
import Link from "next/link";
import { useEffect, useRef, useState } from "react";
import { useSignOut } from "@/features/auth/hooks/useAccount";
import { ApiError } from "@/shared/api/errors";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { AppHeader } from "@/shared/ui/AppHeader";
import { Button } from "@/shared/ui/Button";
import { ConfirmDialog } from "@/shared/ui/ConfirmDialog";
import { Notice } from "@/shared/ui/Notice";
import { useWorkspacePrefix } from "@/shared/ui/Providers";
import { useTenant } from "@/shared/ui/TenantProvider";
import { createOrder, resetNumbering, setNextNumber, type Order, type OrderAction } from "../api/counterApi";
import { ACTIVE_KEY, useActiveOrders, useNumberingMode, useOrderAction } from "../hooks/useCounter";
import { NewOrderDialog } from "./NewOrderDialog";
import { NextNumberDialog } from "./NextNumberDialog";
import { OrderCard } from "./OrderCard";
import { QrDialog } from "./QrDialog";

export function CounterBoard() {
  const t = useTranslations("counter");
  const common = useTranslations("common");
  const errorText = useApiErrorText();
  const client = useQueryClient();
  const tenant = useTenant();
  const scope = useWorkspacePrefix();
  const signOut = useSignOut();
  const { query: active, hub } = useActiveOrders();
  const mode = useNumberingMode();
  const automatic = mode.data === "AUTO";

  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [entryOpen, setEntryOpen] = useState(false);
  const [entryError, setEntryError] = useState<string | null>(null);
  const [qrOrder, setQrOrder] = useState<Order | null>(null);
  const [cancelling, setCancelling] = useState<Order | null>(null);
  const [resetting, setResetting] = useState(false);
  const [numberEdit, setNumberEdit] = useState<{ run: number; nextNumber?: number | null } | null>(null);
  // Kept until the server answers, so retrying a lost response replays instead of duplicating.
  const pendingCreate = useRef<{ key: string; number: number | null } | null>(null);
  const [unconfirmed, setUnconfirmed] = useState(false);

  const action = useOrderAction(setError);
  const create = useMutation({
    mutationFn: ({ key, number }: { key: string; number: number | null }) => createOrder(number, key),
    onSuccess: ({ order }) => {
      pendingCreate.current = null;
      setUnconfirmed(false);
      setEntryOpen(false);
      setEntryError(null);
      setError(null);
      setSuccess(t("created", { number: order.number }));
      setQrOrder(order);
      return client.invalidateQueries({ queryKey: ACTIVE_KEY });
    },
    onError: (failure) => {
      const lost = failure instanceof ApiError && failure.status === 0;
      if (!lost) pendingCreate.current = null;
      setUnconfirmed(lost);
      if (entryOpen) setEntryError(errorText(failure));
      else setError(errorText(failure));
    },
  });
  const reset = useMutation({
    mutationFn: resetNumbering,
    onSuccess: () => {
      setSuccess(t("resetDone"));
      return client.invalidateQueries({ queryKey: ACTIVE_KEY });
    },
    onError: (failure) => setError(errorText(failure)),
  });
  const matchNumber = useMutation({
    mutationFn: ({ run, number }: { run: number; number: number }) => setNextNumber(run, number),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: ACTIVE_KEY });
      setNumberEdit(null);
      setSuccess(t("nextNumberSaved"));
    },
    onError: () => client.invalidateQueries({ queryKey: ACTIVE_KEY }),
  });
  const numberingBusy = reset.isPending || matchNumber.isPending;

  function submit(number: number | null) {
    pendingCreate.current ??= { key: crypto.randomUUID(), number };
    create.mutate(pendingCreate.current);
  }

  function startOrder() {
    if (!mode.data || create.isPending || numberingBusy) return;
    setError(null);
    setSuccess(null);
    if (automatic) submit(null);
    else setEntryOpen(true);
  }

  const startRef = useRef(startOrder);
  useEffect(() => {
    startRef.current = startOrder;
  });
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => {
      const typing = event.target instanceof HTMLInputElement || document.querySelector("dialog[open]");
      if (event.key.toLowerCase() === "n" && !typing && !event.ctrlKey && !event.metaKey) {
        event.preventDefault();
        startRef.current();
      }
    };
    document.addEventListener("keydown", onKey);
    return () => document.removeEventListener("keydown", onKey);
  }, []);

  function run(order: Order, kind: OrderAction) {
    setError(null);
    setSuccess(null);
    action.mutate({ order, action: kind });
  }

  const orders = active.data?.orders.items ?? [];
  const preparing = orders.filter((order) => order.status === "PREPARING");
  const ready = orders.filter((order) => order.status === "READY");
  const numbering = active.data?.numbering;
  const nextNumber = automatic ? numbering?.nextNumber : null;
  const live = hub === "live";
  const columns = [
    { status: "PREPARING", label: t("preparing"), items: preparing },
    { status: "READY", label: t("ready"), items: ready },
  ];

  return (
    <div className="min-h-svh">
      <AppHeader
        title={tenant.name}
        brand={tenant}
        status={
          <span
            className={`text-sm font-semibold ${live ? "text-brand-text" : "text-danger-text"}`}
            aria-live="polite"
            data-testid="live-state"
            data-state={hub}
          >
            {live ? t("live") : t("reconnecting")}
          </span>
        }
        onSignOut={() => signOut.mutate()}
      />
      <main>
        <div className="mx-auto grid max-w-[110rem] items-start gap-3 p-3 md:p-4">
          <aside
            className="flex flex-wrap items-center gap-2 rounded-card border border-line bg-surface p-2 shadow-card"
            aria-label={t("actions")}
          >
            <Button
              className="min-h-tap-lg grow basis-full text-xl font-extrabold sm:basis-auto sm:grow-0"
              disabled={!mode.data || create.isPending || numberingBusy}
              onClick={startOrder}
              aria-keyshortcuts="N"
              data-testid="new-order"
            >
              <Plus size={24} aria-hidden="true" />
              {create.isPending
                ? common("working")
                : nextNumber == null
                  ? t("newOrder")
                  : t("newOrderNumbered", { number: nextNumber })}
            </Button>
            {automatic && numbering ? (
              <div className="flex flex-wrap items-center gap-x-3 text-sm">
                {nextNumber == null ? null : (
                  <span className="text-muted">{t("nextNumber", { number: nextNumber })}</span>
                )}
                <button
                  type="button"
                  className="min-h-tap rounded-control text-start font-semibold text-brand-text underline underline-offset-4 disabled:text-muted"
                  disabled={numberingBusy || create.isPending || unconfirmed}
                  onClick={() => {
                    matchNumber.reset();
                    setError(null);
                    setSuccess(null);
                    setNumberEdit(numbering);
                  }}
                >
                  {t("matchReceipt")}
                </button>
              </div>
            ) : null}
            {unconfirmed ? (
              <Button
                variant="secondary"
                onClick={() => pendingCreate.current && create.mutate(pendingCreate.current)}
                data-testid="retry-create"
              >
                {t("retryCreate")}
              </Button>
            ) : null}
            <Link
              href={scope + "/counter/history"}
              className="flex min-h-tap items-center gap-2 rounded-control border border-line bg-surface px-3 sm:ms-auto font-semibold text-strong no-underline hover:bg-surface-2"
            >
              <History size={22} aria-hidden="true" />
              {t("history")}
            </Link>
            {automatic && numbering ? (
              <Button
                variant="secondary"
                disabled={orders.length > 0 || numberingBusy || create.isPending || unconfirmed}
                onClick={() => setResetting(true)}
              >
                <RotateCcw size={18} aria-hidden="true" />
                {t("resetNumbering")}
              </Button>
            ) : null}
          </aside>

          <section className="grid min-w-0 gap-3">
            <div className="flex items-center justify-between gap-2">
              <h1 className="text-xl font-extrabold">{t("orders")}</h1>
              <span className="text-sm font-semibold tabular-nums text-muted">
                {t("activeCount", { count: orders.length })}
              </span>
            </div>
            {error ? <Notice>{error}</Notice> : null}
            {success ? <Notice tone="success">{success}</Notice> : null}
            {active.isError ? <Notice>{errorText(active.error)}</Notice> : null}
            <div className="lb-cols">
              {columns.map((column) => (
                <section
                  key={column.status}
                  className="lb-col grid min-w-0 content-start gap-2 p-2 md:p-3"
                  data-column={column.status}
                  aria-labelledby={`column-${column.status}`}
                >
                  <h2 id={`column-${column.status}`}>
                    {column.label}
                    <span className="lb-count" data-testid={`count-${column.status}`}>
                      {column.items.length}
                    </span>
                  </h2>
                  {column.items.length > 0 ? (
                    <ul className="grid items-start gap-2 min-[1500px]:grid-cols-2">
                      {column.items.map((order) => (
                        <OrderCard
                          key={order.id}
                          order={order}
                          busy={action.isPending}
                          onAction={run}
                          onCancel={setCancelling}
                          onQr={setQrOrder}
                        />
                      ))}
                    </ul>
                  ) : (
                    <p className="rounded-card border border-dashed border-line-strong p-4 text-sm text-body">
                      {active.isPending ? common("loading") : t("emptyColumn")}
                    </p>
                  )}
                </section>
              ))}
            </div>
          </section>
        </div>

        <NewOrderDialog
          open={entryOpen}
          pending={create.isPending}
          error={entryError}
          onClose={() => {
            setEntryOpen(false);
            setEntryError(null);
          }}
          onSubmit={submit}
        />
        {numberEdit ? (
          <NextNumberDialog
            nextNumber={numberEdit.nextNumber}
            pending={matchNumber.isPending}
            error={matchNumber.isError ? errorText(matchNumber.error) : null}
            onClose={() => setNumberEdit(null)}
            onSubmit={(number) => matchNumber.mutate({ run: numberEdit.run, number })}
          />
        ) : null}
        <QrDialog order={qrOrder} onClose={() => setQrOrder(null)} />
        <ConfirmDialog
          open={Boolean(cancelling)}
          title={t("cancelTitle", { number: cancelling?.number ?? 0 })}
          body={t("cancelBody")}
          confirmLabel={t("cancelOrder")}
          cancelLabel={t("keepOrder")}
          danger
          onConfirm={() => {
            if (cancelling) run(cancelling, "cancel");
            setCancelling(null);
          }}
          onClose={() => setCancelling(null)}
        />
        <ConfirmDialog
          open={resetting}
          title={t("resetNumbering")}
          body={t("resetBody")}
          confirmLabel={t("resetNumbering")}
          cancelLabel={common("close")}
          onConfirm={() => {
            if (numbering) reset.mutate(numbering.run);
            setResetting(false);
          }}
          onClose={() => setResetting(false)}
        />
      </main>
    </div>
  );
}

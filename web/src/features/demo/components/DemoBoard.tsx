"use client";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useRef, useState } from "react";
import { useTranslations } from "next-intl";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import type { Order, OrderAction } from "@/features/counter/api/counterApi";
import { NewOrderDialog } from "@/features/counter/components/NewOrderDialog";
import { QrDialog } from "@/features/counter/components/QrDialog";
import { OrderCard } from "@/features/counter/components/OrderCard";
import { Button } from "@/shared/ui/Button";
import { Notice } from "@/shared/ui/Notice";
import { LanguageSwitch } from "@/shared/ui/LanguageSwitch";
import { ThemeSwitch } from "@/shared/ui/ThemeSwitch";
import { ConfirmDialog } from "@/shared/ui/ConfirmDialog";
import { useNow } from "@/shared/hooks/useNow";
import { undoSecondsLeft } from "@/shared/lib/orders";
import { demoRequest, type DemoOrder } from "../api/demoApi";

function notifyDemoChanged() {
  if (typeof BroadcastChannel === "undefined") return;
  const channel = new BroadcastChannel("qubell-demo");
  channel.postMessage("changed");
  channel.close();
}

export function DemoBoard({ autoStart }: { autoStart: boolean }) {
  const t = useTranslations("demo");
  const counter = useTranslations("counter");
  const common = useTranslations("common");
  const client = useQueryClient();
  const router = useRouter();
  const started = useRef(false);
  const [active, setActive] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [qrOrder, setQrOrder] = useState<Order | null>(null);
  const [entry, setEntry] = useState(false);
  const [selected, setSelected] = useState<string | null>(null);
  const [cancelling, setCancelling] = useState<Order | null>(null);
  const pending = useRef<{ number: number; key: string } | null>(null);
  const orders = useQuery({
    queryKey: ["demo-orders"],
    queryFn: () => demoRequest<DemoOrder[]>("orders"),
    enabled: active,
    refetchInterval: 3000,
    retry: false,
  });
  const rows = orders.data ?? [];
  const anyUndoable = rows.some((row) => row.order.status === "COLLECTED");
  const now = useNow(anyUndoable);
  const current = rows.find((row) => row.order.id === selected) ?? rows.at(-1);
  async function start() {
    setBusy(true);
    setError(null);
    try {
      await demoRequest("start", {});
      client.setQueryData(["demo-orders"], await demoRequest<DemoOrder[]>("orders"));
      setActive(true);
      window.history.replaceState(null, "", "/demo");
    } catch {
      setError(t("failed"));
    } finally {
      setBusy(false);
    }
  }
  useEffect(() => {
    if (started.current) return;
    started.current = true;
    if (autoStart) void Promise.resolve().then(start);
    else
      void demoRequest<DemoOrder[]>("orders")
        .then((data) => {
          client.setQueryData(["demo-orders"], data);
          setActive(true);
        })
        .catch(() => undefined);
    // Session creation runs only after navigation, never during landing render/prefetch.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);
  async function create(number: number | null) {
    if (number === null) return;
    setBusy(true);
    setError(null);
    pending.current ??= { number, key: crypto.randomUUID() };
    try {
      const row = await demoRequest<DemoOrder>("orders", pending.current);
      pending.current = null;
      setSelected(row.order.id);
      setEntry(false);
      await orders.refetch();
      notifyDemoChanged();
    } catch {
      setError(t("failed"));
    } finally {
      setBusy(false);
    }
  }
  async function change(order: Order, action: OrderAction) {
    setBusy(true);
    setError(null);
    try {
      await demoRequest(`orders/${order.id}/${action}`, { expectedRevision: order.revision });
      setSelected(order.id);
      await orders.refetch();
      notifyDemoChanged();
    } catch {
      setError(t("failed"));
      await orders.refetch();
    } finally {
      setBusy(false);
    }
  }
  async function end() {
    setBusy(true);
    setError(null);
    try {
      await demoRequest("end", {});
      router.push("/");
    } catch {
      setError(t("failed"));
      setBusy(false);
    }
  }
  return (
    <div className="min-h-svh">
      <header className="lb-header flex flex-wrap items-center justify-between gap-3 border-b bg-surface p-4">
        <Link href="/" className="font-bold text-brand-text">
          {t("back")}
        </Link>
        <div className="flex flex-wrap items-center gap-3">
          <LanguageSwitch />
          <ThemeSwitch />
          <Button variant="secondary" disabled={busy} onClick={() => void end()}>
            {t("end")}
          </Button>
        </div>
      </header>
      <main aria-label={t("cashier")} className="mx-auto grid min-w-0 max-w-[1500px] grid-cols-1 gap-6 p-4 lg:p-6">
        <div>
          <h1 className="text-3xl font-extrabold">{t("title")}</h1>
          <p className="mt-2 text-muted">{t("intro")}</p>
        </div>
        {error || orders.isError ? <Notice>{error ?? t("ended")}</Notice> : null}
        {!active || orders.isError ? (
          <Button disabled={busy} onClick={() => void start()}>
            {busy ? common("working") : t("start")}
          </Button>
        ) : (
          <div className="lb-demo min-w-0 items-start">
            <section
              className="lb-demo-cashier grid min-w-0 gap-5"
              aria-label={t("cashier")}
              data-testid="demo-cashier"
            >
              <h2 className="text-2xl font-bold">{t("cashier")}</h2>
              <Button
                data-testid="new-order"
                disabled={busy || orders.isError}
                onClick={() => {
                  pending.current = null;
                  setEntry(true);
                }}
              >
                {counter("newOrder")}
              </Button>
              <div className="lb-cols">
                {["PREPARING", "READY"].map((status) => (
                  <section className="lb-col grid content-start gap-3 p-4" data-column={status} key={status}>
                    <h2>{counter(status === "READY" ? "ready" : "preparing")}</h2>
                    <ul className="grid gap-3">
                      {rows
                        .filter((r) => r.order.status === status)
                        .map(({ order }) => (
                          <OrderCard
                            key={order.id}
                            order={order}
                            busy={busy}
                            onAction={(o, a) => void change(o, a)}
                            onCancel={setCancelling}
                            onQr={(o) => {
                              setSelected(o.id);
                              setQrOrder(o);
                            }}
                          />
                        ))}
                    </ul>
                  </section>
                ))}
              </div>
              <h3 className="font-bold">{counter("history")}</h3>
              <ul className="grid gap-3">
                {rows
                  .filter((r) => ["COLLECTED", "CANCELLED"].includes(r.order.status))
                  .map(({ order }) => {
                    const undoSeconds = order.status === "COLLECTED" ? undoSecondsLeft(order.collectedAt, now) : 0;
                    return (
                      <li
                        key={order.id}
                        className="flex flex-wrap items-center gap-3 rounded-card border border-line p-4"
                      >
                        <span>#{order.number}</span>
                        <span>{counter(order.status === "COLLECTED" ? "collected" : "cancelOrder")}</span>
                        {undoSeconds > 0 ? (
                          <Button
                            variant="secondary"
                            disabled={busy}
                            onClick={() => void change(order, "undo-collect")}
                          >
                            {counter("undoCollect", { seconds: undoSeconds })}
                          </Button>
                        ) : null}
                      </li>
                    );
                  })}
              </ul>
            </section>
            <aside
              className="lb-demo-phone mx-auto grid min-w-0 w-full max-w-[390px] grid-cols-1 gap-3"
              aria-label={t("phone")}
            >
              <h2 className="text-xl font-bold">{t("phone")}</h2>
              <label className="grid min-w-0 gap-2 text-sm font-semibold">
                {t("select")}
                <select
                  className="min-h-11 min-w-0 w-full rounded-control border border-line bg-surface p-2 text-strong"
                  value={current?.order.id ?? ""}
                  onChange={(e) => setSelected(e.target.value)}
                >
                  <option value="" disabled>
                    {t("hint")}
                  </option>
                  {rows.map((r) => (
                    <option key={r.order.id} value={r.order.id}>
                      #{r.order.number}
                    </option>
                  ))}
                </select>
              </label>
              <div className="lb-phone" data-testid="demo-phone">
                {current ? (
                  <iframe
                    key={current.order.id}
                    title={t("phone")}
                    src={new URL(current.guestUrl).pathname}
                    className="h-[640px] w-full border-0"
                  />
                ) : (
                  <div className="grid min-h-[520px] place-content-center gap-4 p-6 text-center">
                    <p className="text-2xl font-bold">Qubell</p>
                    <p>{t("hint")}</p>
                  </div>
                )}
              </div>
              {current ? (
                <a
                  className="min-h-11 text-center font-semibold text-brand-text underline"
                  href={current.guestUrl}
                  target="_blank"
                  rel="noopener noreferrer"
                >
                  {t("openGuest")}
                </a>
              ) : null}
            </aside>
          </div>
        )}
        <QrDialog order={qrOrder} onClose={() => setQrOrder(null)} demo />
        <NewOrderDialog
          open={entry}
          pending={busy}
          error={error}
          onClose={() => setEntry(false)}
          onSubmit={(number) => void create(number)}
        />
        <ConfirmDialog
          open={Boolean(cancelling)}
          title={counter("cancelTitle", { number: cancelling?.number ?? 0 })}
          body={counter("cancelBody")}
          confirmLabel={counter("cancelOrder")}
          cancelLabel={counter("keepOrder")}
          danger
          onClose={() => setCancelling(null)}
          onConfirm={() => {
            if (cancelling) void change(cancelling, "cancel");
            setCancelling(null);
          }}
        />
      </main>
    </div>
  );
}

"use client";

import { useFormatter, useTranslations, useNow } from "next-intl";
import { Button } from "@/shared/ui/Button";
import { StatusBadge } from "@/shared/ui/StatusBadge";
import type { Order, OrderAction } from "../api/counterApi";

interface Props {
  order: Order;
  busy: boolean;
  onAction: (order: Order, action: OrderAction) => void;
  onCancel: (order: Order) => void;
  onQr: (order: Order) => void;
}

export function OrderCard({ order, busy, onAction, onCancel, onQr }: Props) {
  const t = useTranslations("counter");
  const format = useFormatter();
  const now = useNow({ updateInterval: 15000 });
  const preparing = order.status === "PREPARING";
  const since = preparing ? order.createdAt : (order.readyAt ?? order.createdAt);
  const minutes = Math.max(0, Math.floor((now.getTime() - Date.parse(since)) / 60000));
  return (
    <li
      className={`lb-card grid min-w-0 gap-2 rounded-control bg-surface p-3 ${preparing ? "border border-line" : "border-2 border-strong"}`}
      data-testid={`order-${order.number}`}
      data-status={order.status}
      aria-label={t("orderLabel", { number: order.number })}
    >
      <div className="flex flex-wrap items-center gap-2">
        <h3 className="text-3xl leading-none font-extrabold" dir="ltr">
          #{order.number}
        </h3>
        <StatusBadge status={order.status} />
        <time className="ms-auto text-sm tabular-nums text-muted" dateTime={since}>
          {format.dateTime(new Date(since), { hour: "numeric", minute: "numeric" })}
          {" ? "}
          <strong>{t("elapsed", { minutes })}</strong>
        </time>
      </div>
      <div className="flex flex-wrap gap-1.5 [&>button]:grow [&>button]:px-2 [&>button]:text-sm">
        {preparing ? (
          <>
            <Button disabled={busy} onClick={() => onAction(order, "ready")}>
              {t("markReady")}
            </Button>
            <Button variant="secondary" disabled={busy} onClick={() => onQr(order)}>
              {t("showQr")}
            </Button>
            <Button variant="secondary" disabled={busy} onClick={() => onCancel(order)}>
              {t("cancelOrder")}
            </Button>
          </>
        ) : (
          <>
            <Button disabled={busy} onClick={() => onAction(order, "collect")}>
              {t("collected")}
            </Button>
            <Button variant="secondary" disabled={busy} onClick={() => onAction(order, "undo-ready")}>
              {t("undoReady")}
            </Button>
            <Button variant="secondary" disabled={busy} onClick={() => onCancel(order)}>
              {t("cancelOrder")}
            </Button>
          </>
        )}
      </div>
    </li>
  );
}

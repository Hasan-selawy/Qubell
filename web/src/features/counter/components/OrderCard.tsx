"use client";

import { useFormatter, useTranslations } from "next-intl";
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
  const preparing = order.status === "PREPARING";
  return (
    <li
      className={`lb-card grid gap-3 rounded-card bg-surface p-4 ${preparing ? "border border-line" : "border-2 border-strong"}`}
      data-testid={`order-${order.number}`}
      data-status={order.status}
      aria-label={t("orderLabel", { number: order.number })}
    >
      <div className="flex flex-wrap items-center gap-2">
        <h3 className="text-3xl leading-none font-extrabold" dir="ltr">
          #{order.number}
        </h3>
        <StatusBadge status={order.status} />
        <time className="text-sm text-muted" dateTime={order.createdAt}>
          {format.dateTime(new Date(order.createdAt), { hour: "numeric", minute: "numeric" })}
        </time>
      </div>
      <div className="flex flex-wrap gap-2">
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

"use client";

import { keepPreviousData, useQuery, useQueryClient } from "@tanstack/react-query";
import { useFormatter, useTranslations } from "next-intl";
import { useState } from "react";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { useOrdersHub } from "@/shared/hooks/useOrdersHub";
import { orderStatuses } from "@/shared/lib/orders";
import { Button } from "@/shared/ui/Button";
import { inputClass } from "@/shared/ui/Field";
import { Notice } from "@/shared/ui/Notice";
import { StatusBadge } from "@/shared/ui/StatusBadge";
import { fetchOwnerOrders } from "../api/ownerApi";
import { useBranches } from "../hooks/useOwner";
import { BranchSelect } from "./BranchSelect";

const PAGE_SIZE = 25;

export function OwnerOrders() {
  const t = useTranslations("owner");
  const common = useTranslations("common");
  const statusText = useTranslations("status");
  const format = useFormatter();
  const errorText = useApiErrorText();
  const client = useQueryClient();
  const [branchId, setBranchId] = useState("");
  const [status, setStatus] = useState("");
  const [page, setPage] = useState(1);
  const branches = useBranches();
  const orders = useQuery({
    queryKey: ["owner", "orders", page, branchId, status],
    queryFn: () => fetchOwnerOrders(page, PAGE_SIZE, branchId, status),
    placeholderData: keepPreviousData,
    refetchInterval: 15000,
  });
  useOrdersHub({
    enabled: orders.isSuccess,
    join: ["JoinRestaurant"],
    onChanged: () => {
      void client.invalidateQueries({ queryKey: ["owner", "orders"] });
    },
    onSync: () => {
      void client.invalidateQueries({ queryKey: ["owner", "orders"] });
    },
  });
  const items = orders.data?.items ?? [];
  const hasNext = (orders.data?.total ?? 0) > page * PAGE_SIZE;
  const branchName = (id: string) => branches.data?.find((branch) => branch.id === id)?.name ?? "";

  return (
    <section className="grid gap-4" aria-label={t("tabs.orders")}>
      <div className="grid items-end gap-3 rounded-card border border-line bg-surface p-3 sm:grid-cols-2 md:grid-cols-[1fr_1fr_auto]">
        <BranchSelect
          value={branchId}
          onChange={(value) => {
            setBranchId(value);
            setPage(1);
          }}
        />
        <div className="grid gap-2">
          <label htmlFor="status-filter" className="font-semibold text-strong">
            {t("statusFilter")}
          </label>
          <select
            id="status-filter"
            className={inputClass}
            value={status}
            onChange={(event) => {
              setStatus(event.target.value);
              setPage(1);
            }}
          >
            <option value="">{t("allStatuses")}</option>
            {orderStatuses.map((value) => (
              <option key={value} value={value}>
                {statusText(value)}
              </option>
            ))}
          </select>
        </div>
        <span
          className="flex min-h-tap items-center rounded-control bg-brand-soft px-4 font-bold tabular-nums text-strong"
          role="status"
        >
          {t("totalOrders", { count: orders.data?.total ?? 0 })}
        </span>
      </div>
      {orders.isError ? <Notice>{errorText(orders.error)}</Notice> : null}
      {items.length > 0 ? (
        <ul className="grid overflow-hidden rounded-card border border-line bg-surface">
          {items.map((order) => (
            <li
              key={order.id}
              className="flex flex-wrap items-center gap-3 border-b border-line px-4 py-3 last:border-b-0"
              data-testid={`owner-order-${order.number}`}
            >
              <strong className="min-w-16 text-xl font-extrabold text-strong" dir="ltr">
                #{order.number}
              </strong>
              <span className="min-w-0 flex-1 [overflow-wrap:anywhere]">{branchName(order.branchId)}</span>
              <StatusBadge status={order.status} />
              <time className="text-sm text-muted" dateTime={order.createdAt}>
                {format.dateTime(new Date(order.createdAt), { dateStyle: "short", timeStyle: "short" })}
              </time>
            </li>
          ))}
        </ul>
      ) : (
        <p className="rounded-card border border-dashed border-line-strong p-4 text-sm text-muted">
          {orders.isPending ? common("loading") : t("noOrders")}
        </p>
      )}
      {page > 1 || hasNext ? (
        <nav className="flex justify-between gap-2" aria-label={t("orderPages")}>
          <Button variant="secondary" disabled={page === 1} onClick={() => setPage(page - 1)}>
            {common("previous")}
          </Button>
          <Button variant="secondary" disabled={!hasNext} onClick={() => setPage(page + 1)}>
            {common("next")}
          </Button>
        </nav>
      ) : null}
    </section>
  );
}

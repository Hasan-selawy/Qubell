"use client";

import { useTranslations } from "next-intl";
import { OwnerOrders } from "@/features/owner/components/OwnerOrders";
import { OwnerShell } from "@/features/owner/components/OwnerShell";

export default function OwnerOrdersPage() {
  const t = useTranslations("owner");
  return (
    <OwnerShell title={t("tabs.orders")}>
      <OwnerOrders />
    </OwnerShell>
  );
}

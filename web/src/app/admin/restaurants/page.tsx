"use client";

import { useTranslations } from "next-intl";
import { AdminRestaurants } from "@/features/admin/components/AdminRestaurants";
import { AdminShell } from "@/features/admin/components/AdminShell";

export default function AdminRestaurantsPage() {
  const t = useTranslations("admin");
  return (
    <AdminShell title={t("tabs.restaurants")}>
      <AdminRestaurants />
    </AdminShell>
  );
}

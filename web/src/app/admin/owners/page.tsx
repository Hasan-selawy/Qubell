"use client";

import { useTranslations } from "next-intl";
import { AdminOwners } from "@/features/admin/components/AdminOwners";
import { AdminShell } from "@/features/admin/components/AdminShell";

export default function AdminOwnersPage() {
  const t = useTranslations("admin");
  return (
    <AdminShell title={t("tabs.owners")}>
      <AdminOwners />
    </AdminShell>
  );
}

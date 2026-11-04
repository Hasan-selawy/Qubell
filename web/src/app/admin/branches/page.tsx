"use client";

import { useTranslations } from "next-intl";
import { AdminBranches } from "@/features/admin/components/AdminBranches";
import { AdminShell } from "@/features/admin/components/AdminShell";

export default function AdminBranchesPage() {
  const t = useTranslations("admin");
  return (
    <AdminShell title={t("tabs.branches")}>
      <AdminBranches />
    </AdminShell>
  );
}

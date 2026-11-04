"use client";

import { useTranslations } from "next-intl";
import { OwnerReports } from "@/features/owner/components/OwnerReports";
import { OwnerShell } from "@/features/owner/components/OwnerShell";

export default function OwnerReportsPage() {
  const t = useTranslations("owner");
  return (
    <OwnerShell title={t("tabs.reports")}>
      <OwnerReports />
    </OwnerShell>
  );
}

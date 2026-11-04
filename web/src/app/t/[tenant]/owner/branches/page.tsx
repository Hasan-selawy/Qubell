"use client";

import { useTranslations } from "next-intl";
import { OwnerBranches } from "@/features/owner/components/OwnerBranches";
import { OwnerShell } from "@/features/owner/components/OwnerShell";

export default function OwnerBranchesPage() {
  const t = useTranslations("owner");
  return (
    <OwnerShell title={t("tabs.branches")}>
      <OwnerBranches />
    </OwnerShell>
  );
}

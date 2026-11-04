"use client";

import { useTranslations } from "next-intl";
import { OwnerBranding } from "@/features/owner/components/OwnerBranding";
import { OwnerShell } from "@/features/owner/components/OwnerShell";

export default function OwnerBrandingPage() {
  const t = useTranslations("owner");
  return (
    <OwnerShell title={t("tabs.branding")}>
      <OwnerBranding />
    </OwnerShell>
  );
}

"use client";

import { useTranslations } from "next-intl";
import { LoginForm } from "@/features/auth/components/LoginForm";
import { useTenant } from "@/shared/ui/TenantProvider";

export default function OwnerLoginPage() {
  const t = useTranslations("auth");
  const { name } = useTenant();
  return <LoginForm title={t("ownerTitle")} subtitle={name} redirectTo="/owner" identifierLabel={t("ownerLogin")} />;
}

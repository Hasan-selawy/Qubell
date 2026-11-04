"use client";

import { useTranslations } from "next-intl";
import { LoginForm } from "@/features/auth/components/LoginForm";
import { useTenant } from "@/shared/ui/TenantProvider";

export default function CounterLoginPage() {
  const t = useTranslations("auth");
  const { name } = useTenant();
  return <LoginForm title={t("counterTitle")} subtitle={name} redirectTo="/counter" identifierLabel={t("branchLogin")} />;
}

"use client";

import { useTranslations } from "next-intl";
import { LoginForm } from "@/features/auth/components/LoginForm";

export default function AdminLoginPage() {
  const t = useTranslations("auth");
  return <LoginForm title={t("adminTitle")} redirectTo="/restaurants" identifierLabel={t("adminLogin")} />;
}

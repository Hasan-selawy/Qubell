"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useQueryClient } from "@tanstack/react-query";
import { useTranslations } from "next-intl";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { Button } from "@/shared/ui/Button";
import { Field } from "@/shared/ui/Field";
import { LanguageSwitch } from "@/shared/ui/LanguageSwitch";
import { Notice } from "@/shared/ui/Notice";
import { QubellMark } from "@/shared/ui/QubellMark";
import { ThemeSwitch } from "@/shared/ui/ThemeSwitch";
import { login, verifyTwoFactor, type Account } from "../api/authApi";
import { ACCOUNT_KEY } from "../hooks/useAccount";
import { codeSchema, loginSchema, type CodeValues, type LoginValues } from "../schemas/login";

const toolClass = "inline-flex min-h-tap min-w-tap items-center justify-center rounded-control px-3 font-semibold";

interface Props {
  title: string;
  subtitle?: string | undefined;
  redirectTo: string;
  identifierLabel: string;
}

export function LoginForm({ title, subtitle, redirectTo, identifierLabel }: Props) {
  const t = useTranslations("auth");
  const tv = useTranslations("validation");
  const errorText = useApiErrorText();
  const client = useQueryClient();
  const router = useRouter();
  const [error, setError] = useState<string | null>(null);
  const [pendingLogin, setPendingLogin] = useState<LoginValues | null>(null);

  const credentials = useForm<LoginValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { identifier: "", password: "" },
  });
  const twoFactor = useForm<CodeValues>({ resolver: zodResolver(codeSchema), defaultValues: { code: "" } });

  function finish(account: Account | null) {
    client.setQueryData(ACCOUNT_KEY, account);
    router.replace(redirectTo);
  }

  const submitCredentials = credentials.handleSubmit(async (values) => {
    setError(null);
    try {
      const result = await login(values);
      if (result.requiresTwoFactor) setPendingLogin(values);
      else finish(result.account);
    } catch (failure) {
      setError(errorText(failure));
    }
  });

  const submitCode = twoFactor.handleSubmit(async ({ code }) => {
    if (!pendingLogin) return;
    setError(null);
    try {
      finish((await verifyTwoFactor({ ...pendingLogin, code })).account);
    } catch (failure) {
      setError(errorText(failure));
    }
  });

  const message = (key: string | undefined) => (key ? (tv.has(key) ? tv(key) : key) : undefined);

  return (
    <main className="flex min-h-svh flex-col items-center justify-center gap-6 p-5">
      <div className="flex w-full max-w-md items-center justify-end gap-2">
        <ThemeSwitch className={toolClass} />
        <LanguageSwitch className={toolClass} />
      </div>
      <section className="grid w-full max-w-md gap-5 rounded-card border border-line bg-surface p-6 shadow-card">
        <QubellMark className="size-12" />
        <div className="grid gap-1">
          <h1 className="text-2xl font-extrabold">{title}</h1>
          {subtitle ? <p className="text-muted">{subtitle}</p> : null}
        </div>
        {error ? <Notice>{error}</Notice> : null}
        {pendingLogin ? (
          <form className="grid gap-4" onSubmit={(event) => void submitCode(event)} noValidate>
            <Field
              label={t("code")}
              inputMode="numeric"
              autoComplete="one-time-code"
              autoFocus
              error={message(twoFactor.formState.errors.code?.message)}
              {...twoFactor.register("code")}
            />
            <Button type="submit" disabled={twoFactor.formState.isSubmitting}>
              {t("verify")}
            </Button>
          </form>
        ) : (
          <form className="grid gap-4" onSubmit={(event) => void submitCredentials(event)} noValidate>
            <Field
              label={identifierLabel}
              autoComplete="username"
              error={message(credentials.formState.errors.identifier?.message)}
              {...credentials.register("identifier")}
            />
            <Field
              label={t("password")}
              type="password"
              autoComplete="current-password"
              error={message(credentials.formState.errors.password?.message)}
              {...credentials.register("password")}
            />
            <Button type="submit" disabled={credentials.formState.isSubmitting}>
              {t("signIn")}
            </Button>
          </form>
        )}
      </section>
    </main>
  );
}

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
import { ThemeSwitch } from "@/shared/ui/ThemeSwitch";
import { login, type Account } from "../api/authApi";
import { ACCOUNT_KEY } from "../hooks/useAccount";
import { loginSchema, type LoginValues } from "../schemas/login";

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

  const credentials = useForm<LoginValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { identifier: "", password: "" },
  });

  function finish(account: Account | null) {
    client.setQueryData(ACCOUNT_KEY, account);
    router.replace(redirectTo);
  }

  const submitCredentials = credentials.handleSubmit(async (values) => {
    setError(null);
    try {
      const result = await login(values);
      finish(result.account);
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
      <section className="grid w-full max-w-md gap-5 rounded-card border-2 border-strong bg-surface p-6">
        <span className="qb-mark" data-z="lg" role="img" aria-label="Qubell">
          Qubell
        </span>
        <div className="grid gap-1">
          <h1 className="text-2xl font-extrabold">{title}</h1>
          {subtitle ? <p className="text-muted">{subtitle}</p> : null}
        </div>
        {error ? <Notice>{error}</Notice> : null}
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
      </section>
    </main>
  );
}

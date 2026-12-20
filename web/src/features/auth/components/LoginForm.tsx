"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useTranslations } from "next-intl";
import { useEffect, useState } from "react";
import { useForm } from "react-hook-form";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { Button } from "@/shared/ui/Button";
import { isRestaurantSlug } from "@/shared/lib/hosts";
import { Field } from "@/shared/ui/Field";
import { LanguageSwitch } from "@/shared/ui/LanguageSwitch";
import { Notice } from "@/shared/ui/Notice";
import { useWorkspacePrefix } from "@/shared/ui/Providers";
import { fetchAccount, login, type Account } from "../api/authApi";
import { LAST_RESTAURANT } from "../hooks/useAccount";
import { loginSchema, type LoginValues } from "../schemas/login";

const toolClass = "inline-flex min-h-tap min-w-tap items-center justify-center rounded-control px-3 font-semibold";

interface Props {
  title: string;
  subtitle?: string | undefined;
  identifierLabel: string;
  staff?: boolean;
}

function openDashboard(scope: string, account: Account) {
  const path = account.kind === "Admin" ? "/restaurants" : account.kind === "Owner" ? "/owner" : "/counter";
  // Discard the login page and any cached workspace styles on this identity change.
  window.location.replace(scope + path);
}

export function LoginForm({ title, subtitle, identifierLabel, staff = false }: Props) {
  const t = useTranslations("auth");
  const tv = useTranslations("validation");
  const finder = useTranslations("finder");
  const errorText = useApiErrorText();
  const workspace = useWorkspacePrefix();
  const [error, setError] = useState<string | null>(null);
  const [slug, setSlug] = useState("");
  const [invalidSlug, setInvalidSlug] = useState(false);

  const credentials = useForm<LoginValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { identifier: "", password: "" },
  });

  useEffect(() => {
    let active = true;
    let scope = workspace;
    if (staff) {
      // The public sign-in page has no tenant context. Only restore a server-verified session.
      try {
        const last = localStorage.getItem(LAST_RESTAURANT);
        if (!last || !isRestaurantSlug(last)) return;
        scope = "/r/" + last;
      } catch {
        return;
      }
    }
    void fetchAccount(scope)
      .then((account) => {
        if (active) openDashboard(scope, account);
      })
      .catch(() => {
        /* No active session. Keep the form available. */
      });
    return () => {
      active = false;
    };
  }, [staff, workspace]);

  const submitCredentials = credentials.handleSubmit(async (values) => {
    setError(null);
    const code = slug.trim().toLowerCase();
    if (staff && !isRestaurantSlug(code)) {
      setInvalidSlug(true);
      return;
    }
    const scope = staff ? `/r/${code}` : workspace;
    try {
      const result = await login(values, scope);
      if (!result.account) {
        setError(t("loadFailed"));
        return;
      }
      if (scope.startsWith("/r/")) {
        try {
          localStorage.setItem(LAST_RESTAURANT, scope.slice(3));
        } catch {
          /* Optional shortcut. */
        }
      }
      openDashboard(scope, result.account);
    } catch (failure) {
      setError(errorText(failure));
    }
  });

  const message = (key: string | undefined) => (key ? (tv.has(key) ? tv(key) : key) : undefined);

  return (
    <main className="flex min-h-svh flex-col items-center justify-center gap-6 p-5">
      <div className="flex w-full max-w-md items-center justify-end gap-2">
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
          {staff ? (
            <Field
              label={finder("slug")}
              dir="ltr"
              autoComplete="off"
              value={slug}
              error={invalidSlug ? tv("slug") : undefined}
              onChange={(event) => {
                setSlug(event.target.value);
                setInvalidSlug(false);
              }}
            />
          ) : null}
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

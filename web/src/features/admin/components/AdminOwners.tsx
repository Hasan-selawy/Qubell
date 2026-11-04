"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { applyFieldErrors } from "@/shared/lib/forms";
import { generatePassword } from "@/shared/lib/password";
import { Button } from "@/shared/ui/Button";
import { ConfirmDialog } from "@/shared/ui/ConfirmDialog";
import { Field } from "@/shared/ui/Field";
import { Notice } from "@/shared/ui/Notice";
import { PasswordDialog } from "@/shared/ui/PasswordDialog";
import { createOwner, disableOwner, fetchOwners, resetOwnerPassword, type Owner } from "../api/adminApi";
import { ownerSchema, type OwnerValues } from "../schemas/admin";

const KEY = ["admin", "owners"];

export function AdminOwners() {
  const t = useTranslations("admin");
  const common = useTranslations("common");
  const tv = useTranslations("validation");
  const errorText = useApiErrorText();
  const client = useQueryClient();
  const owners = useQuery({ queryKey: KEY, queryFn: fetchOwners });
  const [error, setError] = useState<string | null>(null);
  const [handover, setHandover] = useState<string | null>(null);
  const [resetting, setResetting] = useState<Owner | null>(null);
  const [disabling, setDisabling] = useState<Owner | null>(null);

  const form = useForm<OwnerValues>({
    resolver: zodResolver(ownerSchema),
    defaultValues: { login: "", name: "", password: "" },
  });
  const message = (key: string | undefined) => (key ? (tv.has(key) ? tv(key) : key) : undefined);

  const submit = form.handleSubmit(async (values) => {
    setError(null);
    setHandover(null);
    try {
      await createOwner(values);
      setHandover(t("ownerCreated", { login: values.login, password: values.password }));
      form.reset();
      await client.invalidateQueries({ queryKey: KEY });
    } catch (failure) {
      if (!applyFieldErrors(failure, form.setError, ["login", "name", "password"])) setError(errorText(failure));
    }
  });

  const disable = useMutation({
    mutationFn: disableOwner,
    onSuccess: () => client.invalidateQueries({ queryKey: KEY }),
    onError: (failure) => setError(errorText(failure)),
  });

  return (
    <div className="grid gap-8">
      <form
        className="grid gap-4 rounded-card border border-line bg-surface p-5"
        noValidate
        onSubmit={(event) => void submit(event)}
      >
        <h2 className="text-xl font-bold">{t("newOwner")}</h2>
        {error ? <Notice>{error}</Notice> : null}
        {handover ? <Notice tone="success">{handover}</Notice> : null}
        <div className="grid gap-4 md:grid-cols-2">
          <Field label={t("name")} error={message(form.formState.errors.name?.message)} {...form.register("name")} />
          <Field
            label={t("login")}
            dir="ltr"
            autoComplete="off"
            error={message(form.formState.errors.login?.message)}
            {...form.register("login")}
          />
        </div>
        <Field
          label={common("newPassword")}
          dir="ltr"
          autoComplete="off"
          hint={common("passwordRule")}
          error={message(form.formState.errors.password?.message)}
          {...form.register("password")}
        />
        <div className="flex flex-wrap gap-2">
          <Button
            variant="secondary"
            onClick={() => form.setValue("password", generatePassword(), { shouldValidate: true })}
          >
            {common("generate")}
          </Button>
          <Button type="submit" disabled={form.formState.isSubmitting}>
            {t("createOwner")}
          </Button>
        </div>
      </form>

      {owners.isError ? <Notice>{errorText(owners.error)}</Notice> : null}
      {owners.data && owners.data.length > 0 ? (
        <ul className="grid gap-3">
          {owners.data.map((owner) => (
            <li
              key={owner.id}
              className="flex flex-wrap items-center gap-3 rounded-card border border-line bg-surface p-4"
              data-testid="admin-owner"
            >
              <div className="grid min-w-0 flex-1">
                <strong className="text-strong [overflow-wrap:anywhere]">{owner.name}</strong>
                <span className="text-sm text-muted [overflow-wrap:anywhere]" dir="ltr">
                  {owner.login}
                </span>
              </div>
              {owner.disabled ? (
                <span className="status-badge" data-status="CANCELLED">
                  {t("disabled")}
                </span>
              ) : (
                <>
                  <Button variant="secondary" onClick={() => setResetting(owner)}>
                    {common("resetPassword")}
                  </Button>
                  <Button variant="secondary" onClick={() => setDisabling(owner)}>
                    {t("disable")}
                  </Button>
                </>
              )}
            </li>
          ))}
        </ul>
      ) : (
        <p className="rounded-card border border-dashed border-line-strong p-4 text-sm text-muted">
          {owners.isPending ? common("loading") : t("noOwners")}
        </p>
      )}

      <PasswordDialog
        open={Boolean(resetting)}
        title={t("resetFor", { name: resetting?.name ?? "" })}
        onSubmit={(password) => resetOwnerPassword(resetting!.id, password)}
        onClose={() => setResetting(null)}
      />
      <ConfirmDialog
        open={Boolean(disabling)}
        title={t("disableTitle", { name: disabling?.name ?? "" })}
        body={t("disableBody")}
        confirmLabel={t("disable")}
        cancelLabel={common("close")}
        danger
        onConfirm={() => {
          if (disabling) disable.mutate(disabling.id);
          setDisabling(null);
        }}
        onClose={() => setDisabling(null)}
      />
    </div>
  );
}

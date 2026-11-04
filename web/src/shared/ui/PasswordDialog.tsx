"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { generatePassword } from "@/shared/lib/password";
import { passwordForm, type PasswordForm } from "@/shared/lib/schemas";
import { Button } from "./Button";
import { Dialog } from "./Dialog";
import { Field } from "./Field";
import { Notice } from "./Notice";

interface Props {
  open: boolean;
  title: string;
  onSubmit: (password: string) => Promise<unknown>;
  onClose: () => void;
}

/** The new password is visible once, here, and is never stored or logged. */
export function PasswordDialog({ open, title, onSubmit, onClose }: Props) {
  const t = useTranslations("common");
  const tv = useTranslations("validation");
  const errorText = useApiErrorText();
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const form = useForm<PasswordForm>({ resolver: zodResolver(passwordForm), defaultValues: { password: "" } });
  const fieldError = form.formState.errors.password?.message;

  function close() {
    form.reset();
    setSaved(false);
    setError(null);
    onClose();
  }

  const submit = form.handleSubmit(async ({ password }) => {
    setError(null);
    try {
      await onSubmit(password);
      setSaved(true);
    } catch (failure) {
      setError(errorText(failure));
    }
  });

  return (
    <Dialog open={open} onClose={close} labelledBy="password-title">
      <h2 id="password-title" className="mb-4 text-xl font-extrabold">
        {title}
      </h2>
      <form className="grid gap-4" noValidate onSubmit={(event) => void submit(event)}>
        {error ? <Notice>{error}</Notice> : null}
        {saved ? <Notice tone="success">{t("passwordSaved")}</Notice> : null}
        <Field
          label={t("newPassword")}
          autoComplete="off"
          dir="ltr"
          readOnly={saved}
          hint={t("passwordRule")}
          error={fieldError ? tv(fieldError) : undefined}
          {...form.register("password")}
        />
        {saved ? (
          <Button onClick={close}>{t("close")}</Button>
        ) : (
          <div className="grid grid-cols-2 gap-2">
            <Button
              variant="secondary"
              onClick={() => form.setValue("password", generatePassword(), { shouldValidate: true })}
            >
              {t("generate")}
            </Button>
            <Button type="submit" disabled={form.formState.isSubmitting}>
              {t("save")}
            </Button>
          </div>
        )}
        {saved ? null : (
          <Button variant="ghost" onClick={close}>
            {t("close")}
          </Button>
        )}
      </form>
    </Dialog>
  );
}

"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useTranslations } from "next-intl";
import { useForm } from "react-hook-form";
import { Button } from "@/shared/ui/Button";
import { Dialog } from "@/shared/ui/Dialog";
import { Field } from "@/shared/ui/Field";
import { Notice } from "@/shared/ui/Notice";
import { receiptSchema, type ReceiptValues } from "../schemas/receipt";

interface Props {
  nextNumber: number | null | undefined;
  pending: boolean;
  error: string | null;
  onClose: () => void;
  onSubmit: (number: number) => void;
}

export function NextNumberDialog({ nextNumber, pending, error, onClose, onSubmit }: Props) {
  const t = useTranslations("counter");
  const common = useTranslations("common");
  const validation = useTranslations("validation");
  const initial = String(nextNumber ?? "");
  const form = useForm<ReceiptValues>({
    resolver: zodResolver(receiptSchema),
    defaultValues: { number: receiptSchema.safeParse({ number: initial }).success ? initial : "" },
  });
  const fieldError = form.formState.errors.number?.message;

  return (
    <Dialog open onClose={onClose} labelledBy="next-number-title">
      <h2 id="next-number-title" className="mb-2 text-2xl font-extrabold">
        {t("matchReceipt")}
      </h2>
      <p className="mb-4 text-sm text-muted">{t("matchReceiptHelp")}</p>
      <form
        className="grid gap-4"
        noValidate
        onSubmit={(event) => void form.handleSubmit(({ number }) => onSubmit(Number(number)))(event)}
      >
        {error ? <Notice>{error}</Notice> : null}
        <Field
          label={t("receiptNumber")}
          inputMode="numeric"
          autoComplete="off"
          autoFocus
          dir="ltr"
          readOnly={pending}
          error={fieldError ? validation(fieldError) : undefined}
          {...form.register("number")}
        />
        <div className="grid grid-cols-2 gap-2">
          <Button variant="secondary" onClick={onClose}>
            {common("close")}
          </Button>
          <Button type="submit" disabled={pending}>
            {pending ? common("working") : common("save")}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}

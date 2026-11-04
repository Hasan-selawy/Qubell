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
  open: boolean;
  pending: boolean;
  error: string | null;
  onClose: () => void;
  onSubmit: (number: number) => void;
}

/** MANUAL numbering only: the cashier types the number printed on the receipt. */
export function NewOrderDialog({ open, pending, error, onClose, onSubmit }: Props) {
  const t = useTranslations("counter");
  const common = useTranslations("common");
  const tv = useTranslations("validation");
  const form = useForm<ReceiptValues>({ resolver: zodResolver(receiptSchema), defaultValues: { number: "" } });
  const fieldError = form.formState.errors.number?.message;

  return (
    <Dialog
      open={open}
      onClose={() => {
        form.reset();
        onClose();
      }}
      labelledBy="new-order-title"
    >
      <h2 id="new-order-title" className="mb-4 text-2xl font-extrabold">
        {t("newOrder")}
      </h2>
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
          error={fieldError ? tv(fieldError) : undefined}
          {...form.register("number")}
        />
        <div className="grid grid-cols-2 gap-2">
          <Button variant="secondary" onClick={onClose}>
            {common("close")}
          </Button>
          <Button type="submit" disabled={pending}>
            {pending ? common("working") : t("generateQr")}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}

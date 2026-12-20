"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useQueryClient } from "@tanstack/react-query";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { applyFieldErrors } from "@/shared/lib/forms";
import { BranchQrButton } from "@/shared/ui/BranchQrButton";
import { useTenant } from "@/shared/ui/TenantProvider";
import { Button } from "@/shared/ui/Button";
import { Field } from "@/shared/ui/Field";
import { Notice } from "@/shared/ui/Notice";
import { PasswordDialog } from "@/shared/ui/PasswordDialog";
import { resetBranchPassword, saveReviewUrl, type Branch } from "../api/ownerApi";
import { useBranches } from "../hooks/useOwner";
import { reviewUrlSchema, type ReviewUrlValues } from "../schemas/owner";

function BranchRow({ branch, onResetPassword }: { branch: Branch; onResetPassword: () => void }) {
  const { name: restaurantName } = useTenant();
  const t = useTranslations("owner");
  const common = useTranslations("common");
  const tv = useTranslations("validation");
  const errorText = useApiErrorText();
  const client = useQueryClient();
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);
  const form = useForm<ReviewUrlValues>({
    resolver: zodResolver(reviewUrlSchema),
    defaultValues: { reviewUrl: branch.reviewUrl ?? "", socialUrl: branch.socialUrl ?? "" },
  });
  const fieldError = form.formState.errors.reviewUrl?.message;

  const submit = form.handleSubmit(async ({ reviewUrl, socialUrl }) => {
    setError(null);
    setSaved(false);
    try {
      await saveReviewUrl(branch.id, reviewUrl || null, socialUrl);
      setSaved(true);
      await client.invalidateQueries({ queryKey: ["owner", "branches"] });
    } catch (failure) {
      if (!applyFieldErrors(failure, form.setError, ["reviewUrl", "socialUrl"])) setError(errorText(failure));
    }
  });

  return (
    <li
      className="grid min-w-0 gap-3 rounded-card border border-line bg-surface p-4 shadow-card"
      data-testid="owner-branch"
    >
      <h2 className="text-xl font-bold [overflow-wrap:anywhere]">{branch.name}</h2>
      {!branch.archived ? <BranchQrButton id={branch.id} name={branch.name} restaurantName={restaurantName} /> : null}
      {branch.archived ? <Notice tone="warning">{t("branchArchived")}</Notice> : null}
      <form className="grid gap-3" noValidate onSubmit={(event) => void submit(event)}>
        {error ? <Notice>{error}</Notice> : null}
        {saved ? <Notice tone="success">{t("reviewSaved")}</Notice> : null}
        <Field
          label={t("reviewUrl")}
          type="url"
          dir="ltr"
          hint={t("reviewHint")}
          error={fieldError ? (tv.has(fieldError) ? tv(fieldError) : fieldError) : undefined}
          {...form.register("reviewUrl")}
        />
        <Field
          label={t("socialUrl")}
          type="url"
          dir="ltr"
          hint={t("socialHint")}
          error={form.formState.errors.socialUrl ? tv("reviewUrl") : undefined}
          {...form.register("socialUrl")}
        />
        <div className="flex flex-wrap gap-2">
          <Button type="submit" disabled={form.formState.isSubmitting}>
            {common("save")}
          </Button>
          <Button variant="secondary" onClick={onResetPassword}>
            {common("resetPassword")}
          </Button>
        </div>
      </form>
    </li>
  );
}

export function OwnerBranches() {
  const t = useTranslations("owner");
  const common = useTranslations("common");
  const errorText = useApiErrorText();
  const branches = useBranches();
  const [resetting, setResetting] = useState<Branch | null>(null);

  return (
    <section className="grid gap-4" aria-label={t("tabs.branches")}>
      {branches.isError ? <Notice>{errorText(branches.error)}</Notice> : null}
      {branches.data && branches.data.length > 0 ? (
        <ul className="grid items-start gap-4 lg:grid-cols-2">
          {branches.data.map((branch) => (
            <BranchRow key={branch.id} branch={branch} onResetPassword={() => setResetting(branch)} />
          ))}
        </ul>
      ) : (
        <p className="rounded-card border border-dashed border-line-strong p-4 text-sm text-muted">
          {branches.isPending ? common("loading") : t("noBranches")}
        </p>
      )}
      <PasswordDialog
        open={Boolean(resetting)}
        title={t("resetBranchPassword", { name: resetting?.name ?? "" })}
        onSubmit={(password) => resetBranchPassword(resetting!.id, password)}
        onClose={() => setResetting(null)}
      />
    </section>
  );
}

"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery } from "@tanstack/react-query";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { applyFieldErrors } from "@/shared/lib/forms";
import { generatePassword } from "@/shared/lib/password";
import { BranchQrButton } from "@/shared/ui/BranchQrButton";
import { Button } from "@/shared/ui/Button";
import { Field, inputClass } from "@/shared/ui/Field";
import { Notice } from "@/shared/ui/Notice";
import { PasswordDialog } from "@/shared/ui/PasswordDialog";
import { archiveBranch, createBranch, fetchRestaurants, resetBranchPassword, restoreBranch } from "../api/adminApi";
import { useKnownBranches, type KnownBranch } from "../hooks/useKnownBranches";
import { branchSchema, type BranchValues } from "../schemas/admin";

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export function AdminBranches() {
  const t = useTranslations("admin");
  const common = useTranslations("common");
  const tv = useTranslations("validation");
  const errorText = useApiErrorText();
  const restaurants = useQuery({ queryKey: ["admin", "restaurants"], queryFn: fetchRestaurants });
  const [restaurantId, setRestaurantId] = useState("");
  const { branches, remember } = useKnownBranches(restaurantId);
  const [error, setError] = useState<string | null>(null);
  const [handover, setHandover] = useState<string | null>(null);
  const [resetting, setResetting] = useState<KnownBranch | null>(null);
  const [manualId, setManualId] = useState("");

  const form = useForm<Omit<BranchValues, "restaurantId">>({
    resolver: zodResolver(branchSchema.omit({ restaurantId: true })),
    defaultValues: { name: "", login: "", password: "" },
  });
  const message = (key: string | undefined) => (key ? (tv.has(key) ? tv(key) : key) : undefined);

  const submit = form.handleSubmit(async (values) => {
    setError(null);
    setHandover(null);
    try {
      const branch = await createBranch({ ...values, restaurantId });
      remember(branch);
      setHandover(t("branchCreated", { login: values.login, password: values.password }));
      form.reset();
    } catch (failure) {
      if (!applyFieldErrors(failure, form.setError, ["name", "login", "password"])) setError(errorText(failure));
    }
  });

  const toggle = useMutation({
    mutationFn: (branch: KnownBranch) =>
      branch.archived ? restoreBranch(branch.restaurantId, branch.id) : archiveBranch(branch.restaurantId, branch.id),
    onSuccess: remember,
    onError: (failure) => setError(errorText(failure)),
  });

  return (
    <div className="grid gap-4">
      <div className="grid gap-2 md:max-w-md">
        <label htmlFor="branch-restaurant" className="font-semibold text-strong">
          {t("restaurant")}
        </label>
        <select
          id="branch-restaurant"
          className={inputClass}
          value={restaurantId}
          onChange={(event) => {
            setRestaurantId(event.target.value);
            setError(null);
            setHandover(null);
          }}
        >
          <option value="">{t("chooseRestaurant")}</option>
          {restaurants.data?.map((restaurant) => (
            <option key={restaurant.id} value={restaurant.id}>
              {restaurant.name}
            </option>
          ))}
        </select>
      </div>
      {error ? <Notice>{error}</Notice> : null}
      {handover ? <Notice tone="success">{handover}</Notice> : null}
      {restaurantId ? (
        <div className="grid min-w-0 items-start gap-4 lg:grid-cols-[minmax(18rem,0.8fr)_minmax(0,1.65fr)]">
          <form
            className="grid min-w-0 gap-3 rounded-card border border-line bg-surface p-4 shadow-card"
            noValidate
            onSubmit={(event) => void submit(event)}
          >
            <h2 className="text-xl font-bold">{t("newBranch")}</h2>
            <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-1">
              <Field
                label={t("name")}
                error={message(form.formState.errors.name?.message)}
                {...form.register("name")}
              />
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
                {t("createBranch")}
              </Button>
            </div>
          </form>

          <section className="grid gap-3" aria-labelledby="known-branches">
            <h2 id="known-branches" className="text-xl font-bold">
              {t("knownBranches")}
            </h2>
            <p className="text-sm text-muted">{t("knownBranchesHint")}</p>
            {branches.length > 0 ? (
              <ul className="grid gap-3">
                {branches.map((branch) => (
                  <li
                    key={branch.id}
                    className="flex flex-wrap items-center gap-3 rounded-card border border-line bg-surface p-4"
                    data-testid="admin-branch"
                  >
                    <strong className="min-w-0 flex-1 text-strong [overflow-wrap:anywhere]">{branch.name}</strong>
                    {branch.archived ? (
                      <span className="status-badge" data-status="CANCELLED">
                        {t("archived")}
                      </span>
                    ) : null}
                    {!branch.archived ? (
                      <BranchQrButton
                        id={branch.id}
                        name={branch.name}
                        restaurantId={branch.restaurantId}
                        restaurantName={restaurants.data?.find((r) => r.id === branch.restaurantId)?.name}
                      />
                    ) : null}
                    <Button variant="secondary" disabled={toggle.isPending} onClick={() => toggle.mutate(branch)}>
                      {branch.archived ? t("restore") : t("archive")}
                    </Button>
                    <Button variant="secondary" onClick={() => setResetting(branch)}>
                      {common("resetPassword")}
                    </Button>
                  </li>
                ))}
              </ul>
            ) : null}
            <form
              className="grid items-end gap-3 md:grid-cols-[minmax(0,1fr)_auto]"
              noValidate
              onSubmit={(event) => {
                event.preventDefault();
                if (!GUID.test(manualId.trim())) return;
                remember({ id: manualId.trim(), restaurantId, name: manualId.trim(), archived: false });
                setManualId("");
              }}
            >
              <Field
                label={t("branchId")}
                dir="ltr"
                autoComplete="off"
                value={manualId}
                onChange={(event) => setManualId(event.target.value)}
              />
              <Button type="submit" variant="secondary" disabled={!GUID.test(manualId.trim())}>
                {t("addBranchId")}
              </Button>
            </form>
          </section>
        </div>
      ) : null}
      <PasswordDialog
        open={Boolean(resetting)}
        title={t("resetFor", { name: resetting?.name ?? "" })}
        onSubmit={(password) => resetBranchPassword(resetting!.restaurantId, resetting!.id, password)}
        onClose={() => setResetting(null)}
      />
    </div>
  );
}

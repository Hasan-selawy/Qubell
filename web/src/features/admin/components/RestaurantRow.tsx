"use client";

/* eslint-disable @next/next/no-img-element */
import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { api, unwrap } from "@/shared/api/client";
import { BranchQrButton } from "@/shared/ui/BranchQrButton";
import { Button } from "@/shared/ui/Button";
import { Field } from "@/shared/ui/Field";
import { Notice } from "@/shared/ui/Notice";
import { restaurantInitials } from "@/shared/lib/brand";
import { BrandingEditor } from "@/features/owner/components/BrandingEditor";
import {
  archiveRestaurant,
  restoreRestaurant,
  saveRestaurantBranding,
  saveRestaurantLogo,
  setNumberingMode,
  updateRestaurant,
  type Restaurant,
} from "../api/adminApi";
import { restaurantEditSchema, type RestaurantEditValues } from "../schemas/admin";

export const RESTAURANTS_KEY = ["admin", "restaurants"];

export function RestaurantRow({ restaurant }: { restaurant: Restaurant }) {
  const t = useTranslations("admin");
  const common = useTranslations("common");
  const tv = useTranslations("validation");
  const errorText = useApiErrorText();
  const client = useQueryClient();
  const [error, setError] = useState<string | null>(null);
  const [editing, setEditing] = useState(false);
  const [branding, setBranding] = useState(false);
  const branchList = useQuery({
    queryKey: ["admin-restaurant-branches", restaurant.id],
    queryFn: () =>
      unwrap(api.GET("/api/v1/admin/branches/{restaurantId}", { params: { path: { restaurantId: restaurant.id } } })),
  });
  const automatic = restaurant.orderNumberingMode === "AUTO";

  const refresh = () => client.invalidateQueries({ queryKey: RESTAURANTS_KEY });
  const onError = (failure: unknown) => setError(errorText(failure));

  const numbering = useMutation({
    mutationFn: () => setNumberingMode(restaurant.id, automatic ? "MANUAL" : "AUTO"),
    onSuccess: refresh,
    onError,
  });
  const archive = useMutation({
    mutationFn: () => (restaurant.archived ? restoreRestaurant(restaurant.id) : archiveRestaurant(restaurant.id)),
    onSuccess: refresh,
    onError,
  });

  const form = useForm<RestaurantEditValues>({
    resolver: zodResolver(restaurantEditSchema),
    values: { name: restaurant.name, timeZone: restaurant.timeZone },
  });
  const message = (key: string | undefined) => (key ? (tv.has(key) ? tv(key) : key) : undefined);
  const submit = form.handleSubmit(async (values) => {
    setError(null);
    try {
      await updateRestaurant(restaurant.id, values);
      setEditing(false);
      await refresh();
    } catch (failure) {
      onError(failure);
    }
  });

  return (
    <li
      className="grid min-w-0 gap-3 rounded-card border border-line bg-surface p-3 shadow-card md:p-4"
      data-testid={`restaurant-${restaurant.slug}`}
    >
      <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
        {restaurant.logoUrl ? (
          <img
            src={restaurant.logoUrl}
            alt=""
            width={44}
            height={44}
            className="size-11 rounded-control border border-line bg-white object-contain p-0.5"
            data-testid="restaurant-logo"
          />
        ) : (
          <span
            aria-hidden="true"
            className="grid size-11 place-items-center rounded-control border border-line bg-surface-2 font-bold text-strong"
          >
            {restaurantInitials(restaurant.name)}
          </span>
        )}
        <h2 className="text-xl font-bold [overflow-wrap:anywhere]">{restaurant.name}</h2>
        <span className="text-sm text-muted" dir="ltr">
          {restaurant.slug}
        </span>
        <span className="text-sm text-muted" dir="ltr">
          {restaurant.timeZone}
        </span>
        {restaurant.primaryColor ? (
          <span className="inline-flex items-center gap-1" data-testid="restaurant-colors">
            {[restaurant.primaryColor, restaurant.secondaryColor]
              .filter((color): color is string => Boolean(color))
              .map((color) => (
                <span
                  key={color}
                  title={color}
                  className="inline-block size-5 rounded-full border border-line-strong"
                  style={{ background: color }}
                />
              ))}
          </span>
        ) : null}
        {restaurant.archived ? (
          <span className="status-badge" data-status="CANCELLED">
            {t("archived")}
          </span>
        ) : null}
      </div>
      {error ? <Notice>{error}</Notice> : null}
      <div className="flex flex-wrap items-center gap-2">
        <Button
          variant="secondary"
          disabled={numbering.isPending}
          data-testid="numbering-toggle"
          data-mode={restaurant.orderNumberingMode}
          title={t("numberingSwitch", {
            current: t(automatic ? "auto" : "manual"),
            next: t(automatic ? "manual" : "auto"),
          })}
          onClick={() => {
            setError(null);
            numbering.mutate();
          }}
        >
          {t("numbering")}: {t(automatic ? "auto" : "manual")}
        </Button>
        <Button variant="secondary" onClick={() => setEditing((open) => !open)} aria-expanded={editing}>
          {t("edit")}
        </Button>
        <Button
          variant="secondary"
          onClick={() => setBranding((open) => !open)}
          aria-expanded={branding}
          data-testid="branding-toggle"
        >
          {t("branding")}
        </Button>
        <Button
          variant="secondary"
          disabled={archive.isPending}
          onClick={() => {
            setError(null);
            archive.mutate();
          }}
        >
          {restaurant.archived ? t("restore") : t("archive")}
        </Button>
      </div>
      {branchList.isError ? <Notice>{errorText(branchList.error)}</Notice> : null}
      {!restaurant.archived
        ? branchList.data
            ?.filter((b) => !b.archived)
            .map((branch) => (
              <div key={branch.id} className="flex flex-wrap items-center gap-3">
                <span>{branch.name}</span>
                <BranchQrButton
                  id={branch.id}
                  name={branch.name}
                  restaurantId={restaurant.id}
                  restaurantName={restaurant.name}
                />
              </div>
            ))
        : null}
      {branding ? (
        <div className="border-t border-line pt-4" data-testid="admin-branding">
          <BrandingEditor
            restaurant={restaurant}
            save={(body) => saveRestaurantBranding(restaurant.id, body)}
            saveLogo={async (content) => {
              const logo = await saveRestaurantLogo(restaurant.id, content);
              await refresh();
              return logo;
            }}
            onSaved={refresh}
          />
        </div>
      ) : null}
      {editing ? (
        <form className="grid gap-3 md:grid-cols-2" noValidate onSubmit={(event) => void submit(event)}>
          <Field label={t("name")} error={message(form.formState.errors.name?.message)} {...form.register("name")} />
          <Field
            label={t("timeZone")}
            dir="ltr"
            error={message(form.formState.errors.timeZone?.message)}
            {...form.register("timeZone")}
          />
          <Button type="submit" className="justify-self-start" disabled={form.formState.isSubmitting}>
            {common("save")}
          </Button>
        </form>
      ) : null}
    </li>
  );
}

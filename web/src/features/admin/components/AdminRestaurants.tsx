"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { applyFieldErrors } from "@/shared/lib/forms";
import { Button } from "@/shared/ui/Button";
import { Field, inputClass } from "@/shared/ui/Field";
import { Notice } from "@/shared/ui/Notice";
import { createRestaurant, fetchOwners, fetchRestaurants, type Restaurant } from "../api/adminApi";
import { restaurantSchema, type RestaurantValues } from "../schemas/admin";
import { RestaurantRow, RESTAURANTS_KEY } from "./RestaurantRow";

const DEFAULT_ZONE = "Asia/Amman";

export function AdminRestaurants() {
  const t = useTranslations("admin");
  const common = useTranslations("common");
  const tv = useTranslations("validation");
  const errorText = useApiErrorText();
  const client = useQueryClient();
  const restaurants = useQuery({ queryKey: RESTAURANTS_KEY, queryFn: fetchRestaurants });
  const owners = useQuery({ queryKey: ["admin", "owners"], queryFn: fetchOwners });
  const [search, setSearch] = useState("");
  const filter = search.trim().toLowerCase();
  const visible = (restaurants.data ?? []).filter((item) =>
    [item.name, item.slug].some((value) => value.toLowerCase().includes(filter)),
  );
  const [error, setError] = useState<string | null>(null);

  const form = useForm<RestaurantValues>({
    resolver: zodResolver(restaurantSchema),
    defaultValues: { name: "", slug: "", ownerId: "", timeZone: DEFAULT_ZONE },
  });
  const message = (key: string | undefined) => (key ? (tv.has(key) ? tv(key) : key) : undefined);
  const ownerError = message(form.formState.errors.ownerId?.message);

  const submit = form.handleSubmit(async (values) => {
    setError(null);
    try {
      const created = await createRestaurant(values);
      // Put the row in the cache immediately so the list does not wait on a refetch race.
      client.setQueryData<Restaurant[]>(RESTAURANTS_KEY, (current) => [...(current ?? []), created]);
      form.reset({ name: "", slug: "", ownerId: "", timeZone: DEFAULT_ZONE });
      await client.invalidateQueries({ queryKey: RESTAURANTS_KEY });
    } catch (failure) {
      if (!applyFieldErrors(failure, form.setError, ["name", "slug", "ownerId", "timeZone"])) {
        setError(errorText(failure));
      }
    }
  });

  return (
    <div className="grid min-w-0 items-start gap-4 lg:grid-cols-[minmax(18rem,0.8fr)_minmax(0,1.65fr)]">
      <form
        className="grid min-w-0 gap-3 rounded-card border border-line bg-surface p-4 shadow-card"
        noValidate
        onSubmit={(event) => void submit(event)}
      >
        <h2 className="text-xl font-bold">{t("newRestaurant")}</h2>
        {error ? <Notice>{error}</Notice> : null}
        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-1">
          <Field label={t("name")} error={message(form.formState.errors.name?.message)} {...form.register("name")} />
          <Field
            label={t("slug")}
            dir="ltr"
            autoComplete="off"
            hint={t("slugHint")}
            error={message(form.formState.errors.slug?.message)}
            {...form.register("slug")}
          />
          <div className="grid gap-2">
            <label htmlFor="restaurant-owner" className="font-semibold text-strong">
              {t("owner")}
            </label>
            <select
              id="restaurant-owner"
              className={inputClass}
              aria-invalid={ownerError ? true : undefined}
              {...form.register("ownerId")}
            >
              <option value="">{t("chooseOwner")}</option>
              {owners.data
                ?.filter((owner) => !owner.disabled)
                .map((owner) => (
                  <option key={owner.id} value={owner.id}>
                    {owner.name}
                  </option>
                ))}
            </select>
            {ownerError ? <p className="text-sm text-danger-text">{ownerError}</p> : null}
          </div>
          <Field
            label={t("timeZone")}
            dir="ltr"
            error={message(form.formState.errors.timeZone?.message)}
            {...form.register("timeZone")}
          />
        </div>
        <Button type="submit" className="justify-self-start" disabled={form.formState.isSubmitting}>
          {t("createRestaurant")}
        </Button>
      </form>

      <div className="grid min-w-0 gap-3">
        <div className="flex items-center gap-3">
          <input
            type="search"
            className="min-h-tap min-w-0 flex-1 rounded-control border border-line-strong bg-surface px-3 text-strong placeholder:text-muted"
            aria-label={t("searchRestaurants")}
            placeholder={t("searchRestaurants")}
            value={search}
            onChange={(event) => setSearch(event.target.value)}
          />
          <span className="text-sm font-bold tabular-nums text-muted" role="status">
            {t("results", { shown: visible.length, total: restaurants.data?.length ?? 0 })}
          </span>
        </div>
        {restaurants.isError ? <Notice>{errorText(restaurants.error)}</Notice> : null}
        {visible.length > 0 ? (
          <ul className="grid gap-3">
            {visible.map((restaurant) => (
              <RestaurantRow key={restaurant.id} restaurant={restaurant} />
            ))}
          </ul>
        ) : (
          <p className="rounded-card border border-dashed border-line-strong p-4 text-sm text-muted">
            {restaurants.isPending ? common("loading") : filter ? t("noMatch") : t("noRestaurants")}
          </p>
        )}
      </div>
    </div>
  );
}

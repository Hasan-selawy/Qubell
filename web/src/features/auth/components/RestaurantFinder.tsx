"use client";

import { useTranslations } from "next-intl";
import { useState, type FormEvent } from "react";
import { classifyHost } from "@/shared/lib/hosts";
import { Button } from "@/shared/ui/Button";
import { Field, inputClass } from "@/shared/ui/Field";
import { QubellMark } from "@/shared/ui/QubellMark";

interface Props {
  rootDomain: string;
  initialRole: "owner" | "counter";
}

/** Each restaurant signs in on its own subdomain, so the apex only points the way there. */
export function RestaurantFinder({ rootDomain, initialRole }: Props) {
  const t = useTranslations("finder");
  const tv = useTranslations("validation");
  const [slug, setSlug] = useState("");
  const [role, setRole] = useState(initialRole);
  const [invalid, setInvalid] = useState(false);

  function submit(event: FormEvent) {
    event.preventDefault();
    const host = `${slug.trim().toLowerCase()}.${rootDomain}`;
    if (classifyHost(host, rootDomain).kind !== "tenant") {
      setInvalid(true);
      return;
    }
    const { protocol, port } = window.location;
    // Another host, so this is a full navigation rather than a client route.
    // eslint-disable-next-line @next/next/no-location-assign-relative-destination
    window.location.assign(`${protocol}//${host}${port ? `:${port}` : ""}/${role}/login`);
  }

  return (
    <main className="flex min-h-svh items-center justify-center p-5">
      <form
        className="grid w-full max-w-md gap-5 rounded-card border border-line bg-surface p-6 shadow-card"
        noValidate
        onSubmit={submit}
      >
        <QubellMark className="size-12" />
        <div className="grid gap-1">
          <h1 className="text-2xl font-extrabold">{t("title")}</h1>
          <p className="text-muted">{t("subtitle")}</p>
        </div>
        <Field
          label={t("slug")}
          dir="ltr"
          autoComplete="off"
          hint={`${slug || "…"}.${rootDomain}`}
          error={invalid ? tv("slug") : undefined}
          value={slug}
          onChange={(event) => {
            setSlug(event.target.value);
            setInvalid(false);
          }}
        />
        <div className="grid gap-2">
          <label htmlFor="finder-role" className="font-semibold text-strong">
            {t("role")}
          </label>
          <select
            id="finder-role"
            className={inputClass}
            value={role}
            onChange={(event) => setRole(event.target.value as Props["initialRole"])}
          >
            <option value="owner">{t("owner")}</option>
            <option value="counter">{t("counter")}</option>
          </select>
        </div>
        <Button type="submit">{t("continue")}</Button>
      </form>
    </main>
  );
}

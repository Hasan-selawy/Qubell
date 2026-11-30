"use client";

/* eslint-disable @next/next/no-img-element */
import { zodResolver } from "@hookform/resolvers/zod";
import { useTranslations } from "next-intl";
import { useEffect, useId, useState, type ChangeEvent } from "react";
import { Controller, useForm } from "react-hook-form";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { brandVariables } from "@/shared/lib/brand";
import { applyFieldErrors } from "@/shared/lib/forms";
import { Button } from "@/shared/ui/Button";
import { Field, inputClass } from "@/shared/ui/Field";
import { Notice } from "@/shared/ui/Notice";
import { KitchenScene } from "@/features/guest/components/KitchenScene";
import { KITCHEN_SCENES, toKitchenScene } from "@/shared/lib/kitchen";
import "@/styles/kitchen.css";
import type { Restaurant } from "../api/ownerApi";
import { brandingSchema, MAX_LOGO_BYTES, type BrandingValues } from "../schemas/owner";
import type { components } from "@/shared/api/schema";

type BrandingRequest = components["schemas"]["BrandingRequest"];

/** Inline custom properties stay CSP-safe (style-src-attr) and update chrome without a reload. */
export function applyBrandCss(primary: string, secondary: string | null) {
  const vars = brandVariables(primary, secondary);
  const root = document.documentElement.style;
  if (!vars) return;
  for (const [name, value] of Object.entries(vars)) root.setProperty(name, value);
}

const FALLBACK_COLOR = "#14bba6";

function readBase64(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onerror = () => reject(reader.error ?? new Error("read"));
    reader.onload = () => resolve(String(reader.result).split(",")[1] ?? "");
    reader.readAsDataURL(file);
  });
}

function ColorField({
  label,
  value,
  error,
  onChange,
  onBlur,
}: {
  label: string;
  value: string;
  error?: string | undefined;
  onChange: (value: string) => void;
  onBlur: () => void;
}) {
  return (
    <div className="grid grid-cols-[3.5rem_minmax(0,1fr)] items-start gap-3">
      <input
        type="color"
        aria-label={label}
        className="mt-8 h-tap w-14 rounded-control border border-line-strong bg-surface p-1"
        value={/^#[a-fA-F0-9]{6}$/.test(value) ? value : FALLBACK_COLOR}
        onChange={(event) => onChange(event.target.value)}
      />
      <Field
        label={label}
        dir="ltr"
        value={value}
        error={error}
        onBlur={onBlur}
        onChange={(event) => onChange(event.target.value)}
      />
    </div>
  );
}

interface Props {
  restaurant: Restaurant | undefined;
  save: (body: BrandingRequest) => Promise<unknown>;
  saveLogo: (content: string) => Promise<{ content: string; contentType: string }>;
  /** Runs after a successful save, with the values just stored. */
  onSaved?: (values: BrandingRequest) => Promise<void> | void;
}

/** Colours, language, kitchen scene and logo for one restaurant. The owner and the admin both use it. */
export function BrandingEditor({ restaurant: data, save, saveLogo, onSaved }: Props) {
  const t = useTranslations("owner");
  const common = useTranslations("common");
  const tv = useTranslations("validation");
  const errorText = useApiErrorText();
  const id = useId();
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);
  const [logoStatus, setLogoStatus] = useState<{ tone: "error" | "success"; text: string } | null>(null);
  const [logoPreview, setLogoPreview] = useState<string | null>(null);

  const form = useForm<BrandingValues>({
    resolver: zodResolver(brandingSchema),
    defaultValues: { primaryColor: FALLBACK_COLOR, secondaryColor: "", defaultLanguage: "Ar", kitchenScene: "GRILL" },
  });
  const { reset } = form;
  useEffect(() => {
    if (!data) return;
    reset({
      primaryColor: data.primaryColor ?? FALLBACK_COLOR,
      secondaryColor: data.secondaryColor ?? "",
      defaultLanguage: data.defaultLanguage === "En" ? "En" : "Ar",
      kitchenScene: toKitchenScene(data.kitchenScene),
    });
  }, [data, reset]);

  const submit = form.handleSubmit(async (values) => {
    setError(null);
    setSaved(false);
    const body: BrandingRequest = {
      primaryColor: values.primaryColor,
      secondaryColor: values.secondaryColor || null,
      defaultLanguage: values.defaultLanguage,
      kitchenScene: values.kitchenScene,
    };
    try {
      await save(body);
      setSaved(true);
      await onSaved?.(body);
    } catch (failure) {
      if (!applyFieldErrors(failure, form.setError, ["primaryColor", "secondaryColor", "defaultLanguage"])) {
        setError(errorText(failure));
      }
    }
  });

  async function uploadLogo(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    event.target.value = "";
    if (!file) return;
    setLogoStatus(null);
    if (file.size > MAX_LOGO_BYTES || !["image/png", "image/jpeg"].includes(file.type)) {
      setLogoStatus({ tone: "error", text: t("logoRule") });
      return;
    }
    try {
      const logo = await saveLogo(await readBase64(file));
      setLogoPreview(`data:${logo.contentType};base64,${logo.content}`);
      setLogoStatus({ tone: "success", text: t("logoSaved") });
    } catch (failure) {
      setLogoStatus({ tone: "error", text: errorText(failure) });
    }
  }

  const message = (key: string | undefined) => (key ? (tv.has(key) ? tv(key) : key) : undefined);

  return (
    <div className="grid max-w-xl gap-8">
      <form className="grid gap-5" noValidate onSubmit={(event) => void submit(event)}>
        {error ? <Notice>{error}</Notice> : null}
        {saved ? <Notice tone="success">{t("brandingSaved")}</Notice> : null}
        <Controller
          control={form.control}
          name="primaryColor"
          render={({ field, fieldState }) => (
            <ColorField
              label={t("primaryColor")}
              value={field.value}
              error={message(fieldState.error?.message)}
              onChange={field.onChange}
              onBlur={field.onBlur}
            />
          )}
        />
        <Controller
          control={form.control}
          name="secondaryColor"
          render={({ field, fieldState }) => (
            <ColorField
              label={t("secondaryColor")}
              value={field.value}
              error={message(fieldState.error?.message)}
              onChange={field.onChange}
              onBlur={field.onBlur}
            />
          )}
        />
        <div className="grid gap-2">
          <label htmlFor={`${id}-language`} className="font-semibold text-strong">
            {t("defaultLanguage")}
          </label>
          <select id={`${id}-language`} className={inputClass} {...form.register("defaultLanguage")}>
            <option value="Ar">العربية</option>
            <option value="En">English</option>
          </select>
        </div>
        <fieldset className="grid gap-3">
          <legend className="font-semibold text-strong">{t("kitchenScene")}</legend>
          <p className="text-sm text-muted">{t("kitchenHint")}</p>
          <div className="ks-pick">
            {KITCHEN_SCENES.map((scene) => (
              <label key={scene} className="ks-option">
                <span className="ks-preview">
                  <KitchenScene scene={scene} heat={3} />
                </span>
                <span className="ks-option-name">
                  <input type="radio" value={scene} data-testid={`scene-${scene}`} {...form.register("kitchenScene")} />
                  {t(`scenes.${scene}`)}
                </span>
              </label>
            ))}
          </div>
        </fieldset>
        <Button type="submit" className="justify-self-start" disabled={form.formState.isSubmitting || !data}>
          {common("save")}
        </Button>
      </form>

      <section className="grid gap-3" aria-labelledby={`${id}-logo`}>
        <h2 id={`${id}-logo`} className="text-xl font-bold">
          {t("logo")}
        </h2>
        {logoStatus ? <Notice tone={logoStatus.tone}>{logoStatus.text}</Notice> : null}
        {logoPreview || data?.logoUrl ? (
          <img
            src={logoPreview ?? data?.logoUrl ?? ""}
            alt={t("logoPreview")}
            width={96}
            height={96}
            className="size-24 rounded-control border border-line bg-white object-contain p-1"
            data-testid="logo-preview"
          />
        ) : null}
        <label className="grid gap-2 font-semibold text-strong">
          {t("uploadLogo")}
          <input
            type="file"
            accept="image/png,image/jpeg"
            className={inputClass}
            data-testid="logo-input"
            onChange={(event) => void uploadLogo(event)}
          />
        </label>
        <p className="text-sm text-muted">{t("logoRule")}</p>
      </section>
    </div>
  );
}

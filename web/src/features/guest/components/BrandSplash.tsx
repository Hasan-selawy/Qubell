"use client";

/* eslint-disable @next/next/no-img-element */
import { useTranslations } from "next-intl";
import { useEffect, useState } from "react";
import { useTenant } from "@/shared/ui/TenantProvider";

const MIN_MS = 1400;
const MIN_CONTINUED_MS = 500;
const MIN_REDUCED_MS = 600;
const MAX_MS = 3000;
const FADE_MS = 600;

export const restaurantInitials = (name: string) =>
  name
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map((word) => Array.from(word)[0])
    .join("")
    .toUpperCase();

type Phase = "in" | "out" | "gone";

// Decided once per page load, so React's development double-run of effects sees the same answer.
const decided = new Map<string, boolean>();

/** Storage can be unavailable (private mode, blocked site data); then the splash simply plays. */
function seenBefore(key: string): boolean {
  const known = decided.get(key);
  if (known !== undefined) return known;
  const storageKey = `qubell-splash:${key}`;
  let seen = false;
  try {
    seen = window.sessionStorage.getItem(storageKey) !== null;
    if (!seen) window.sessionStorage.setItem(storageKey, "1");
  } catch {
    // Ignore: playing the splash again is harmless.
  }
  decided.set(key, seen);
  return seen;
}

/**
 * Full-screen opening in the restaurant's colour with its logo. It stays at least long enough to read
 * as intentional, leaves as soon as `done` is true after that, and never holds the page past MAX_MS.
 * `continued` picks up from the branch QR page's splash, so it starts already in place.
 * With `onceKey`, it plays once per key in this tab, so a reload or a return from the games skips it.
 */
export function BrandSplash({
  done,
  continued = false,
  onceKey,
}: {
  done: boolean;
  continued?: boolean;
  onceKey?: string;
}) {
  const t = useTranslations("guest");
  const tenant = useTenant();
  const [phase, setPhase] = useState<Phase>("in");
  const [minimumMet, setMinimumMet] = useState(false);

  useEffect(() => {
    if (onceKey && !continued && seenBefore(onceKey)) {
      const skip = window.setTimeout(() => setPhase("gone"), 0);
      return () => window.clearTimeout(skip);
    }
    const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const minimum = continued ? MIN_CONTINUED_MS : reduced ? MIN_REDUCED_MS : MIN_MS;
    const min = window.setTimeout(() => setMinimumMet(true), minimum);
    const max = window.setTimeout(() => setPhase((current) => (current === "in" ? "out" : current)), MAX_MS);
    return () => {
      window.clearTimeout(min);
      window.clearTimeout(max);
    };
  }, [continued, onceKey]);

  useEffect(() => {
    if (!(done && minimumMet)) return;
    const timer = window.setTimeout(() => setPhase((current) => (current === "in" ? "out" : current)), 0);
    return () => window.clearTimeout(timer);
  }, [done, minimumMet]);

  useEffect(() => {
    if (phase !== "out") return;
    const timer = window.setTimeout(() => setPhase("gone"), FADE_MS);
    return () => window.clearTimeout(timer);
  }, [phase]);

  if (phase === "gone") return null;
  return (
    <div
      className="bs"
      data-phase={phase}
      data-continued={continued ? "1" : undefined}
      data-testid="brand-splash"
      role="status"
      aria-live="polite"
    >
      <div className="bs-mark">
        <span className="bs-ring" aria-hidden="true" />
        {tenant.logoUrl ? (
          <img className="bs-logo" src={tenant.logoUrl} alt="" width={112} height={112} />
        ) : (
          <span className="bs-initials" aria-hidden="true">
            {restaurantInitials(tenant.name)}
          </span>
        )}
      </div>
      <p className="bs-name">{tenant.name}</p>
      <p className="bs-note">{t("splash")}</p>
    </div>
  );
}

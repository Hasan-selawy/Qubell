"use client";

import { useLayoutEffect } from "react";
import { applyBrandVars } from "@/shared/lib/brand";

/** Applies restaurant CSS custom properties on client navigations and clears them on leave/switch. */
export function BrandStyle({ vars }: { vars: Record<string, string> | null }) {
  const key = vars ? JSON.stringify(vars) : "";
  useLayoutEffect(() => {
    applyBrandVars(vars);
    return () => applyBrandVars(null);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key]);
  return null;
}

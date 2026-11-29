"use client";

import { createContext, use, type ReactNode } from "react";
import type { KitchenSceneName } from "@/shared/lib/kitchen";

export interface TenantContextValue {
  slug: string;
  name: string;
  branded: boolean;
  twoTone: boolean;
  /** Same-origin, content-addressed logo URL; null until the owner uploads one. */
  logoUrl: string | null;
  kitchenScene: KitchenSceneName;
}

const TenantContext = createContext<TenantContextValue | null>(null);

export function TenantProvider({ value, children }: { value: TenantContextValue; children: ReactNode }) {
  return <TenantContext value={value}>{children}</TenantContext>;
}

export function useTenant(): TenantContextValue {
  const value = use(TenantContext);
  if (!value) throw new Error("useTenant requires a tenant layout");
  return value;
}

import "@/styles/globals.css";
import { headers } from "next/headers";
import { notFound } from "next/navigation";
import { NextIntlClientProvider } from "next-intl";
import { getMessages } from "next-intl/server";
import type { ReactNode } from "react";
import { fetchBranding } from "@/shared/api/server";
import { serverConfig } from "@/shared/config/server";
import { brandAppearance } from "@/shared/lib/brand";
import { BrandStyle } from "@/shared/ui/BrandStyle";
import { Providers } from "@/shared/ui/Providers";
import { toKitchenScene } from "@/shared/lib/kitchen";
import { TenantProvider } from "@/shared/ui/TenantProvider";

interface Props {
  children: ReactNode;
  params: Promise<{ tenant: string }>;
}

export default async function TenantLayout({ children, params }: Props) {
  const { tenant } = await params;
  const branding = await fetchBranding(tenant);
  if (!branding) notFound();

  const appearance = brandAppearance(branding.primaryColor, branding.secondaryColor);
  const reqHeaders = await headers();
  const nonce = reqHeaders.get("x-nonce") ?? undefined;
  const isRsc = reqHeaders.has("rsc");
  return (
    <NextIntlClientProvider messages={await getMessages()}>
      {!isRsc && appearance.css ? (
        <style id="tenant-brand" nonce={nonce} dangerouslySetInnerHTML={{ __html: appearance.css }} />
      ) : null}
      <BrandStyle vars={appearance.vars} />
      <TenantProvider
        key={tenant}
        value={{
          slug: tenant,
          name: branding.name,
          branded: appearance.branded,
          twoTone: appearance.twoTone,
          logoUrl: branding.logoUrl ?? null,
          kitchenScene: toKitchenScene(branding.kitchenScene),
        }}
      >
        <Providers key={tenant} scope={serverConfig.singleHost ? `/r/${tenant}` : ""}>
          {children}
        </Providers>
      </TenantProvider>
    </NextIntlClientProvider>
  );
}

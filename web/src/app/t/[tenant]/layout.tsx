import "@/styles/globals.css";
import { headers } from "next/headers";
import { notFound } from "next/navigation";
import { NextIntlClientProvider } from "next-intl";
import { getMessages } from "next-intl/server";
import type { ReactNode } from "react";
import { fetchBranding } from "@/shared/api/server";
import { serverConfig } from "@/shared/config/server";
import { brandAppearance } from "@/shared/lib/brand";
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
  const nonce = (await headers()).get("x-nonce") ?? undefined;
  return (
    <NextIntlClientProvider messages={await getMessages()}>
      {appearance.css ? (
        <style id="tenant-brand" nonce={nonce} dangerouslySetInnerHTML={{ __html: appearance.css }} />
      ) : null}
      <TenantProvider
        value={{
          slug: tenant,
          name: branding.name,
          branded: appearance.branded,
          twoTone: appearance.twoTone,
          logoUrl: branding.logoUrl ?? null,
          kitchenScene: toKitchenScene(branding.kitchenScene),
        }}
      >
        <Providers scope={serverConfig.singleHost ? `/r/${tenant}` : ""}>{children}</Providers>
      </TenantProvider>
    </NextIntlClientProvider>
  );
}

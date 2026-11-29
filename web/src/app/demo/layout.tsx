import "@/styles/globals.css";
import { NextIntlClientProvider } from "next-intl";
import { getMessages } from "next-intl/server";
import type { ReactNode } from "react";
import { Providers } from "@/shared/ui/Providers";
import { TenantProvider } from "@/shared/ui/TenantProvider";
export default async function DemoLayout({ children }: { children: ReactNode }) {
  return (
    <NextIntlClientProvider messages={await getMessages()}>
      <TenantProvider
        value={{
          slug: "demo",
          name: "Layali Caf\u00e9",
          branded: false,
          twoTone: false,
          logoUrl: null,
          kitchenScene: "COFFEE",
        }}
      >
        <Providers>{children}</Providers>
      </TenantProvider>
    </NextIntlClientProvider>
  );
}

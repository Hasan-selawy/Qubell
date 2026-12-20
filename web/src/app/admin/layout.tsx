import "@/styles/globals.css";
import type { Metadata } from "next";
import { NextIntlClientProvider } from "next-intl";
import { getMessages } from "next-intl/server";
import type { ReactNode } from "react";
import { Providers } from "@/shared/ui/Providers";
import { serverConfig } from "@/shared/config/server";

export const metadata: Metadata = { robots: { index: false, follow: false } };

export default async function AdminLayout({ children }: { children: ReactNode }) {
  return (
    <NextIntlClientProvider messages={await getMessages()}>
      <Providers homeDomain={serverConfig.rootDomain} scope={serverConfig.singleHost ? "/admin" : ""}>
        {children}
      </Providers>
    </NextIntlClientProvider>
  );
}

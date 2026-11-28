import type { Metadata, Viewport } from "next";
import { cookies } from "next/headers";
import { getLocale } from "next-intl/server";
import type { ReactNode } from "react";
import { isTheme, THEME_COOKIE } from "@/shared/config/preferences";

export const metadata: Metadata = {
  title: "Qubell",
  manifest: "/manifest.webmanifest",
  icons: { icon: "/brand/qubell-icon.svg", apple: "/icons/apple-touch-icon.png" },
};

export const viewport: Viewport = { width: "device-width", initialScale: 1 };

export default async function RootLayout({ children }: { children: ReactNode }) {
  const locale = await getLocale();
  // Light unless the visitor picked dark with the theme switch; the OS dark setting is not followed.
  const theme = (await cookies()).get(THEME_COOKIE)?.value;
  return (
    <html lang={locale} dir={locale === "ar" ? "rtl" : "ltr"} data-theme={isTheme(theme) ? theme : "light"}>
      <body>{children}</body>
    </html>
  );
}

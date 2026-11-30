import "@/styles/globals.css";
import { NextIntlClientProvider } from "next-intl";
import { getMessages, getTranslations } from "next-intl/server";
import { LoginForm } from "@/features/auth/components/LoginForm";
import { RestaurantFinder } from "@/features/auth/components/RestaurantFinder";
import { serverConfig } from "@/shared/config/server";
import { Providers } from "@/shared/ui/Providers";

interface Props {
  searchParams: Promise<{ role?: string }>;
}

export default async function FinderPage({ searchParams }: Props) {
  const { role } = await searchParams;
  const t = await getTranslations("auth");
  return (
    <NextIntlClientProvider messages={await getMessages()}>
      {serverConfig.singleHost ? (
        <Providers>
          <LoginForm title={t("signIn")} identifierLabel={t("ownerLogin")} redirectTo="/counter" staff />
        </Providers>
      ) : (
        <RestaurantFinder rootDomain={serverConfig.rootDomain} initialRole={role === "counter" ? "counter" : "owner"} />
      )}
    </NextIntlClientProvider>
  );
}

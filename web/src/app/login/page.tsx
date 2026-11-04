import "@/styles/globals.css";
import { NextIntlClientProvider } from "next-intl";
import { getMessages } from "next-intl/server";
import { RestaurantFinder } from "@/features/auth/components/RestaurantFinder";
import { serverConfig } from "@/shared/config/server";

interface Props {
  searchParams: Promise<{ role?: string }>;
}

export default async function FinderPage({ searchParams }: Props) {
  const { role } = await searchParams;
  return (
    <NextIntlClientProvider messages={await getMessages()}>
      <RestaurantFinder rootDomain={serverConfig.rootDomain} initialRole={role === "counter" ? "counter" : "owner"} />
    </NextIntlClientProvider>
  );
}

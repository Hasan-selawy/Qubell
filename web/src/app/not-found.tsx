import "@/styles/globals.css";
import { getTranslations } from "next-intl/server";
import { QubellMark } from "@/shared/ui/QubellMark";

export default async function NotFound() {
  const t = await getTranslations("common");
  return (
    <main className="flex min-h-svh flex-col items-center justify-center gap-5 p-8 text-center">
      <QubellMark className="size-16" />
      <h1 className="text-2xl font-extrabold">{t("notFoundTitle")}</h1>
      <p className="text-muted">{t("notFoundBody")}</p>
    </main>
  );
}

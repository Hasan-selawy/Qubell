"use client";

/* eslint-disable @next/next/no-img-element */
import { useQuery } from "@tanstack/react-query";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { api, unwrap } from "@/shared/api/client";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { Button } from "./Button";
import { Dialog } from "./Dialog";
import { Notice } from "./Notice";

export function BranchQrButton({
  id,
  name,
  restaurantId,
  restaurantName,
}: {
  id: string;
  name: string;
  restaurantId?: string;
  restaurantName?: string;
}) {
  const t = useTranslations("branchQr");
  const errorText = useApiErrorText();
  const [open, setOpen] = useState(false);
  const qr = useQuery({
    queryKey: ["branch-qr", restaurantId, id],
    queryFn: () =>
      restaurantId
        ? unwrap(api.GET("/api/v1/admin/branches/{restaurantId}/{id}/qr", { params: { path: { restaurantId, id } } }))
        : unwrap(api.GET("/api/v1/owner/branches/{id}/qr", { params: { path: { id } } })),
    enabled: open,
  });
  return (
    <>
      <Button variant="secondary" onClick={() => setOpen(true)}>
        {t("title")}
      </Button>
      <Dialog open={open} onClose={() => setOpen(false)} labelledBy={`branch-qr-${id}`}>
        <article className="grid justify-items-center gap-4 text-center">
          <p className="font-semibold">{restaurantName}</p>
          <h2 id={`branch-qr-${id}`} className="text-2xl font-bold">
            {name}
          </h2>
          {qr.isError ? <Notice>{errorText(qr.error)}</Notice> : null}
          {qr.data ? (
            <>
              <img
                src={`data:image/png;base64,${qr.data.image}`}
                alt={t("alt")}
                width={320}
                height={320}
                className="w-full max-w-80 bg-white p-2"
              />
              <p lang="en" dir="ltr">
                Scan this code, then enter the number on your receipt to follow your order.
              </p>
              <p lang="ar" dir="rtl">
                امسح الرمز ثم أدخل الرقم على إيصالك لمتابعة طلبك.
              </p>
              <p dir="ltr" className="break-all text-sm">
                {qr.data.guestUrl}
              </p>
              <div className="no-print flex flex-wrap gap-2">
                <Button onClick={() => window.print()}>{t("print")}</Button>
                <a
                  className="inline-flex min-h-11 items-center p-2 font-semibold"
                  href={`data:image/png;base64,${qr.data.image}`}
                  download={`branch-${id}.png`}
                >
                  {t("download")}
                </a>
              </div>
            </>
          ) : qr.isPending ? (
            <p role="status">{t("loading")}</p>
          ) : null}
          <div className="no-print">
            <Button variant="secondary" onClick={() => setOpen(false)}>
              {t("close")}
            </Button>
          </div>
        </article>
      </Dialog>
    </>
  );
}

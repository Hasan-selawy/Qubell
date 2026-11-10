"use client";

/* eslint-disable @next/next/no-img-element */
import { demoRequest } from "@/features/demo/api/demoApi";
import type { components } from "@/shared/api/schema";
import { useQuery } from "@tanstack/react-query";
import { Printer } from "lucide-react";
import { useTranslations } from "next-intl";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { Button } from "@/shared/ui/Button";
import { Dialog } from "@/shared/ui/Dialog";
import { Notice } from "@/shared/ui/Notice";
import { useTenant } from "@/shared/ui/TenantProvider";
import { fetchOrderQr, type Order } from "../api/counterApi";

/** A QR read issues a fresh guest link, so each opening is fetched once and never cached. */
export function QrDialog({
  order,
  onClose,
  demo = false,
}: {
  order: Order | null;
  onClose: () => void;
  demo?: boolean;
}) {
  const t = useTranslations("counter");
  const common = useTranslations("common");
  const errorText = useApiErrorText();
  const { name } = useTenant();
  const qr = useQuery({
    queryKey: ["counter-qr", order?.id, demo],
    queryFn: () =>
      demo ? demoRequest<components["schemas"]["QrResponse"]>(`orders/${order!.id}/qr`) : fetchOrderQr(order!.id),
    enabled: Boolean(order),
    gcTime: 0,
    staleTime: Infinity,
    refetchOnWindowFocus: false,
  });

  return (
    <Dialog open={Boolean(order)} onClose={onClose} labelledBy="qr-dialog-title">
      <div className="grid justify-items-center gap-3 text-center">
        <p className="font-bold text-strong">{name}</p>
        <h2 id="qr-dialog-title" className="text-4xl font-extrabold" dir="ltr">
          #{order?.number}
        </h2>
        {qr.isError ? <Notice>{errorText(qr.error)}</Notice> : null}
        {qr.data ? (
          <>
            <img
              src={`data:image/png;base64,${qr.data.image}`}
              alt={t("qrAlt", { number: order?.number ?? 0 })}
              width={240}
              height={240}
              className="size-60 rounded-control bg-white p-2"
            />
            <p className="text-sm text-muted">{t("scanHint")}</p>
            <a className="no-print font-semibold" href={qr.data.guestUrl} target="_blank" rel="noopener noreferrer">
              {t("openGuest")}
            </a>
          </>
        ) : qr.isPending ? (
          <p role="status" className="text-muted">
            {common("loading")}
          </p>
        ) : null}
        <div className="no-print mt-2 grid w-full grid-cols-2 gap-2">
          <Button variant="secondary" onClick={onClose} autoFocus>
            {common("close")}
          </Button>
          <Button onClick={() => window.print()} disabled={!qr.data}>
            <Printer size={18} aria-hidden="true" />
            {t("print")}
          </Button>
        </div>
      </div>
    </Dialog>
  );
}

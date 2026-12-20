"use client";

/* eslint-disable @next/next/no-img-element */
import { ArrowRight, Check } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import dynamic from "next/dynamic";
import { useEffect, useRef, useState, type CSSProperties } from "react";
import { reviewDestination } from "@/shared/lib/orders";
import { LanguageSwitch } from "@/shared/ui/LanguageSwitch";
import { useWorkspacePrefix } from "@/shared/ui/Providers";
import { useTenant } from "@/shared/ui/TenantProvider";
import { useFollowAlerts } from "../hooks/useFollowAlerts";
import { useGuestOrder } from "../hooks/useGuestOrder";
import { BrandSplash, restaurantInitials } from "./BrandSplash";
import { TicketRail } from "./TicketRail";
import "@/styles/guest.css";
import "@/styles/queue.css";

const WaitingGames = dynamic(() => import("./WaitingGames"), { ssr: false });

export function GuestOrderPage({
  token,
  vapidPublicKey,
  fromBranchId,
  demo = false,
}: {
  token: string;
  vapidPublicKey: string;
  fromBranchId?: string;
  demo?: boolean;
}) {
  const t = useTranslations("guest");
  const branchCopy = useTranslations("branchQr");
  const locale = useLocale();
  const tenant = useTenant();
  const scope = useWorkspacePrefix();
  const { order, problem, checking, retry } = useGuestOrder(token, demo);
  const alerts = useFollowAlerts({
    token,
    order,
    locale,
    demo,
    vapidPublicKey: order?.vapidPublicKey ?? vapidPublicKey,
  });
  const [gamesOpen, setGamesOpen] = useState(false);
  const title = useRef<HTMLHeadingElement>(null);
  const status = order?.status;
  const previousStatus = useRef(status);

  const preparing = status === "PREPARING";
  const ready = status === "READY";
  const collected = status === "COLLECTED";
  const cancelled = status === "CANCELLED";
  const socialUrl = collected ? reviewDestination(order?.socialUrl) : null;
  const reviewUrl = collected ? reviewDestination(order?.reviewUrl) : null;
  const connectionProblem = problem === "offline" || problem === "temporary";

  useEffect(() => {
    document.title = ready && order ? `${t("readyTab")} #${order.number} | Qubell` : t("pageTitle");
  }, [ready, order, t]);

  useEffect(() => {
    if (previousStatus.current && previousStatus.current !== status && (ready || collected || cancelled)) {
      title.current?.focus({ preventScroll: true });
      if (ready) scrollTo({ top: 0, behavior: "instant" });
    }
    previousStatus.current = status;
  }, [status, ready, collected, cancelled]);

  const pagerClass = [
    "customer-pager",
    tenant.branded ? "customer-branded" : "",
    order ? "" : "customer-empty-state",
  ].join(" ");

  // An unknown queue count shows no rail: an empty rail would read as "you're next".
  const showRail = ready || (preparing && order?.ordersAhead != null);

  const followLabel = alerts.armed ? (ready ? t("onMyWay") : t("stopSound")) : t("followOrder");
  const showArmedStamp = preparing && alerts.armed;
  const stateHeading = (
    <h2 ref={title} className={ready || collected ? "customer-stamp" : "customer-state-title"} tabIndex={-1}>
      {ready || collected ? <Check aria-hidden="true" /> : null}
      {ready ? t("ready") : collected ? t("collected") : cancelled ? t("cancelled") : t("preparing")}
    </h2>
  );
  const receiptLink = fromBranchId ? (
    <a
      href={`${scope}/b/${fromBranchId}?manual=1`}
      className="inline-flex min-h-tap items-center justify-self-center self-center rounded-control px-3 text-sm font-semibold text-inherit underline underline-offset-4"
    >
      {branchCopy("notYourNumber")}
    </a>
  ) : null;

  return (
    <main
      className={pagerClass}
      data-status={status ?? (problem === "invalid" ? "invalid" : "checking")}
      data-testid="guest-page"
    >
      {demo ? null : (
        <BrandSplash done={Boolean(order) || problem !== null} continued={Boolean(fromBranchId)} onceKey={token} />
      )}
      {order ? (
        <div className="customer-top">
          <header className="customer-brand">
            <div className="customer-restaurant">
              {tenant.logoUrl ? (
                <img className="customer-logo" src={tenant.logoUrl} alt="" width={44} height={44} />
              ) : (
                <span className="customer-logo-fallback" aria-hidden="true">
                  {restaurantInitials(order.restaurantName)}
                </span>
              )}
              <div className="customer-identity">
                <p className="customer-restaurant-name">{order.restaurantName}</p>
              </div>
            </div>
            <LanguageSwitch className="customer-language" iconOnly />
          </header>
          <div className="customer-pass">
            <p className="customer-pass-status" aria-hidden="true">
              {preparing
                ? t(showRail ? "liveQueue" : "preparing")
                : ready
                  ? t("readyNow")
                  : t(collected ? "collectedStatus" : "cancelled")}
            </p>
            {showRail ? (
              <div className="customer-rail">
                <TicketRail
                  number={order.number}
                  ordersAhead={order.ordersAhead ?? null}
                  state={ready ? "ready" : "preparing"}
                  stale={connectionProblem}
                />
              </div>
            ) : collected || cancelled ? (
              <div className="customer-idle-rail" aria-hidden="true">
                <span />
              </div>
            ) : null}
          </div>
          <div className="customer-slot" aria-hidden="true" />
        </div>
      ) : null}

      {order || connectionProblem ? (
        <div className="customer-bottom">
          <div className="customer-receipt">
            <div className="customer-overview">
              {connectionProblem ? (
                <div className="customer-connection" role="alert">
                  <p className="customer-connection-heading">{t(problem === "offline" ? "offline" : "temporary")}</p>
                  {order ? <p className="customer-stale">{t("stale")}</p> : null}
                  <button type="button" className="guest-button customer-retry" disabled={checking} onClick={retry}>
                    {checking ? t("checking") : t("retry")}
                  </button>
                </div>
              ) : null}
              {order ? (
                <h1 className="customer-order-number">
                  {collected ? <span className="sr-only">{t("yourOrder")}</span> : <span>{t("yourOrder")}</span>}
                  <bdi dir="ltr" style={{ "--chars": Math.max(3, `#${order.number}`.length) } as CSSProperties}>
                    #{order.number}
                  </bdi>
                </h1>
              ) : null}
              {receiptLink}
              {order ? (
                <section className="customer-signal" role="status" aria-live="polite" aria-atomic="true">
                  {ready || collected ? null : stateHeading}
                  {preparing && order.ordersAhead != null ? (
                    <p className="customer-queue-count" data-testid="orders-ahead">
                      {order.ordersAhead === 0 ? t("next") : t("ordersAhead", { count: order.ordersAhead })}
                    </p>
                  ) : null}
                  <p className="customer-state-line">
                    {ready
                      ? t("collectAtCounter")
                      : collected
                        ? t("enjoy")
                        : cancelled
                          ? t("cancelledMessage")
                          : t("preparingLine")}
                  </p>
                </section>
              ) : null}
            </div>

            {preparing || ready ? (
              <div className="customer-stub">
                {ready ? (
                  <div className="customer-stamp-row" role="status">
                    {stateHeading}
                  </div>
                ) : null}
                <div className="customer-alert-controls">
                  <button
                    type="button"
                    className={showArmedStamp ? "customer-stamp customer-armed" : "customer-sound-toggle"}
                    aria-label={showArmedStamp ? `${t("alertsArmed")}. ${followLabel}` : undefined}
                    onClick={alerts.armed ? alerts.stop : alerts.follow}
                    data-testid="follow-order"
                  >
                    {showArmedStamp ? <Check aria-hidden="true" /> : null}
                    {showArmedStamp ? t("alertsArmed") : followLabel}
                  </button>
                  {preparing ? (
                    <button
                      type="button"
                      className="customer-games-toggle"
                      aria-label={t("gamesLabel")}
                      aria-expanded={gamesOpen}
                      aria-controls="waiting-games"
                      onClick={() => setGamesOpen((open) => !open)}
                    >
                      <span className="customer-games-icon" aria-hidden="true" />
                    </button>
                  ) : null}
                </div>
                {alerts.push !== "off" ? (
                  <p
                    className={alerts.push === "on" ? "sr-only" : "customer-push-state"}
                    role="status"
                    data-testid="push-state"
                  >
                    {t(`push.${alerts.push}`)}
                  </p>
                ) : null}
              </div>
            ) : null}
          </div>

          {collected ? (
            <div className="customer-collected-slip" role="status">
              {stateHeading}
            </div>
          ) : null}

          {socialUrl ? (
            <a className="customer-social" href={socialUrl} target="_blank" rel="noopener noreferrer">
              {t("follow")} <ArrowRight size={18} aria-hidden="true" className="rtl:-scale-x-100" />
            </a>
          ) : null}
          {reviewUrl ? (
            <a className="customer-review" href={reviewUrl} target="_blank" rel="noopener noreferrer">
              <span className="customer-review-copy">
                <span>{t("reviewPrompt")}</span>
                {t("review")}
              </span>
              <span className="customer-review-arrow" aria-hidden="true">
                <ArrowRight size={20} />
              </span>
            </a>
          ) : null}

          {preparing ? (
            <section className="customer-games" id="waiting-games" hidden={!gamesOpen}>
              {gamesOpen ? <WaitingGames /> : null}
            </section>
          ) : null}

          {ready ? null : (
            <footer className="qb-powered">
              <img src="/brand/qubell-icon.svg" alt="" width={18} height={18} />
              <span>{t("powered")}</span>
            </footer>
          )}
        </div>
      ) : null}

      {!order && !connectionProblem ? (
        <div className="customer-empty" role="status" aria-live="polite">
          <img className="customer-empty-icon" src="/brand/qubell-icon.svg" alt="" width={64} height={64} />
          <h1>{problem === "invalid" ? t("unavailable") : t("checkingTitle")}</h1>
          <p>{problem === "invalid" ? t("invalid") : t("moment")}</p>
          {problem === "invalid" ? receiptLink : null}
        </div>
      ) : null}
    </main>
  );
}

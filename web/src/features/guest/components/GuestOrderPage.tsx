"use client";

/* eslint-disable @next/next/no-img-element */
import { useLocale, useTranslations } from "next-intl";
import dynamic from "next/dynamic";
import { useEffect, useRef, useState, type CSSProperties } from "react";
import { reviewDestination } from "@/shared/lib/orders";
import { LanguageSwitch } from "@/shared/ui/LanguageSwitch";
import { ThemeSwitch } from "@/shared/ui/ThemeSwitch";
import { useTenant } from "@/shared/ui/TenantProvider";
import { useFollowAlerts } from "../hooks/useFollowAlerts";
import { useGuestOrder } from "../hooks/useGuestOrder";
import "@/styles/guest.css";

const WaitingGames = dynamic(() => import("./WaitingGames"), { ssr: false });

const initials = (name: string) =>
  name
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map((word) => Array.from(word)[0])
    .join("")
    .toUpperCase();

export function GuestOrderPage({
  token,
  vapidPublicKey,
  demo = false,
}: {
  token: string;
  vapidPublicKey: string;
  demo?: boolean;
}) {
  const t = useTranslations("guest");
  const locale = useLocale();
  const tenant = useTenant();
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
    tenant.twoTone ? "customer-two-tone" : "",
    order ? "" : "customer-empty-state",
  ].join(" ");

  const followLabel = alerts.armed ? (ready ? t("onMyWay") : t("stopSound")) : t("followOrder");

  return (
    <main
      className={pagerClass}
      data-status={status ?? (problem === "invalid" ? "invalid" : "checking")}
      data-testid="guest-page"
    >
      {order ? (
        <div className="customer-top">
          <header className="customer-brand">
            <div className="customer-restaurant">
              <span className="customer-logo-fallback" aria-hidden="true">
                {initials(order.restaurantName)}
              </span>
              <div className="customer-identity">
                <p className="customer-restaurant-name">{order.restaurantName}</p>
              </div>
            </div>
            <ThemeSwitch className="customer-language" />
            <LanguageSwitch className="customer-language" />
          </header>
        </div>
      ) : null}

      {order || connectionProblem ? (
        <div className="customer-bottom">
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
                <span>{t("yourOrder")}</span>
                <bdi dir="ltr" style={{ "--chars": Math.max(3, `#${order.number}`.length) } as CSSProperties}>
                  #{order.number}
                </bdi>
              </h1>
            ) : null}
            {order ? (
              <section className="customer-signal" role="status" aria-live="polite" aria-atomic="true">
                {ready ? <div className="customer-ready-bell" aria-hidden="true" /> : null}
                {collected ? <div className="customer-collected-icon" aria-hidden="true" /> : null}
                <h2 ref={title} className="customer-state-title" tabIndex={-1}>
                  {ready ? t("ready") : collected ? t("collected") : cancelled ? t("cancelled") : t("preparing")}
                </h2>
                {preparing && order.ordersAhead != null ? (
                  <p className="customer-queue-count" data-testid="orders-ahead">
                    {order.ordersAhead === 0 ? t("next") : t("ordersAhead", { count: order.ordersAhead })}
                  </p>
                ) : null}
                {preparing && order.ordersAhead != null ? (
                  <div className="customer-queue">
                    <div className="qb-rail" aria-hidden="true">
                      <span className="qb-tab" data-me="1">
                        {order.number}
                      </span>
                      {Array.from({ length: Math.min(order.ordersAhead, 4) }, (_, index) => (
                        <span className="qb-tab" key={index} />
                      ))}
                      {order.ordersAhead > 4 ? <span className="qb-more">+{order.ordersAhead - 4}</span> : null}
                      <span className="qb-belldot" />
                    </div>
                  </div>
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

          {reviewUrl ? (
            <a className="guest-button customer-review" href={reviewUrl} target="_blank" rel="noopener noreferrer">
              {t("review")}
            </a>
          ) : null}

          {preparing || ready ? (
            <div className="customer-alert-controls">
              <div data-sound="">
                <button
                  type="button"
                  className={`customer-sound-toggle ${alerts.armed ? "is-enabled" : ""}`}
                  onClick={alerts.armed ? alerts.stop : alerts.follow}
                  data-testid="follow-order"
                >
                  {followLabel}
                </button>
              </div>
              {alerts.push !== "off" ? (
                <p className="w-full text-center text-sm" role="status" data-testid="push-state">
                  {t(`push.${alerts.push}`)}
                </p>
              ) : null}
            </div>
          ) : null}

          {preparing ? (
            <>
              <button
                type="button"
                className="customer-games-toggle"
                aria-expanded={gamesOpen}
                aria-controls="waiting-games"
                onClick={() => setGamesOpen((open) => !open)}
              >
                <span className="customer-games-icon" aria-hidden="true" />
                <span className="customer-games-text">
                  <span className="customer-games-label">{t("gamesLabel")}</span>
                  <span className="customer-games-note" aria-hidden="true">
                    {t("gamesNote")}
                  </span>
                </span>
                <span className="customer-games-chevron" aria-hidden="true" />
              </button>
              <section className="customer-games" id="waiting-games" hidden={!gamesOpen}>
                {gamesOpen ? <WaitingGames /> : null}
              </section>
            </>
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
        </div>
      ) : null}
    </main>
  );
}

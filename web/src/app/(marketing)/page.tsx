import type { Metadata } from "next";
import { getLocale, getTranslations } from "next-intl/server";
import { CallHero } from "./_components/CallHero";
import { Faq } from "./_components/Faq";
import { Footage } from "./_components/Footage";
import { Journey, type Station } from "./_components/Journey";

const CONTACT = "mailto:info@qubell.store";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("landing");
  const title = t("metaTitle");
  const description = t("metaDescription");
  return {
    title,
    description,
    openGraph: { title, description, type: "website" },
    twitter: { card: "summary_large_image" },
  };
}

interface Kitchen {
  scene: string;
  name: string;
  place: string;
}

export default async function LandingPage() {
  const t = await getTranslations("landing");
  const locale = (await getLocale()) as "ar" | "en";
  const other = locale === "ar" ? "en" : "ar";
  const otherName = locale === "ar" ? "English" : "العربية";
  // Footage is filmed from the real app in each language (scripts/film).
  const media = `/media/landing/${locale}`;
  const stations = t.raw("stations") as Station[];
  const kitchens = t.raw("kitchens") as Kitchen[];
  const points = t.raw("points") as { title: string; body: string }[];
  const truths = t.raw("truths") as string[];
  const faqs = t.raw("faqs") as { q: string; a: string }[];

  const nav = (
    <header className="call-wrap call-nav">
      <a className="call-logo" href="#top" aria-label={t("home")}>
        <span aria-hidden="true" />
      </a>
      <nav className="call-links" aria-label={t("mainNav")}>
        <a href="#how">{t("navHow")}</a>
        <a href="#brand">{t("navBrand")}</a>
        <a href="#faq">{t("navQuestions")}</a>
      </nav>
      <div className="call-navend">
        <a className="call-navlink" href={`/?lang=${other}`} lang={other}>
          {otherName}
        </a>
        <a className="call-navlink call-hide-s" href="/login">
          {t("signIn")}
        </a>
        <a className="call-btn" data-v="ink" data-z="sm" href="/demo?start=1">
          {t("tryNow")}
        </a>
      </div>
    </header>
  );

  return (
    <div className="call">
      <a href="#main-content" className="call-skip">
        {t("skip")}
      </a>
      <CallHero
        nav={nav}
        media={media}
        copy={{
          shouts: t.raw("shouts") as string[],
          title: t("heroTitle"),
          body: t("heroBody"),
          tryNow: t("tryNow"),
          pressReady: t("pressReady"),
          quietLine: t("quietLine"),
          again: t("again"),
          heroVideo: t("heroVideo"),
          readyVideo: t("readyVideo"),
          footageNote: t("footageNote"),
          pause: t("pause"),
          play: t("play"),
        }}
      />

      <main id="main-content">
        <section className="call-wrap call-hush" aria-labelledby="hush-title">
          <h2 className="call-hush-title" id="hush-title">
            <span>{t("hushQuiet")}</span> <strong>{t("hushLoud")}</strong>
          </h2>
          <p className="call-lead">{t("hushBody")}</p>
          <ul className="call-truths">
            {truths.map((truth) => (
              <li key={truth}>{truth}</li>
            ))}
          </ul>
        </section>

        <section className="call-wrap call-sec" id="how" aria-labelledby="how-title">
          <h2 className="call-h2" id="how-title">
            {t("journeyTitle")}
          </h2>
          <Journey stations={stations} media={media} pause={t("pause")} play={t("play")} />
        </section>

        <section className="call-sec call-brand" id="brand">
          <div className="call-wrap">
            <h2 className="call-h2" id="brand-title">
              {t("brandTitle")}
            </h2>
            <p className="call-lead">{t("brandBody")}</p>
          </div>
          {/* Scrolls sideways on phones, so keyboard users must be able to reach it. */}
          <div className="call-kitchens" role="region" aria-labelledby="brand-title" tabIndex={0}>
            {kitchens.map((kitchen) => (
              <Footage
                key={kitchen.scene}
                className="call-kitchen"
                src={`${media}/kitchen-${kitchen.scene}`}
                label={t("kitchenVideo", { place: kitchen.place, name: kitchen.name })}
                pauseLabel={t("pause")}
                playLabel={t("play")}
                playing="view"
                caption={
                  <>
                    <b>{kitchen.name}</b>
                    <span>{kitchen.place}</span>
                  </>
                }
              />
            ))}
          </div>
          <p className="call-wrap call-note">{t("sampleNote")}</p>
        </section>

        <section className="call-wrap call-sec" id="counter" aria-labelledby="counter-title">
          <h2 className="call-h2" id="counter-title">
            {t("counterTitle")}
          </h2>
          <dl className="call-points">
            {points.map((point) => (
              <div key={point.title}>
                <dt>{point.title}</dt>
                <dd>{point.body}</dd>
              </div>
            ))}
          </dl>
        </section>

        <section className="call-wrap call-sec" id="faq" aria-labelledby="faq-title">
          <h2 className="call-h2" id="faq-title">
            {t("faqTitle")}
          </h2>
          <Faq items={faqs} />
        </section>

        <section className="call-close" id="next-step" aria-labelledby="close-title">
          <div className="call-wrap call-close-inner">
            <h2 className="call-close-title" id="close-title">
              {t("closingTitle")}
            </h2>
            <p className="call-lead">{t("closingBody")}</p>
            <div className="call-actions">
              <a className="call-btn" data-v="ink" href="/demo?start=1">
                {t("tryNow")}
              </a>
              <a className="call-btn" data-v="line" href={CONTACT}>
                {t("cta")}
              </a>
            </div>
          </div>
        </section>
      </main>

      <footer className="call-wrap call-foot">
        <a className="call-logo" href="#top" aria-label={t("home")}>
          <span aria-hidden="true" />
        </a>
        <a href="/demo?start=1">{t("tryNow")}</a>
        <a href="/login">{t("signIn")}</a>
        <a href={CONTACT}>{t("cta")}</a>
        <a href={`/?lang=${other}`} lang={other}>
          {otherName}
        </a>
        <span>{t("copyright")}</span>
      </footer>
    </div>
  );
}

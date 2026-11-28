import type { Metadata } from "next";
import { getLocale, getMessages, getTranslations } from "next-intl/server";
import { BrandStudio } from "./_components/BrandStudio";
import { Faq } from "./_components/Faq";
import { HeroStage } from "./_components/HeroStage";
import { QueueStory, type QueueStep } from "./_components/QueueStory";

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

export default async function LandingPage() {
  const t = await getTranslations("landing");
  const messages = await getMessages();
  const landing = messages.landing as { markReady: string };
  const locale = (await getLocale()) as "ar" | "en";
  const other = locale === "ar" ? "en" : "ar";
  const facts = t.raw("facts") as string[];
  const steps = t.raw("steps") as { counter: string; guest: string }[];
  const shots = t.raw("shots") as { caption: string; status: string; detail: string; ready?: boolean }[];
  const faqs = t.raw("faqs") as { q: string; a: string }[];
  const palettes = t.raw("palettes") as string[];
  const guest = await getTranslations("guest");
  const preparing = t("preparing");
  const queue: QueueStep[] = [
    ...[3, 2, 1].map((count) => ({
      token: count === 3 ? t("count3") : String(count),
      status: preparing,
      detail: guest("ordersAhead", { count }),
      ahead: count,
      ready: false,
    })),
    { token: t("guestNext"), status: preparing, detail: t("guestNext"), ahead: 0, ready: false },
    { token: t("ready"), status: t("ready"), detail: t("collectIt"), ahead: 0, ready: true },
  ];

  return (
    <div className="lp" data-landing lang={locale} dir={locale === "ar" ? "rtl" : "ltr"}>
      <a href="#main-content" className="lp-skip">
        {t("skip")}
      </a>
      <header className="lp-wrap lp-nav">
        <a className="qb-mark" data-z="lg" href="#top" aria-label={t("home")}>
          Qubell
        </a>
        <nav className="lp-links" aria-label={t("mainNav")}>
          <a href="#how">{t("howItWorks")}</a>
          <a href="#guest">{t("navGuest")}</a>
          <a href="#counter">{t("navCounter")}</a>
          <a href="#owners">{t("navOwners")}</a>
          <a href="/demo?start=1">{t("demoNav")}</a>
          <a href="#faq">{t("questions")}</a>
        </nav>
        <div className="lp-navend">
          <a className="lp-btn" data-v="quiet" data-z="sm" href={`/?lang=${other}`} lang={other}>
            {locale === "ar" ? "English" : "العربية"}
          </a>
          <a className="lp-btn lp-hide-s" data-v="quiet" data-z="sm" href="/login">
            {t("signIn")}
          </a>
          <a className="lp-btn" data-v="ink" data-z="sm" href="/demo?start=1">
            {t("tryNow")}
          </a>
        </div>
      </header>
      <hr className="qb-rule" />
      <main id="main-content">
        <section className="lp-wrap lp-hero" id="top">
          <div className="lp-copy">
            <span className="lp-eye">{t("eyebrow")}</span>
            <h1 className="lp-h1">
              {t("heroLine1")}
              <em>{t("heroLine2")}</em>
            </h1>
            <p className="lp-lead">{t("heroBody")}</p>
            <div className="lp-cta">
              <a className="lp-btn" data-v="bell" data-z="xl" href="/demo?start=1">
                {t("tryNow")}
              </a>
              <a className="lp-btn" data-v="quiet" data-z="lg" href={CONTACT}>
                {t("cta")}
              </a>
            </div>
            <ul className="lp-facts">
              {facts.map((fact) => (
                <li key={fact}>{fact}</li>
              ))}
            </ul>
          </div>
          <HeroStage
            atCounter={t("atCounter")}
            sample={t("sampleLabel")}
            onPhone={t("onPhone")}
            preparing={t("preparing")}
            ready={t("ready")}
            aheadLabels={[1, 2, 3].map((count) => guest("ordersAhead", { count }))}
            next={t("guestNext")}
            collect={t("collectIt")}
            markReady={landing.markReady}
          />
        </section>

        <hr className="qb-rule" />

        <section className="lp-wrap lp-sec" id="how">
          <div className="lp-head">
            <h2 className="lp-h2">{t("howTitle")}</h2>
            <p className="lp-lead">{t("howLead")}</p>
          </div>
          <div className="lp-seq">
            {steps.map((step, index) => (
              <div className="lp-m" key={step.counter}>
                <div className="lp-mc" data-n={index + 1}>
                  <span className="lp-eye">{t("navCounter")}</span>
                  <p style={{ fontWeight: 500, fontSize: 17, margin: 0 }}>{step.counter}</p>
                </div>
                <div className="lp-mg" data-n={index + 1}>
                  <span className="lp-eye">{t("navGuest")}</span>
                  <p className="lp-muted" style={{ margin: 0 }}>
                    {step.guest}
                  </p>
                </div>
              </div>
            ))}
          </div>
        </section>

        <section className="lp-sec" id="guest" data-k="raised">
          <div className="lp-wrap lp-split">
            <div className="lp-copy">
              <h2 className="lp-h2" id="guest-title">
                {t("guestTitle")}
              </h2>
              <p className="lp-lead">{t("guestLead")}</p>
            </div>
            {/* Scrolls sideways on phones, so keyboard users must be able to reach it. */}
            <div className="lp-shots" role="region" aria-labelledby="guest-title" tabIndex={0}>
              {shots.map((shot) => (
                <figure className="lp-shot" key={shot.caption}>
                  <div className="lp-mini" data-ready={shot.ready ? "1" : "0"}>
                    <div className="lp-band">
                      <span className="lp-logo">{t("initials")}</span>
                      <span>
                        <b>{t("place")}</b>
                        <span style={{ display: "block", fontSize: 13 }}>{t("branch")}</span>
                      </span>
                    </div>
                    <div style={{ padding: 16, display: "flex", flexDirection: "column", gap: 8 }}>
                      <span className="qb-n" style={{ fontSize: 64 }}>
                        144
                      </span>
                      <b>{shot.status}</b>
                      <span>{shot.detail}</span>
                    </div>
                  </div>
                  <figcaption>{shot.caption}</figcaption>
                </figure>
              ))}
            </div>
          </div>
        </section>

        <QueueStory
          title={t("queueTitle")}
          lead={t("queueLead")}
          place={t("place")}
          branch={t("branch")}
          initials={t("initials")}
          steps={queue}
        />

        <section className="lp-wrap lp-sec" id="counter">
          <div className="lp-head">
            <h2 className="lp-h2">{t("counterTitle")}</h2>
            <p className="lp-lead">{t("counterLead")}</p>
          </div>
          <div className="lp-three">
            <div>
              <h3 className="lp-h2" style={{ fontSize: 22 }}>
                {t("autoTitle")}
              </h3>
              <p className="lp-muted">{t("autoBody")}</p>
            </div>
            <div>
              <h3 className="lp-h2" style={{ fontSize: 22 }}>
                {t("manualTitle")}
              </h3>
              <p className="lp-muted">{t("manualBody")}</p>
            </div>
            <div>
              <h3 className="lp-h2" style={{ fontSize: 22 }}>
                {t("undoTitle")}
              </h3>
              <p className="lp-muted">{t("undoBody")}</p>
            </div>
          </div>
        </section>

        <section className="lp-wrap lp-sec" id="owners">
          <div className="lp-head">
            <h2 className="lp-h2">{t("ownersTitle")}</h2>
            <p className="lp-lead">{t("ownersLead")}</p>
          </div>
          <BrandStudio
            copy={{
              restaurantName: t("restaurantName"),
              fallbackName: t("yourRestaurant"),
              chooseColor: t("chooseColor"),
              paletteNames: palettes,
              note: t("brandNote"),
              guestsSee: t("guestsSee"),
              preview: t("brandPreview"),
              place: t("place"),
              branch: t("branch"),
              ready: t("ready"),
              collect: t("collectIt"),
            }}
          />
        </section>

        <section className="lp-wrap lp-sec" id="faq">
          <div className="lp-head">
            <h2 className="lp-h2">{t("faqTitle")}</h2>
            <p className="lp-lead">{t("faqBody")}</p>
          </div>
          <Faq items={faqs} />
        </section>

        <section className="lp-wrap lp-sec" id="next-step">
          <div className="lp-copy">
            <h2 className="lp-h1">{t("closingTitle")}</h2>
            <p className="lp-lead">{t("closingBody")}</p>
            <div className="lp-cta">
              <a className="lp-btn" data-v="bell" data-z="xl" href="/demo?start=1">
                {t("tryNow")}
              </a>
              <a className="lp-btn" data-v="ink" data-z="lg" href={CONTACT}>
                {t("cta")}
              </a>
            </div>
          </div>
        </section>

        <footer className="lp-wrap lp-foot">
          <a className="qb-mark" href="#top" aria-label={t("home")}>
            Qubell
          </a>
          <a href="/demo?start=1">{t("demoNav")}</a>
          <a href="/login">{t("signIn")}</a>
          <a href={CONTACT}>{t("cta")}</a>
          <a href={`/?lang=${other}`} lang={other}>
            {locale === "ar" ? "English" : "العربية"}
          </a>
          <span className="lp-muted">© 2026 Qubell</span>
        </footer>
      </main>
    </div>
  );
}

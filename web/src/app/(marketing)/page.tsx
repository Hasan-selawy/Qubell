/* eslint-disable @next/next/no-html-link-for-pages -- ?lang= links must reach proxy.ts, which sets the cookie. */
import {
  BellRing,
  Cake,
  Check,
  CircleCheck,
  Clock,
  Coffee,
  CupSoda,
  Globe,
  Palette,
  Plug,
  QrCode,
  Receipt,
  ShieldCheck,
  ShoppingBag,
  Smartphone,
  Store,
  TabletSmartphone,
  Utensils,
} from "lucide-react";
import type { Metadata } from "next";
import { getLocale, getTranslations } from "next-intl/server";
import { BrandStudio } from "./_components/BrandStudio";
import { Faq } from "./_components/Faq";
import { LanguageSample } from "./_components/LanguageSample";
import { Logo, QMark } from "./_components/Logo";
import { Marquee } from "./_components/Marquee";
import { PhoneScreen } from "./_components/PhoneScreen";
import { SlipQr } from "./_components/SlipQr";
import { Story } from "./_components/Story";
import { VenuesNav } from "./_components/VenuesNav";

const CONTACT = "mailto:info@qubell.store";

const highlightIcons = [Receipt, QrCode, BellRing, Globe, Palette, Store, Plug, ShieldCheck];
const advantageIcons = [BellRing, Smartphone, Palette, Store, Plug, ShieldCheck];
const venueDetails = [
  { icon: Coffee, number: "17", tone: "venue-card--teal" },
  { icon: Utensils, number: "58", tone: "venue-card--terracotta" },
  { icon: Store, number: "203", tone: "venue-card--cobalt" },
  { icon: Cake, number: "31", tone: "venue-card--forest" },
  { icon: CupSoda, number: "96", tone: "venue-card--plum" },
  { icon: ShoppingBag, number: "120", tone: "venue-card--slate" },
];
const branchRows = [
  { count: 612, width: "w-[100%]" },
  { count: 451, width: "w-[73.6928%]" },
  { count: 221, width: "w-[36.1111%]" },
];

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
  const locale = (await getLocale()) as "ar" | "en";
  const dir = locale === "ar" ? "rtl" : "ltr";
  const place = t("place");
  const branch = t("branch");
  const phone = {
    place,
    branch,
    ready: t("ready"),
    collect: t("collectIt"),
    enjoy: t("enjoy"),
  };
  const highlights = t.raw("highlights") as string[];
  const steps = t.raw("steps") as { title: string; copy: string }[];
  const advantages = t.raw("advantages") as { title: string; copy: string }[];
  const venues = t.raw("venues") as { name: string; copy: string }[];
  const branchNames = t.raw("branches") as string[];
  const setupItems = t.raw("setupItems") as string[];
  const faqs = t.raw("faqs") as { q: string; a: string }[];
  const palettes = t.raw("palettes") as string[];

  return (
    <div className="min-h-screen" data-landing data-locale={locale}>
      <header className="site-header">
        <a href="#main-content" className="skip-link">
          {t("skip")}
        </a>
        <div className="mx-auto flex h-[76px] max-w-[1200px] items-center gap-10 px-5">
          <a href="#top" aria-label={t("home")}>
            <Logo />
          </a>
          <nav aria-label={t("mainNav")} className="hidden items-center gap-7 text-[15px] font-medium md:flex">
            <a href="/demo?start=1">{t("demoNav")}</a>
            <a href="#guests">{t("howItWorks")}</a>
            <a href="#advantages">{t("advantagesNav")}</a>
            <a href="#faq">{t("questions")}</a>
          </nav>
          <div className="ms-auto flex items-center gap-4 sm:gap-6">
            <a
              href={`/?lang=${locale === "ar" ? "en" : "ar"}`}
              lang={locale === "ar" ? "en" : "ar"}
              className="hidden font-semibold text-primary-deep sm:inline"
            >
              {locale === "ar" ? "English" : "العربية"}
            </a>
            <a href="/login" className="hidden font-semibold sm:inline">
              {t("signIn")}
            </a>
            <a
              href="/demo?start=1"
              className="rounded-xl bg-primary px-4 py-3 text-sm font-semibold text-primary-foreground sm:px-6 sm:text-[15px]"
            >
              {t("tryNow")}
            </a>
          </div>
        </div>
      </header>
      <main id="main-content" tabIndex={-1}>
        <section
          id="top"
          className="mx-auto grid max-w-[1200px] items-center gap-12 px-5 py-16 lg:grid-cols-2 lg:py-20"
        >
          <div>
            <h1 className="hero-heading">
              {t("heroLine1")}
              <br />
              {t("heroLine2")}
            </h1>
            <p className="mt-6 max-w-xl text-xl leading-relaxed text-secondary-foreground">{t("heroBody")}</p>
            <div className="mt-9 flex flex-wrap gap-3">
              <a
                href="/demo?start=1"
                className="inline-flex items-center justify-center rounded-xl bg-primary px-7 py-3.5 font-semibold text-primary-foreground"
              >
                {t("tryNow")}
              </a>
              <a
                href="#guests"
                className="inline-flex items-center justify-center gap-2 rounded-xl border-2 border-input/50 bg-card px-7 py-3.5 font-semibold"
              >
                <Receipt className="h-5 w-5" aria-hidden="true" />
                {t("howItWorks")}
              </a>
            </div>
            <p className="mt-4 text-sm text-muted-foreground">{t("heroNote")}</p>
          </div>
          <div className="relative isolate flex h-[570px] min-w-0 items-center justify-center overflow-hidden sm:h-[640px]">
            <div className="absolute h-[620px] w-[620px] rounded-full border border-primary/20" />
            <div className="absolute h-[540px] w-[540px] rounded-full border-2 border-primary/30" />
            <div className="absolute ms-24 h-[420px] w-[420px] rounded-full bg-primary-soft" />
            <div className="relative ms-12 h-[548px] w-[280px] max-w-full min-w-0 shrink-0 rounded-[40px] bg-ink p-2.5 shadow-phone sm:ms-32 sm:h-[628px] sm:w-[320px]">
              <div className="h-full overflow-hidden rounded-[32px]">
                <PhoneScreen copy={phone} locale={locale} />
              </div>
            </div>
            <div className="absolute start-0 top-[240px] w-52 origin-left scale-75 -rotate-6 bg-card px-6 py-5 text-center text-ink shadow-phone sm:start-6 sm:top-[180px] sm:scale-100">
              <p className="text-sm font-bold">{place}</p>
              <p className="text-[11px] text-muted-foreground">{t("slipMeta")}</p>
              <div className="my-3 border-t-2 border-dashed border-ink" />
              <p className="text-xs font-semibold">{t("receiptNumber")}</p>
              <p className="text-4xl font-extrabold tracking-tight" dir="ltr">
                #142
              </p>
              <div className="my-2 flex justify-center">
                <SlipQr className="fill-ink" size={96} />
              </div>
              <p className="text-[11px] text-muted-foreground">{t("scanToFollow")}</p>
            </div>
          </div>
        </section>

        <Marquee
          label={t("highlightsLabel")}
          pauseLabel={t("pauseHighlights")}
          items={highlights.map((text, index) => {
            const Icon = highlightIcons[index]!;
            return { icon: <Icon aria-hidden="true" />, text };
          })}
        />

        <section id="guests" className="story-section">
          <div className="page-width section-space">
            <div className="section-intro">
              <h2 className="section-heading">
                {t("storyTitle1")}
                <br />
                {t("storyTitle2")}
              </h2>
              <p className="section-description">{t("storyBody")}</p>
            </div>
            <Story
              steps={steps}
              phone={
                <div className="story-phone">
                  <div dir={dir} lang={locale} className="story-screen story-screen--scan" data-screen="0">
                    <span className="story-place">
                      {place} · {branch}
                    </span>
                    <SlipQr className="story-qr" />
                    <strong className="story-number" dir="ltr">
                      #142
                    </strong>
                    <span className="story-note">{t("scanToFollow")}</span>
                  </div>
                  <div dir={dir} lang={locale} className="story-screen story-screen--preparing" data-screen="1">
                    <span className="story-place">
                      {place} · {branch}
                    </span>
                    <span className="story-badge">
                      <Clock size={16} />
                      {t("preparing")}
                    </span>
                    <strong className="story-number" dir="ltr">
                      #142
                    </strong>
                    <span className="story-note">{t("preparingNote")}</span>
                  </div>
                  <div dir={dir} lang={locale} className="story-screen story-screen--ready" data-screen="2">
                    <span className="story-place">
                      {place} · {branch}
                    </span>
                    <span className="story-bell">
                      <BellRing className="story-ring" size={34} />
                    </span>
                    <span className="story-status">{t("ready")}</span>
                    <strong className="story-number" dir="ltr">
                      #142
                    </strong>
                    <span className="story-note">{t("collectIt")}</span>
                  </div>
                  <div dir={dir} lang={locale} className="story-screen story-screen--collected" data-screen="3">
                    <span className="story-place">
                      {place} · {branch}
                    </span>
                    <span className="story-bell">
                      <CircleCheck size={34} />
                    </span>
                    <span className="story-status">{t("collected")}</span>
                    <strong className="story-number" dir="ltr">
                      #142
                    </strong>
                    <span className="story-note">{t("enjoy")}</span>
                  </div>
                </div>
              }
            />
          </div>
        </section>

        <section id="advantages" className="advantages-section" aria-labelledby="advantages-title">
          <div className="page-width section-space">
            <div className="section-intro">
              <h2 id="advantages-title" className="section-heading">
                {t("advantagesTitle")}
              </h2>
              <p className="section-description">{t("advantagesBody")}</p>
            </div>
            <ul className="advantages-grid">
              {advantages.map((item, index) => {
                const Icon = advantageIcons[index]!;
                return (
                  <li key={item.title} className="advantage-card">
                    <span className="advantage-icon">
                      <Icon size={28} aria-hidden="true" />
                    </span>
                    <h3>{item.title}</h3>
                    <p>{item.copy}</p>
                  </li>
                );
              })}
            </ul>
          </div>
        </section>

        <section id="venues" className="venues-section" aria-labelledby="venues-title">
          <div className="page-width venues-head">
            <div>
              <h2 id="venues-title" className="section-heading">
                {t("venuesTitle")}
              </h2>
              <p className="section-description mt-4">{t("venuesBody")}</p>
            </div>
            <VenuesNav previous={t("previous")} next={t("next")} rtl={dir === "rtl"} />
          </div>
          <div className="venues-scroller" tabIndex={0} role="region" aria-label={t("venuesLabel")} data-venues>
            <ul className="venues-track">
              {venues.map((venue, index) => {
                const detail = venueDetails[index]!;
                const Icon = detail.icon;
                return (
                  <li key={venue.name} className={`venue-card ${detail.tone}`}>
                    <div className="venue-top">
                      <Icon className="venue-icon" size={40} aria-hidden="true" />
                      <span className="venue-ticket">
                        <BellRing size={14} aria-hidden="true" />
                        {t("ready")} <bdi dir="ltr">#{detail.number}</bdi>
                      </span>
                    </div>
                    <div className="venue-body">
                      <h3>{venue.name}</h3>
                      <p>{venue.copy}</p>
                    </div>
                  </li>
                );
              })}
            </ul>
          </div>
        </section>

        <section id="brand" className="brand-section">
          <BrandStudio
            locale={locale}
            copy={{
              ...phone,
              title1: t("brandTitle1"),
              title2: t("brandTitle2"),
              body: t("brandBody"),
              restaurantName: t("restaurantName"),
              fallbackName: t("yourRestaurant"),
              chooseColor: t("chooseColor"),
              paletteNames: palettes,
              note: t("brandNote"),
              guestsSee: t("guestsSee"),
              preview: t("brandPreview"),
              caption: t("brandCaption"),
            }}
          />
        </section>

        <section id="owners" className="owner-section">
          <div className="page-width section-space">
            <div className="section-intro">
              <h2 className="section-heading">
                {t("ownersTitle1")}
                <br />
                {t("ownersTitle2")}
              </h2>
              <p className="section-description">{t("ownersBody")}</p>
            </div>
            <div className="owner-layout">
              <div className="report-panel">
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <h3 className="text-xl font-bold">{t("reportTitle")}</h3>
                  <span className="sample-label">{t("sampleReport")}</span>
                </div>
                <div className="report-metrics">
                  <div>
                    <p>{t("orders")}</p>
                    <strong>1,284</strong>
                  </div>
                  <div>
                    <p>{t("prepTime")}</p>
                    <strong>
                      7 <span>{t("min")}</span>
                    </strong>
                  </div>
                  <div>
                    <p>{t("pickupTime")}</p>
                    <strong>
                      2 <span>{t("min")}</span>
                    </strong>
                  </div>
                </div>
                <div className="report-branches">
                  {branchRows.map((row, index) => (
                    <div key={row.count}>
                      <span>{branchNames[index]}</span>
                      <div className="report-bar">
                        <span className={row.width} />
                      </div>
                      <strong>{row.count}</strong>
                    </div>
                  ))}
                </div>
                <p className="mt-6 text-xs text-muted-foreground">{t("sampleNote")}</p>
              </div>
              <div className="owner-details">
                <div>
                  <h3>{t("separateTitle")}</h3>
                  <p>{t("separateBody")}</p>
                </div>
                <div id="languages">
                  <h3>{t("languagesTitle")}</h3>
                  <p>{t("languagesBody")}</p>
                  <LanguageSample locale={locale} toArabic={t("switchToAr")} toEnglish={t("switchToEn")} />
                </div>
                <div>
                  <h3>{t("mistakesTitle")}</h3>
                  <p>{t("mistakesBody")}</p>
                </div>
              </div>
            </div>
          </div>
        </section>

        <section id="setup" className="border-t bg-card">
          <div className="mx-auto max-w-[1200px] px-5 py-24">
            <h2 className="display text-4xl md:text-[56px]">{t("setupTitle")}</h2>
            <div className="mt-12 grid gap-5 md:grid-cols-2">
              <div className="rounded-3xl border border-primary/40 bg-primary-soft p-7 sm:p-9">
                <span className="inline-flex items-center gap-2 text-sm font-bold text-primary-deep">
                  <Check className="h-5 w-5" aria-hidden="true" /> {t("availableToday")}
                </span>
                <h3 className="mt-5 text-2xl font-bold">{t("receiptLinked")}</h3>
                <ul className="mt-6 space-y-4">
                  {setupItems.map((item) => (
                    <li key={item} className="flex gap-3">
                      <Check className="mt-0.5 h-5 w-5 shrink-0 text-primary-deep" aria-hidden="true" />
                      {item}
                    </li>
                  ))}
                </ul>
              </div>
              <div className="rounded-3xl border bg-background p-7 sm:p-9">
                <span className="inline-flex items-center gap-2 text-sm font-bold text-muted-foreground">
                  <Plug className="h-5 w-5" aria-hidden="true" /> {t("integration")}
                </span>
                <h3 className="mt-5 text-2xl font-bold">{t("worksWithPos")}</h3>
                <p className="mt-4 leading-relaxed text-muted-foreground">{t("posBody")}</p>
                <ul className="mt-6 grid gap-3 sm:grid-cols-2">
                  <li className="flex items-center gap-3 rounded-2xl border bg-card p-4 font-semibold">
                    <span className="grid h-10 w-10 shrink-0 place-items-center rounded-xl bg-primary-soft text-primary-deep">
                      <Plug className="h-5 w-5" aria-hidden="true" />
                    </span>
                    {t("connectPos")}
                  </li>
                  <li className="flex items-center gap-3 rounded-2xl border bg-card p-4 font-semibold">
                    <span className="grid h-10 w-10 shrink-0 place-items-center rounded-xl bg-primary-soft text-primary-deep">
                      <TabletSmartphone className="h-5 w-5" aria-hidden="true" />
                    </span>
                    {t("useDevice")}
                  </li>
                </ul>
              </div>
            </div>
          </div>
        </section>

        <section id="faq" className="border-t">
          <div className="faq-wrap">
            <div className="faq-intro">
              <h2 className="display text-4xl md:text-[56px]">
                {t("faqTitle1")}
                <br />
                {t("faqTitle2")}
              </h2>
              <p className="section-description">{t("faqBody")}</p>
            </div>
            <Faq items={faqs} />
          </div>
        </section>

        <section id="next-step" className="relative overflow-hidden bg-ink text-ink-foreground">
          <div className="pointer-events-none absolute top-1/2 left-1/2 h-[520px] w-[520px] -translate-x-1/2 -translate-y-1/2 rounded-full border-2 border-primary/15" />
          <div className="pointer-events-none absolute top-1/2 left-1/2 h-[330px] w-[330px] -translate-x-1/2 -translate-y-1/2 rounded-full border-2 border-primary/40" />
          <div className="relative flex flex-col items-center px-5 py-28 text-center">
            <QMark className="h-24 w-24" />
            <h2 className="display mt-6 text-4xl md:text-6xl">{t("closingTitle")}</h2>
            <p className="mt-5 max-w-xl text-lg text-ink-foreground/75">{t("closingBody")}</p>
            <div className="mt-8 flex flex-wrap justify-center gap-3">
              <a href={CONTACT} className="rounded-xl bg-primary px-7 py-3.5 font-semibold text-primary-foreground">
                {t("cta")}
              </a>
              <a href="/login" className="rounded-xl border-2 border-ink-foreground/40 px-7 py-3.5 font-semibold">
                {t("signIn")}
              </a>
            </div>
          </div>
          <footer className="site-footer">
            <div className="site-footer-grid">
              <div className="site-footer-brand">
                <Logo reversed />
                <p>{t("footerTagline")}</p>
              </div>
              <nav aria-label={t("product")} className="site-footer-col">
                <h3>{t("product")}</h3>
                <a href="#guests">{t("howItWorks")}</a>
                <a href="#advantages">{t("advantagesNav")}</a>
                <a href="#setup">{t("setup")}</a>
              </nav>
              <nav aria-label={t("account")} className="site-footer-col">
                <h3>{t("account")}</h3>
                <a href="/login">{t("signIn")}</a>
                <a href="/login?role=owner">{t("owner")}</a>
                <a href="/login?role=counter">{t("cashier")}</a>
                <a href="#faq">{t("questions")}</a>
              </nav>
              <div className="site-footer-col">
                <h3>{t("language")}</h3>
                <a href="/?lang=en" lang="en">
                  English
                </a>
                <a href="/?lang=ar" lang="ar">
                  العربية
                </a>
              </div>
            </div>
            <div className="site-footer-bottom">
              <span>© 2026 Qubell</span>
              <a href="#top">{t("backToTop")}</a>
            </div>
          </footer>
        </section>
      </main>
    </div>
  );
}

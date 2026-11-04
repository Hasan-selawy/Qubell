import { BellRing } from "lucide-react";

export interface PhoneCopy {
  place: string;
  branch: string;
  ready: string;
  collect: string;
  enjoy: string;
}

/** The READY screen shown inside the hero phone. */
export function PhoneScreen({ copy, locale }: { copy: PhoneCopy; locale: string }) {
  return (
    <div
      dir={locale === "ar" ? "rtl" : "ltr"}
      lang={locale}
      className="flex h-full flex-col bg-primary px-4 pt-6 pb-4 text-primary-foreground"
    >
      <div className="flex items-center justify-center gap-2">
        <span className="min-w-0 text-center text-xs font-semibold break-words">
          {copy.place} · {copy.branch}
        </span>
      </div>
      <div className="flex flex-1 flex-col items-center justify-center gap-2 text-center">
        <div className="relative mb-2 grid h-20 w-20 place-items-center rounded-full bg-ink ring-[12px] ring-primary-deep/25">
          <BellRing className="h-9 w-9 animate-ring text-primary" aria-hidden="true" />
        </div>
        <span className="text-4xl font-extrabold tracking-tight">{copy.ready}</span>
        <span dir="ltr" className="text-6xl font-extrabold tracking-[-0.04em]">
          #142
        </span>
        <span className="text-sm font-semibold">{copy.collect}</span>
      </div>
      <p className="rounded-xl bg-ink px-2 py-3 text-center text-xs font-semibold text-ink-foreground">{copy.enjoy}</p>
    </div>
  );
}

"use client";

import { BellRing, Check } from "lucide-react";
import { useState } from "react";

const palettes = [
  { background: "#14bba6", foreground: "#101b2d", classes: "bg-[#14bba6] text-[#101b2d]" },
  { background: "#a63d27", foreground: "#ffffff", classes: "bg-[#a63d27] text-[#ffffff]" },
  { background: "#3053b5", foreground: "#ffffff", classes: "bg-[#3053b5] text-[#ffffff]" },
  { background: "#17664e", foreground: "#ffffff", classes: "bg-[#17664e] text-[#ffffff]" },
  { background: "#713c86", foreground: "#ffffff", classes: "bg-[#713c86] text-[#ffffff]" },
];

interface Copy {
  title1: string;
  title2: string;
  body: string;
  restaurantName: string;
  fallbackName: string;
  chooseColor: string;
  paletteNames: string[];
  note: string;
  guestsSee: string;
  preview: string;
  caption: string;
  place: string;
  branch: string;
  ready: string;
  collect: string;
  enjoy: string;
}

export function BrandStudio({ copy, locale }: { copy: Copy; locale: string }) {
  const [name, setName] = useState(copy.place);
  const [selected, setSelected] = useState(0);
  const palette = palettes[selected]!;
  const dir = locale === "ar" ? "rtl" : "ltr";

  return (
    <div className="page-width brand-layout section-space">
      <div className="brand-copy">
        <h2 className="section-heading">
          {copy.title1}
          <br />
          {copy.title2}
        </h2>
        <p className="section-description mt-6">{copy.body}</p>
        <div className="brand-controls">
          <label htmlFor="restaurant-name" className="mb-2 block text-sm font-semibold">
            {copy.restaurantName}
          </label>
          <input
            id="restaurant-name"
            className="studio-input w-full"
            value={name}
            maxLength={32}
            onChange={(event) => setName(event.target.value)}
          />
          <fieldset className="mt-7">
            <legend className="text-sm font-semibold">{copy.chooseColor}</legend>
            <div className="brand-swatches">
              {palettes.map((option, index) => (
                <label
                  key={option.background}
                  className={`brand-swatch ${option.classes}`}
                  // Label click (not force-clicking the clipped radio) is what guests use; keep React in sync.
                  onClick={() => setSelected(index)}
                >
                  <input
                    type="radio"
                    className="sr-only"
                    name="brand-palette"
                    aria-label={copy.paletteNames[index]}
                    checked={selected === index}
                    onChange={() => setSelected(index)}
                  />
                  <span className="swatch-check" aria-hidden="true">
                    {selected === index ? <Check size={22} /> : null}
                  </span>
                </label>
              ))}
            </div>
          </fieldset>
          <p className="mt-4 flex items-center justify-between text-sm">
            <span className="font-semibold">{copy.paletteNames[selected]}</span>
            <span className="text-muted-foreground" data-testid="brand-palette-hex">
              {palette.background.toUpperCase()}
            </span>
          </p>
        </div>
        <p className="brand-note">{copy.note}</p>
      </div>
      <div className="brand-stage" style={{ "--preview-color": palette.background } as React.CSSProperties}>
        <div className="brand-stage-label">
          <span className="status-dot" />
          {copy.guestsSee}
        </div>
        <div className="max-w-full min-w-0 rounded-[40px] bg-ink p-2.5 shadow-phone brand-phone">
          <div className="h-full overflow-hidden rounded-[32px]">
            <div
              dir={dir}
              lang={locale}
              className="flex h-full flex-col px-4 pt-6 pb-4"
              role="img"
              aria-label={copy.preview}
              style={{ backgroundColor: palette.background, color: palette.foreground }}
            >
              <div className="flex items-center justify-center gap-2">
                <span className="min-w-0 text-center text-xs font-semibold break-words">
                  {name.trim() || copy.fallbackName} · {copy.branch}
                </span>
              </div>
              <div className="flex flex-1 flex-col items-center justify-center gap-2 text-center">
                <div className="relative mb-2 grid h-20 w-20 place-items-center rounded-full bg-ink ring-[12px] ring-primary-deep/25">
                  <BellRing className="h-9 w-9 animate-ring" style={{ color: palette.background }} aria-hidden="true" />
                </div>
                <span className="text-4xl font-extrabold tracking-tight">{copy.ready}</span>
                <span dir="ltr" className="text-6xl font-extrabold tracking-[-0.04em]">
                  #142
                </span>
                <span className="text-sm font-semibold">{copy.collect}</span>
              </div>
              <p className="rounded-xl bg-ink px-2 py-3 text-center text-xs font-semibold text-ink-foreground">
                {copy.enjoy}
              </p>
            </div>
          </div>
        </div>
        <p className="brand-stage-caption">{copy.caption}</p>
      </div>
    </div>
  );
}

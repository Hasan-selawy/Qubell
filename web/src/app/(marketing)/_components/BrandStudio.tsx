"use client";

import { useState } from "react";

const palettes = [
  { background: "#14bba6", foreground: "#0b1220" },
  { background: "#a63d27", foreground: "#ffffff" },
  { background: "#3053b5", foreground: "#ffffff" },
  { background: "#17664e", foreground: "#ffffff" },
  { background: "#713c86", foreground: "#ffffff" },
];

interface Copy {
  restaurantName: string;
  fallbackName: string;
  chooseColor: string;
  paletteNames: string[];
  note: string;
  guestsSee: string;
  preview: string;
  place: string;
  branch: string;
  ready: string;
  collect: string;
}

export function BrandStudio({ copy }: { copy: Copy }) {
  const [name, setName] = useState(copy.place);
  const [selected, setSelected] = useState(0);
  const palette = palettes[selected]!;
  const label = name.trim() || copy.fallbackName;

  return (
    <div className="lp-two" id="brand">
      <div style={{ display: "flex", flexDirection: "column", gap: 18 }}>
        <label className="lp-label" htmlFor="restaurant-name">
          {copy.restaurantName}
        </label>
        <input
          id="restaurant-name"
          className="lp-field"
          value={name}
          maxLength={32}
          onChange={(event) => setName(event.target.value)}
        />
        <fieldset style={{ border: 0, padding: 0, margin: 0 }}>
          <legend className="lp-label">{copy.chooseColor}</legend>
          <div className="lp-sw">
            {palettes.map((option, index) => (
              <label
                key={option.background}
                className="brand-swatch"
                style={{ background: option.background, color: option.foreground }}
                onClick={() => setSelected(index)}
              >
                <input
                  type="radio"
                  name="brand-palette"
                  aria-label={copy.paletteNames[index]}
                  checked={selected === index}
                  onChange={() => setSelected(index)}
                />
                {selected === index ? "✓" : null}
              </label>
            ))}
          </div>
        </fieldset>
        <p style={{ display: "flex", justifyContent: "space-between", gap: 12, margin: 0 }}>
          <span style={{ fontWeight: 600 }}>{copy.paletteNames[selected]}</span>
          <span className="lp-muted" data-testid="brand-palette-hex">
            {palette.background.toUpperCase()}
          </span>
        </p>
        <p className="lp-muted">{copy.note}</p>
      </div>
      <div
        role="img"
        aria-label={copy.preview}
        className="lp-mini"
        style={{ background: palette.background, color: palette.foreground }}
      >
        <div className="lp-band" style={{ background: "transparent", color: "inherit" }}>
          <span className="lp-logo" aria-hidden="true">
            {Array.from(label).slice(0, 1).join("")}
          </span>
          <span>
            <b>{label}</b>
            <span style={{ display: "block", fontSize: 14 }}>{copy.branch}</span>
          </span>
        </div>
        <div style={{ padding: 20, display: "flex", flexDirection: "column", gap: 8 }}>
          <span className="lp-eye" style={{ color: "inherit" }}>
            {copy.guestsSee}
          </span>
          <span className="qb-n" style={{ fontSize: 72 }}>
            142
          </span>
          <b>{copy.ready}</b>
          <span>{copy.collect}</span>
        </div>
      </div>
    </div>
  );
}

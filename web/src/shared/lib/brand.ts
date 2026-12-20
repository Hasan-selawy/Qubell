/** Only validated solid colors become CSS values. */
export const isBrandColor = (value: unknown): value is string =>
  typeof value === "string" && /^#[0-9a-f]{6}$/i.test(value);

/** The more readable of black and white on the given color. */
export function inkFor(color: string): "#000000" | "#ffffff" {
  const [r = 0, g = 0, b = 0] = [1, 3, 5].map((index) => {
    const channel = parseInt(color.slice(index, index + 2), 16) / 255;
    return channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4;
  });
  const luminance = r * 0.2126 + g * 0.7152 + b * 0.0722;
  return (luminance + 0.05) / 0.05 >= 1.05 / (luminance + 0.05) ? "#000000" : "#ffffff";
}

export const BRAND_CSS_KEYS = [
  "--accent",
  "--accent-ink",
  "--restaurant-secondary",
  "--restaurant-secondary-ink",
  "--secondary",
  "--on-secondary",
  "--brand",
  "--on-brand",
  "--ready-bg",
  "--ready-fg",
] as const;

export interface BrandAppearance {
  branded: boolean;
  twoTone: boolean;
  vars: Record<string, string> | null;
  css: string;
}

export function brandVariables(primary: string | null, secondary: string | null): Record<string, string> | null {
  if (!isBrandColor(primary)) return null;
  const second = isBrandColor(secondary) ? secondary : primary;
  const primaryInk = inkFor(primary);
  const secondaryInk = inkFor(second);
  return {
    "--accent": primary,
    "--accent-ink": primaryInk,
    "--restaurant-secondary": second,
    "--restaurant-secondary-ink": secondaryInk,
    "--secondary": second,
    "--on-secondary": secondaryInk,
    "--brand": primary,
    "--on-brand": primaryInk,
    "--ready-bg": primary,
    "--ready-fg": primaryInk,
  };
}

export function applyBrandVars(vars: Record<string, string> | null): void {
  if (typeof document === "undefined") return;
  const root = document.documentElement.style;
  if (!vars) {
    for (const name of BRAND_CSS_KEYS) root.removeProperty(name);
    return;
  }
  for (const name of BRAND_CSS_KEYS) {
    const value = vars[name];
    if (value) root.setProperty(name, value);
    else root.removeProperty(name);
  }
}

export function brandAppearance(primary: string | null, secondary: string | null): BrandAppearance {
  if (!isBrandColor(primary)) return { branded: false, twoTone: false, vars: null, css: "" };
  const vars = brandVariables(primary, secondary);
  if (!vars) return { branded: false, twoTone: false, vars: null, css: "" };
  const second = vars["--restaurant-secondary"]!;
  const twoTone = second.toLowerCase() !== primary.toLowerCase();
  const declarations = Object.entries(vars).map(([name, value]) => `${name}:${value}`);
  // Match [data-theme] specificity so theme rules in tokens.css never mask restaurant colors.
  return {
    branded: true,
    twoTone,
    vars,
    css: `:root,:root[data-theme="light"],:root[data-theme="dark"]{${declarations.join(";")}}`,
  };
}

/** Up to two initials, for a restaurant that has not uploaded a logo. */
export const restaurantInitials = (name: string) =>
  name
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map((word) => Array.from(word)[0])
    .join("")
    .toUpperCase();

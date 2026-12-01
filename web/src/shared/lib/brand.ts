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

export interface BrandAppearance {
  branded: boolean;
  twoTone: boolean;
  css: string;
}

export function brandVariables(primary: string, secondary: string | null): Record<string, string> | null {
  if (!isBrandColor(primary)) return null;
  const second = isBrandColor(secondary) ? secondary : primary;
  return {
    "--accent": primary,
    "--accent-ink": inkFor(primary),
    "--restaurant-secondary": second,
    "--restaurant-secondary-ink": inkFor(second),
    "--brand": primary,
    "--on-brand": inkFor(primary),
    "--ready-bg": primary,
    "--ready-fg": inkFor(primary),
  };
}

export function brandAppearance(primary: string | null, secondary: string | null): BrandAppearance {
  if (!isBrandColor(primary)) return { branded: false, twoTone: false, css: "" };
  const vars = brandVariables(primary, secondary);
  if (!vars) return { branded: false, twoTone: false, css: "" };
  const second = vars["--restaurant-secondary"]!;
  const twoTone = second.toLowerCase() !== primary.toLowerCase();
  const declarations = Object.entries(vars).map(([name, value]) => `${name}:${value}`);
  return { branded: true, twoTone, css: `:root{${declarations.join(";")}}` };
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

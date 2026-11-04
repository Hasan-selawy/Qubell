export const LOCALE_COOKIE = "qubell-locale";
export const THEME_COOKIE = "qubell-theme";

export const locales = ["ar", "en"] as const;
export type Locale = (typeof locales)[number];
export const defaultLocale: Locale = "ar";

export const themes = ["light", "dark"] as const;
export type Theme = (typeof themes)[number];

export const isLocale = (value: unknown): value is Locale => locales.includes(value as Locale);
export const isTheme = (value: unknown): value is Theme => themes.includes(value as Theme);

export const YEAR_SECONDS = 31536000;

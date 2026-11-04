import ar from "../../src/i18n/messages/ar.json" with { type: "json" };
import en from "../../src/i18n/messages/en.json" with { type: "json" };

const messages = { ar, en };

/** Journeys assert the same strings users read, in the language of the matrix cell. */
export const copy = (locale: "ar" | "en") => messages[locale];

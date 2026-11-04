"use client";

import { Clock } from "lucide-react";
import { useState } from "react";

const sample = {
  en: { order: "Your order", status: "Preparing" },
  ar: { order: "طلبك", status: "قيد التحضير" },
};

export function LanguageSample({ locale, toArabic, toEnglish }: { locale: "ar" | "en"; toArabic: string; toEnglish: string }) {
  const [language, setLanguage] = useState(locale);
  return (
    <>
      <div dir={language === "ar" ? "rtl" : "ltr"} lang={language} className="language-sample">
        <div>
          <span>{sample[language].order}</span>
          <strong dir="ltr">#142</strong>
        </div>
        <span className="order-label is-preparing">
          <Clock size={14} aria-hidden="true" />
          <span>{sample[language].status}</span>
        </span>
      </div>
      <button
        type="button"
        className="quiet-button mt-3"
        onClick={() => setLanguage(language === "ar" ? "en" : "ar")}
      >
        {language === "ar" ? toEnglish : toArabic}
      </button>
    </>
  );
}

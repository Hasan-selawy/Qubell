"use client";

import { ChevronLeft, ChevronRight } from "lucide-react";

export function VenuesNav({ previous, next, rtl }: { previous: string; next: string; rtl: boolean }) {
  function step(direction: number) {
    const venues = document.querySelector("[data-venues]");
    const card = venues?.querySelector("li");
    const distance = (card ? card.getBoundingClientRect().width : 300) + 20;
    const reduced = matchMedia("(prefers-reduced-motion: reduce)").matches;
    venues?.scrollBy({ left: direction * distance * (rtl ? -1 : 1), behavior: reduced ? "auto" : "smooth" });
  }
  return (
    <div className="venues-nav">
      <button type="button" aria-label={previous} onClick={() => step(-1)}>
        <ChevronLeft size={22} aria-hidden="true" />
      </button>
      <button type="button" aria-label={next} onClick={() => step(1)}>
        <ChevronRight size={22} aria-hidden="true" />
      </button>
    </div>
  );
}

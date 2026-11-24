"use client";

import { useState } from "react";

export function Faq({ items }: { items: { q: string; a: string }[] }) {
  const [open, setOpen] = useState<number | null>(0);
  return (
    <div className="lp-faq">
      {items.map((item, index) => {
        const expanded = open === index;
        return (
          <div key={item.q}>
            <button
              type="button"
              id={`faq-question-${index}`}
              aria-expanded={expanded}
              aria-controls={`faq-answer-${index}`}
              onClick={() => setOpen(expanded ? null : index)}
            >
              {item.q}
            </button>
            <p id={`faq-answer-${index}`} aria-labelledby={`faq-question-${index}`} hidden={!expanded}>
              {item.a}
            </p>
          </div>
        );
      })}
    </div>
  );
}

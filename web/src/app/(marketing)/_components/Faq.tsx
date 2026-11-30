"use client";

import { Minus, Plus } from "lucide-react";
import { useState } from "react";

export function Faq({ items }: { items: { q: string; a: string }[] }) {
  const [open, setOpen] = useState<number | null>(0);
  return (
    <div className="call-faq">
      {items.map((item, index) => {
        const expanded = open === index;
        return (
          <div className="call-faq-item" key={item.q}>
            <h3>
              <button
                type="button"
                id={`faq-question-${index}`}
                aria-expanded={expanded}
                aria-controls={`faq-answer-${index}`}
                onClick={() => setOpen(expanded ? null : index)}
              >
                <span>{item.q}</span>
                {expanded ? (
                  <Minus aria-hidden size={22} strokeWidth={2} />
                ) : (
                  <Plus aria-hidden size={22} strokeWidth={2} />
                )}
              </button>
            </h3>
            <p id={`faq-answer-${index}`} role="region" aria-labelledby={`faq-question-${index}`} hidden={!expanded}>
              {item.a}
            </p>
          </div>
        );
      })}
    </div>
  );
}

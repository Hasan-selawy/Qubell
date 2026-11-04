"use client";

import { Minus, Plus } from "lucide-react";
import { useState } from "react";

export function Faq({ items }: { items: { q: string; a: string }[] }) {
  const [open, setOpen] = useState<number | null>(0);
  return (
    <div className="faq-list">
      {items.map((item, index) => {
        const expanded = open === index;
        return (
          <div key={item.q} className="border-b">
            <button
              type="button"
              id={`faq-question-${index}`}
              aria-expanded={expanded}
              aria-controls={`faq-answer-${index}`}
              className="flex w-full items-center justify-between py-6 text-start text-xl font-semibold"
              onClick={() => setOpen(expanded ? null : index)}
            >
              {item.q}
              <span className="grid h-9 w-9 flex-none place-items-center rounded-full bg-secondary">
                {expanded ? <Minus className="h-4 w-4" aria-hidden="true" /> : <Plus className="h-4 w-4" aria-hidden="true" />}
              </span>
            </button>
            <p
              id={`faq-answer-${index}`}
              aria-labelledby={`faq-question-${index}`}
              className="-mt-2 pb-6 text-lg text-muted-foreground"
              hidden={!expanded}
            >
              {item.a}
            </p>
          </div>
        );
      })}
    </div>
  );
}

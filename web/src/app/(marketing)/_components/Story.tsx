"use client";

import { useEffect, useRef, useState, type ReactNode } from "react";

/** Four steps; the phone follows whichever step is crossing the middle of the viewport. */
export function Story({ phone, steps }: { phone: ReactNode; steps: { title: string; copy: string }[] }) {
  const [state, setState] = useState(0);
  const list = useRef<HTMLOListElement>(null);

  useEffect(() => {
    const items = list.current?.querySelectorAll<HTMLElement>("[data-story-step]");
    if (!items) return;
    const observer = new IntersectionObserver(
      (entries) => {
        for (const entry of entries) {
          if (entry.isIntersecting) setState(Number((entry.target as HTMLElement).dataset.storyStep));
        }
      },
      { rootMargin: "-50% 0px -40% 0px" },
    );
    items.forEach((item) => observer.observe(item));
    return () => observer.disconnect();
  }, []);

  return (
    <div className="story" data-story data-state={state}>
      <div className="story-visual" aria-hidden="true">
        {phone}
        <div className="story-dots">
          {steps.map((step, index) => (
            <span key={step.title} data-dot={index} />
          ))}
        </div>
      </div>
      <ol ref={list} className="story-steps">
        {steps.map((step, index) => (
          <li key={step.title} className="story-step" data-story-step={index}>
            <span className="story-step-index">0{index + 1}</span>
            <h3>{step.title}</h3>
            <p>{step.copy}</p>
          </li>
        ))}
      </ol>
    </div>
  );
}

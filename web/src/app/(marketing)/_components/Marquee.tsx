"use client";

import { Pause, Play } from "lucide-react";
import { useState, type ReactNode } from "react";

export function Marquee({ items, label, pauseLabel }: { items: { icon: ReactNode; text: string }[]; label: string; pauseLabel: string }) {
  const [paused, setPaused] = useState(false);
  return (
    <div className="marquee" data-marquee data-paused={paused ? "" : undefined}>
      <div className="marquee-viewport">
        {[0, 1].map((copy) => (
          <ul key={copy} className="marquee-track" aria-label={copy === 0 ? label : undefined} aria-hidden={copy === 1 ? true : undefined}>
            {items.map(({ icon, text }) => (
              <li key={text}>
                {icon}
                {text}
              </li>
            ))}
          </ul>
        ))}
      </div>
      <button type="button" className="marquee-toggle" aria-pressed={paused} aria-label={pauseLabel} onClick={() => setPaused(!paused)}>
        {paused ? <Play size={16} aria-hidden="true" /> : <Pause size={16} aria-hidden="true" />}
      </button>
    </div>
  );
}

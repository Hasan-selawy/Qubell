"use client";

import { useState } from "react";

const NUMBERS = [141, 142, 143, 144];

export function HeroStage({
  atCounter,
  sample,
  onPhone,
  preparing,
  ready,
  aheadLabels,
  next,
  collect,
  markReady,
}: {
  atCounter: string;
  sample: string;
  onPhone: string;
  preparing: string;
  ready: string;
  /** Plural-correct "N orders ahead" for N = 1, 2, 3. */
  aheadLabels: string[];
  next: string;
  collect: string;
  markReady: string;
}) {
  const [done, setDone] = useState<number[]>([]);
  const guestReady = done.includes(144);
  const waiting = NUMBERS.filter((number) => number < 144 && !done.includes(number));
  const target = waiting[0] ?? (guestReady ? null : 144);
  const aheadCount = waiting.length;

  return (
    <div className="lp-stage">
      <div className="lp-side">
        <div className="lp-sidehead">
          <span className="lp-eye">{atCounter}</span>
          <span className="lp-muted lp-sample">{sample}</span>
        </div>
        <div className="lp-orders">
          {NUMBERS.map((number) => {
            const isReady = done.includes(number);
            return (
              <div
                key={number}
                className="lp-o"
                data-s={isReady ? "ready" : "preparing"}
                data-me={number === 144 ? "1" : "0"}
              >
                <b>{number}</b>
                <span>{isReady ? ready : preparing}</span>
              </div>
            );
          })}
        </div>
        <button
          type="button"
          className="lp-btn"
          data-v="bell"
          data-z="lg"
          data-w="full"
          disabled={target == null}
          onClick={() => target != null && setDone((current) => [...current, target])}
        >
          {target == null ? ready : markReady.replace("{number}", String(target))}
        </button>
      </div>
      <div className="lp-g" data-ready={guestReady ? "1" : "0"} aria-live="polite">
        <span className="lp-eye">{onPhone}</span>
        <div className="lp-status">
          <span className="qb-n lp-gnum">144</span>
          <span>
            <span className="lp-word">{guestReady ? ready : preparing}</span>
            <span className="lp-detail">
              {guestReady ? collect : aheadCount === 0 ? next : aheadLabels[aheadCount - 1]}
            </span>
          </span>
        </div>
        <div className="qb-rail" aria-hidden="true">
          <span className="qb-tab" data-me="1">
            144
          </span>
          {Array.from({ length: Math.min(aheadCount, 3) }, (_, index) => (
            <span className="qb-tab" key={index} />
          ))}
          <span className="qb-belldot" />
        </div>
      </div>
    </div>
  );
}

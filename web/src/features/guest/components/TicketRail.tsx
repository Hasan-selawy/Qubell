"use client";

import { useEffect, useRef, useState, type CSSProperties } from "react";

const VISIBLE = 4;
const LEAVE_MS = 900;

type RailState = "preparing" | "ready";

/**
 * The kitchen ticket rail: the guest's ticket hangs behind the orders ahead and slides one slot
 * toward the bell whenever one of them is done. Slots count outward from the bell (1 = next to it).
 * Ahead tickets are keyed by their distance from the guest's ticket, so the one nearest the bell
 * is the one that leaves and every other ticket keeps its identity and slides.
 */
export function TicketRail({
  number,
  ordersAhead,
  state,
  stale,
}: {
  number: number;
  ordersAhead: number | null;
  state: RailState;
  stale: boolean;
}) {
  const ahead = state === "preparing" ? (ordersAhead ?? 0) : 0;
  const shown = Math.min(ahead, VISIBLE);
  const more = ahead - shown;
  const mine = shown + (more > 0 ? 1 : 0) + 1;

  const [leaving, setLeaving] = useState<number[]>([]);
  const previous = useRef(ahead);
  const nextId = useRef(0);
  useEffect(() => {
    if (ahead < previous.current) {
      const id = nextId.current++;
      // Render a ghost of the ticket that just finished; it lifts off at the bell, then goes.
      queueMicrotask(() => setLeaving((list) => [...list, id]));
      const timer = window.setTimeout(() => setLeaving((list) => list.filter((item) => item !== id)), LEAVE_MS);
      previous.current = ahead;
      return () => window.clearTimeout(timer);
    }
    previous.current = ahead;
    return undefined;
  }, [ahead]);

  const slot = (value: number) => ({ "--slot": value }) as CSSProperties;

  return (
    <div
      className="tr"
      data-state={state}
      data-ahead={ordersAhead ?? ""}
      data-stale={stale ? "1" : undefined}
      data-testid="ticket-rail"
      aria-hidden="true"
    >
      <span className="tr-bar" />
      {leaving.map((id) => (
        <span key={`leaving-${id}`} className="tr-ticket tr-leaving" style={slot(1)} />
      ))}
      {Array.from({ length: shown }, (_, index) => {
        const fromMine = index + 1;
        return (
          <span
            key={`front-${fromMine}`}
            className="tr-ticket"
            data-testid="ticket-ahead"
            style={slot(shown - fromMine + 1)}
          />
        );
      })}
      {more > 0 ? (
        <span className="tr-more" data-testid="ticket-more" style={slot(shown + 1)}>
          <bdi dir="ltr">+{more}</bdi>
        </span>
      ) : null}
      <span
        className="tr-ticket tr-mine"
        data-testid="ticket-mine"
        style={{ "--slot": mine, "--chars": `#${number}`.length } as CSSProperties}
      >
        <bdi dir="ltr">#{number}</bdi>
      </span>
      <span className="tr-bell" />
    </div>
  );
}

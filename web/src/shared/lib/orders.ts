export const orderStatuses = ["PREPARING", "READY", "COLLECTED", "CANCELLED"] as const;
export type OrderStatus = (typeof orderStatuses)[number];

/** Undo of collection expires at exactly this many seconds on the server. */
export const UNDO_COLLECT_SECONDS = 30;

export const isOrderStatus = (value: string): value is OrderStatus => orderStatuses.includes(value as OrderStatus);

export function reviewDestination(value: string | null | undefined): string | null {
  if (!value) return null;
  try {
    const url = new URL(value);
    return url.protocol === "https:" && !url.username && !url.password ? url.href : null;
  } catch {
    return null;
  }
}

export function undoSecondsLeft(collectedAt: string | null, now: number): number {
  if (!collectedAt) return 0;
  const elapsed = Math.max(0, Math.floor((now - Date.parse(collectedAt)) / 1000));
  const left = UNDO_COLLECT_SECONDS - elapsed;
  return left > 0 ? left : 0;
}

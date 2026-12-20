import { describe, expect, it } from "vitest";
import { UNDO_COLLECT_SECONDS, undoSecondsLeft } from "./orders";

describe("undoSecondsLeft", () => {
  it("uses a 30-second collection undo window", () => {
    expect(UNDO_COLLECT_SECONDS).toBe(30);
    const collectedAt = "2026-12-20T10:00:00.000Z";
    const base = Date.parse(collectedAt);

    expect(undoSecondsLeft(collectedAt, base)).toBe(30);
    expect(undoSecondsLeft(collectedAt, base + 29_000)).toBe(1);
    expect(undoSecondsLeft(collectedAt, base + 30_000)).toBe(0);
    expect(undoSecondsLeft(collectedAt, base + 31_000)).toBe(0);
    expect(undoSecondsLeft(collectedAt, base - 5_000)).toBe(30);
    expect(undoSecondsLeft(null, base)).toBe(0);
  });
});

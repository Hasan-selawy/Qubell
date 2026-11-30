// @vitest-environment jsdom
import { beforeEach, expect, it, vi } from "vitest";

class FakeAudio {
  static made: FakeAudio[] = [];
  src: string;
  muted = false;
  loop = false;
  paused = true;
  currentTime = 0;
  preload = "";
  play = vi.fn(() => {
    this.paused = false;
    return Promise.resolve();
  });
  pause = vi.fn(() => {
    this.paused = true;
  });
  constructor(src: string) {
    this.src = src;
    FakeAudio.made.push(this);
  }
}

beforeEach(() => {
  vi.resetModules();
  vi.useFakeTimers();
  FakeAudio.made = [];
  vi.stubGlobal("Audio", FakeAudio);
  // jsdom has no Web Audio; the media element must carry the alarm on its own.
  vi.stubGlobal("AudioContext", undefined);
});

it("plays an audible buzz inside the Follow tap, then keeps looping muted", async () => {
  const { unlockSound } = await import("./readySound");
  unlockSound();
  const [buzzer] = FakeAudio.made;
  expect(buzzer?.src).toBe("/sounds/ready-buzzer.wav");
  expect(buzzer?.play).toHaveBeenCalledTimes(1);
  expect(buzzer?.muted).toBe(false);
  await vi.advanceTimersByTimeAsync(500);
  expect(buzzer?.paused).toBe(false);
  expect(buzzer?.loop).toBe(true);
  expect(buzzer?.muted).toBe(true);
});

it("does not cut the confirmation short when nothing is ringing", async () => {
  const { stopSound, unlockSound } = await import("./readySound");
  unlockSound();
  stopSound();
  expect(FakeAudio.made[0]?.pause).not.toHaveBeenCalled();
});

it("unmutes the looping buzzer on READY and mutes it again when the alarm stops", async () => {
  const { startSound, stopSound, unlockSound } = await import("./readySound");
  unlockSound();
  await vi.advanceTimersByTimeAsync(500);
  const buzzer = FakeAudio.made[0]!;
  startSound();
  expect(buzzer.loop).toBe(true);
  expect(buzzer.muted).toBe(false);
  await vi.advanceTimersByTimeAsync(5000);
  expect(buzzer.paused).toBe(false);
  expect(buzzer.muted).toBe(false);
  stopSound();
  expect(buzzer.paused).toBe(false);
  expect(buzzer.muted).toBe(true);
});

it("stops the muted loop when the guest stops following", async () => {
  const { releaseSound, startSound, unlockSound } = await import("./readySound");
  unlockSound();
  await vi.advanceTimersByTimeAsync(500);
  const buzzer = FakeAudio.made[0]!;
  startSound();
  releaseSound();
  expect(buzzer.loop).toBe(false);
  expect(buzzer.paused).toBe(true);
});

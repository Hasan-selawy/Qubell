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

it("plays an audible buzz inside the Follow tap, never a muted unlock", async () => {
  const { unlockSound } = await import("./readySound");
  unlockSound();
  const [buzzer] = FakeAudio.made;
  expect(buzzer?.src).toBe("/sounds/ready-buzzer.wav");
  expect(buzzer?.play).toHaveBeenCalledTimes(1);
  expect(buzzer?.muted).toBe(false);
  await vi.advanceTimersByTimeAsync(500);
  expect(buzzer?.paused).toBe(true);
});

it("does not cut the confirmation short when nothing is ringing", async () => {
  const { stopSound, unlockSound } = await import("./readySound");
  unlockSound();
  stopSound();
  expect(FakeAudio.made[0]?.pause).not.toHaveBeenCalled();
});

it("loops the buzzer from READY until the guest stops it", async () => {
  const { startSound, stopSound, unlockSound } = await import("./readySound");
  unlockSound();
  await vi.advanceTimersByTimeAsync(500);
  const buzzer = FakeAudio.made[0]!;
  startSound();
  expect(buzzer.loop).toBe(true);
  expect(buzzer.play).toHaveBeenCalledTimes(2);
  // The confirmation timer must not silence an alarm that is now ringing.
  await vi.advanceTimersByTimeAsync(5000);
  expect(buzzer.paused).toBe(false);
  stopSound();
  expect(buzzer.loop).toBe(false);
  expect(buzzer.paused).toBe(true);
});

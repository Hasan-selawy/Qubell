/**
 * The single owner of the READY buzzer. Browsers only allow sound after a tap, so unlockSound() must run
 * inside the Follow gesture; nothing here ever starts on page load.
 *
 * iPhones only trust a media element that played audibly inside the tap, so the tap plays a short real
 * buzz (which also tells the guest that sound works) instead of a muted unlock. READY then loops that same
 * element. HTML audio is the main path because Web Audio is silenced by the iPhone ring/silent switch; the
 * Web Audio buzz is the fallback.
 *
 * The same tap starts a second element that loops a keep-awake track until the guest stops following.
 * Phones suspend a background page once its audio stops, which would hide READY until the guest returns:
 * Chrome only spares pages it counts as audible (muted or silent audio does not count), and an iPhone
 * refuses new playback once all of a page's audio has ended. The track is a 30 Hz tone far below what a
 * phone speaker reproduces, loud enough digitally for Chrome to count it, and longer than five seconds so
 * Android keeps it as media.
 */
const BUZZER_URL = "/sounds/ready-buzzer.wav";
const KEEP_AWAKE_URL = "/sounds/keep-awake.wav";
const CONFIRM_MS = 450;
const FALLBACK_REPEAT_MS = 2100;

let media: HTMLAudioElement | undefined;
let keepAwake: HTMLAudioElement | undefined;
let context: AudioContext | undefined;
let confirmTimer: ReturnType<typeof setTimeout> | undefined;
let fallbackTimer: ReturnType<typeof setInterval> | undefined;
let ringing = false;
let following = false;

interface AudioSessionNavigator {
  audioSession?: { type: string };
}

/** Safari 17+: route page audio like media playback, so the ring/silent switch does not mute it. */
function preferPlaybackSession(): void {
  const session = (navigator as Navigator & AudioSessionNavigator).audioSession;
  if (!session) return;
  try {
    session.type = "playback";
  } catch {
    // Older engines expose the object read-only; HTML audio still plays.
  }
}

export function unlockSound(): void {
  preferPlaybackSession();
  if (!media) {
    media = new Audio(BUZZER_URL);
    media.preload = "auto";
  }
  if (!keepAwake) {
    keepAwake = new Audio(KEEP_AWAKE_URL);
    keepAwake.preload = "auto";
    keepAwake.loop = true;
  }
  following = true;
  document.addEventListener("visibilitychange", onVisible);
  void keepAwake.play().catch(() => undefined);

  const element = media;
  // A short audible buzz inside the tap: the unlock iPhones accept, and proof to the guest that sound is on.
  clearTimeout(confirmTimer);
  element.loop = false;
  element.currentTime = 0;
  void element
    .play()
    .then(() => {
      confirmTimer = setTimeout(() => {
        if (ringing) return;
        element.pause();
        element.currentTime = 0;
      }, CONFIRM_MS);
    })
    .catch(() => undefined);

  try {
    context ??= new AudioContext();
    // One silent sample started inside the gesture unlocks Web Audio on iOS as well.
    const silence = context.createBufferSource();
    silence.buffer = context.createBuffer(1, 1, 22050);
    silence.connect(context.destination);
    silence.start();
    void context.resume().catch(() => undefined);
  } catch {
    context = undefined;
  }
}

/** The fallback: the same three rattling pulses, drawn with oscillators. */
function synthBuzz(audio: AudioContext): void {
  const start = audio.currentTime + 0.02;
  for (let pulse = 0; pulse < 3; pulse++) {
    const at = start + pulse * 0.44;
    const gain = audio.createGain();
    gain.gain.setValueAtTime(0.0001, at);
    gain.gain.exponentialRampToValueAtTime(0.32, at + 0.006);
    gain.gain.setValueAtTime(0.32, at + 0.3);
    gain.gain.exponentialRampToValueAtTime(0.0001, at + 0.32);
    // The rattle: a 32 Hz square wave drives the pulse's loudness.
    const rattle = audio.createOscillator();
    const depth = audio.createGain();
    rattle.type = "square";
    rattle.frequency.value = 32;
    depth.gain.value = 0.14;
    rattle.connect(depth).connect(gain.gain);
    gain.connect(audio.destination);
    for (const [frequency, level] of [
      [740, 1],
      [1480, 0.45],
    ] as const) {
      const voice = audio.createOscillator();
      const mix = audio.createGain();
      voice.type = "square";
      voice.frequency.value = frequency;
      mix.gain.value = level;
      voice.connect(mix).connect(gain);
      voice.start(at);
      voice.stop(at + 0.33);
    }
    rattle.start(at);
    rattle.stop(at + 0.33);
  }
}

function startFallback(): void {
  if (fallbackTimer !== undefined || !context) return;
  const audio = context;
  void audio.resume().catch(() => undefined);
  const buzz = () => {
    if (audio.state === "running") synthBuzz(audio);
  };
  buzz();
  fallbackTimer = setInterval(buzz, FALLBACK_REPEAT_MS);
}

function ring(): void {
  if (!media) {
    startFallback();
    return;
  }
  clearTimeout(confirmTimer);
  media.loop = true;
  if (!media.paused) return;
  media.currentTime = 0;
  media.play().catch(startFallback);
}

/** A phone that slept may have paused the audio; pick it back up when the page is seen again. */
function onVisible(): void {
  if (document.visibilityState !== "visible") return;
  if (following && keepAwake?.paused) void keepAwake.play().catch(() => undefined);
  if (ringing) ring();
}

/** Buzzes now and keeps buzzing until stopSound(). */
export function startSound(): void {
  if (ringing) return;
  ringing = true;
  document.addEventListener("visibilitychange", onVisible);
  ring();
}

/** Silences the alarm. A no-op while nothing rings, so it never cuts the confirmation buzz short. */
export function stopSound(): void {
  if (!ringing) return;
  ringing = false;
  if (!following) document.removeEventListener("visibilitychange", onVisible);
  clearInterval(fallbackTimer);
  fallbackTimer = undefined;
  if (media) {
    media.loop = false;
    media.pause();
  }
}

/** Ends following: silences any alarm and stops the keep-awake track. */
export function releaseSound(): void {
  following = false;
  stopSound();
  clearTimeout(confirmTimer);
  document.removeEventListener("visibilitychange", onVisible);
  media?.pause();
  keepAwake?.pause();
}

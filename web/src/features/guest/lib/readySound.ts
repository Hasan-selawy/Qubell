/**
 * The single owner of the READY chime. Browsers only allow audio after a tap, so unlock() must run
 * inside the Follow gesture; nothing here ever starts on page load. The Web Audio tone is the fallback
 * for browsers that refuse the media element.
 */
const CHIME_URL = "/sounds/ready-chime.wav";
const REPEAT_MS = 6000;

let media: HTMLAudioElement | undefined;
let context: AudioContext | undefined;
let timer: ReturnType<typeof setInterval> | undefined;

export function unlockSound(): void {
  if (!media) {
    media = new Audio(CHIME_URL);
    media.preload = "auto";
  }
  const element = media;
  element.muted = true;
  void element
    .play()
    .then(() => {
      element.pause();
      element.currentTime = 0;
      element.muted = false;
    })
    .catch(() => {
      element.muted = false;
    });
  context ??= new AudioContext();
  void context.resume().catch(() => undefined);
}

function tone(audio: AudioContext): void {
  const start = audio.currentTime + 0.02;
  for (const [index, frequency] of [1046.5, 783.99].entries()) {
    const oscillator = audio.createOscillator();
    const gain = audio.createGain();
    const at = start + index * 0.42;
    oscillator.frequency.value = frequency;
    gain.gain.setValueAtTime(0.0001, at);
    gain.gain.exponentialRampToValueAtTime(0.28, at + 0.012);
    gain.gain.exponentialRampToValueAtTime(0.0001, at + 1.25);
    oscillator.connect(gain).connect(audio.destination);
    oscillator.start(at);
    oscillator.stop(at + 1.3);
  }
}

function chime(): void {
  if (!media) return;
  media.currentTime = 0;
  media.play().catch(() => {
    if (context?.state === "running") tone(context);
  });
}

/** Rings now and keeps ringing until stopSound(). */
export function startSound(): void {
  if (timer !== undefined) return;
  chime();
  timer = setInterval(chime, REPEAT_MS);
}

export function stopSound(): void {
  clearInterval(timer);
  timer = undefined;
  media?.pause();
}

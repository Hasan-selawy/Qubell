// Synthesizes public/sounds/ready-buzzer.wav: the guest page's READY alarm, a counter-pager style buzz.
// Three rattling pulses then a short gap; the page loops the file until the guest taps "On my way".
// Energy sits between 700 Hz and 3 kHz, where phone speakers are loudest. Run: node scripts/sounds/buzzer.mjs
import { writeFileSync } from "node:fs";

const RATE = 22050;
const PULSE = 0.32;
const GAP = 0.12;
const REST = 0.9;
const PULSES = 3;

const total = Math.round((PULSES * PULSE + (PULSES - 1) * GAP + REST) * RATE);
const samples = new Float32Array(total);
const square = (t, hz) => (Math.sin(2 * Math.PI * hz * t) >= 0 ? 1 : -1);

for (let p = 0; p < PULSES; p++) {
  const start = Math.round(p * (PULSE + GAP) * RATE);
  const length = Math.round(PULSE * RATE);
  for (let i = 0; i < length; i++) {
    const t = i / RATE;
    // A rattle: a hard 32 Hz on/off chop over two square voices, then soft clipping for loudness.
    const rattle = Math.sin(2 * Math.PI * 32 * t) > -0.35 ? 1 : 0.18;
    const voice = 0.62 * square(t, 740) + 0.3 * square(t, 1480) + 0.08 * square(t, 2960);
    const edge = Math.min(1, i / (0.004 * RATE), (length - i) / (0.004 * RATE));
    samples[start + i] = Math.tanh(2.2 * voice * rattle) * edge;
  }
}

const peak = samples.reduce((max, value) => Math.max(max, Math.abs(value)), 0);
const scale = (0.89 / peak) * 32767; // -1 dBFS
const data = Buffer.alloc(total * 2);
samples.forEach((value, i) => data.writeInt16LE(Math.round(value * scale), i * 2));

const header = Buffer.alloc(44);
header.write("RIFF", 0);
header.writeUInt32LE(36 + data.length, 4);
header.write("WAVEfmt ", 8);
header.writeUInt32LE(16, 16);
header.writeUInt16LE(1, 20); // PCM
header.writeUInt16LE(1, 22); // mono
header.writeUInt32LE(RATE, 24);
header.writeUInt32LE(RATE * 2, 28);
header.writeUInt16LE(2, 32);
header.writeUInt16LE(16, 34);
header.write("data", 36);
header.writeUInt32LE(data.length, 40);

const out = new URL("../../public/sounds/ready-buzzer.wav", import.meta.url);
writeFileSync(out, Buffer.concat([header, data]));
console.log(`wrote ${out.pathname} (${(total / RATE).toFixed(2)}s, ${header.length + data.length} bytes)`);

// Synthesizes public/sounds/keep-awake.wav: the loop that keeps a following guest's page awake in the background.
// A 30 Hz tone that phone speakers cannot reproduce, at -54 dBFS: above Chrome's silence threshold (about -72 dBFS),
// so Chrome counts the page as audible. 10 seconds, because Android only treats media over 5 seconds as playback;
// a whole number of cycles, so the loop has no click. Run: node scripts/sounds/keep-awake.mjs
import { writeFileSync } from "node:fs";

const RATE = 8000;
const SECONDS = 10;
const HZ = 30;
const AMPLITUDE = 64; // of 32767: -54 dBFS

const total = RATE * SECONDS;
const data = Buffer.alloc(total * 2);
for (let i = 0; i < total; i++) {
  data.writeInt16LE(Math.round(AMPLITUDE * Math.sin((2 * Math.PI * HZ * i) / RATE)), i * 2);
}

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

const out = new URL("../../public/sounds/keep-awake.wav", import.meta.url);
writeFileSync(out, Buffer.concat([header, data]));
console.log(`wrote ${out.pathname} (${SECONDS}s, ${header.length + data.length} bytes)`);

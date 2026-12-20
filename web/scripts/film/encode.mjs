// Encodes the frames filmed by footage.spec.ts into the landing page's WebM clips and poster stills.
// Uses the ffmpeg build Playwright installs (VP9 only), so no extra tooling is needed.
import { spawnSync } from "node:child_process";
import { createRequire } from "node:module";
import { existsSync, mkdirSync, readdirSync, readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url));
// sharp ships with Next (image optimisation); borrow it for the poster stills.
const sharp = createRequire(createRequire(import.meta.url).resolve("next/package.json"))("sharp");
const FILM = path.resolve(here, "../../.film/receipt");
const OUT = path.resolve(here, "../../public/media/landing");
const PW = path.join(process.env.LOCALAPPDATA ?? path.join(process.env.HOME ?? "", ".cache"), "ms-playwright");
const ffmpegDir = readdirSync(PW)
  .filter((name) => name.startsWith("ffmpeg-"))
  .sort()
  .at(-1);
const FFMPEG = path.join(PW, ffmpegDir, process.platform === "win32" ? "ffmpeg-win64.exe" : "ffmpeg-linux");

/** clip -> [source reel, first mark, last mark, output width]; marks come from marks.json. */
const CLIPS = {
  journey: ["journey", null, null, 540],
  scan: ["journey", "scan", "rail", 540],
  rail: ["journey", "rail", "ready", 540],
  ready: ["journey", "ready", "end", 540],
  counter: ["counter", null, null, 1280],
  "kitchen-grill": ["kitchen-grill", null, null, 420],
  "kitchen-coffee": ["kitchen-coffee", null, null, 420],
};

async function encode(frames, width, fps, target, poster, stillOnly) {
  if (!stillOnly) {
    const input = Buffer.concat(frames.map((file) => readFileSync(file)));
    const video = spawnSync(
      FFMPEG,
      [
        "-hide_banner",
        "-loglevel",
        "error",
        "-y",
        "-f",
        "image2pipe",
        "-c:v",
        "mjpeg",
        "-framerate",
        String(fps),
        "-i",
        "pipe:0",
        "-vf",
        `scale=${width}:-2:flags=lanczos,format=yuv420p`,
        "-c:v",
        "libvpx-vp9",
        "-b:v",
        "0",
        "-crf",
        "30",
        "-row-mt",
        "1",
        "-deadline",
        "good",
        "-cpu-used",
        "2",
        "-an",
        `${target}.webm`,
      ],
      { input, maxBuffer: 1 << 30 },
    );
    if (video.status !== 0) throw new Error(video.stderr.toString());
  }
  const still = frames[poster ?? Math.min(frames.length - 1, Math.round(frames.length * 0.6))];
  return sharp(readFileSync(still)).resize({ width }).jpeg({ quality: 78, mozjpeg: true }).toFile(`${target}.jpg`);
}

for (const locale of ["ar", "en"]) {
  mkdirSync(path.join(OUT, locale), { recursive: true });
  for (const [clip, [reel, from, to, width]] of Object.entries(CLIPS)) {
    if (process.argv.includes("--guest") && reel === "counter") continue;
    const dir = path.join(FILM, locale, reel);
    if (!existsSync(path.join(dir, "marks.json"))) {
      console.warn(`skip ${locale}/${clip}: not filmed`);
      continue;
    }
    const { fps, frames: total, marks } = JSON.parse(readFileSync(path.join(dir, "marks.json"), "utf8"));
    const first = from ? marks[from] : 0;
    const last = to ? marks[to] : total;
    const files = [];
    for (let frame = first + 1; frame <= last; frame++)
      files.push(path.join(dir, `f-${String(frame).padStart(5, "0")}.jpg`));
    // The waiting poster shows the full queue before staff begin calling orders.
    await encode(
      files,
      width,
      fps,
      path.join(OUT, locale, clip),
      clip === "rail" ? 0 : undefined,
      clip.startsWith("kitchen-"),
    );
    console.log(`${locale}/${clip}: ${files.length} frames`);
  }
}

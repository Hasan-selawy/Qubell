// Contact sheet: lays frames side by side in a browser page and screenshots it.
import { chromium } from "@playwright/test";
import { readFileSync } from "node:fs";
const [dir, out, ...frames] = process.argv.slice(2);
const imgs = frames.map(
  (f) =>
    `<img src="data:image/jpeg;base64,${readFileSync(`${dir}/f-${f.padStart(5, "0")}.jpg`).toString("base64")}"><b>${f}</b>`,
);
const b = await chromium.launch();
const p = await b.newPage({ viewport: { width: 1800, height: 900 } });
await p.setContent(
  `<style>body{margin:0;display:flex;flex-wrap:wrap;gap:6px;background:#888}div{width:${Math.floor(1800 / Math.min(6, frames.length)) - 8}px}img{width:100%;display:block}b{font:14px sans-serif}</style>${imgs.map((i) => `<div>${i}</div>`).join("")}`,
);
await p.screenshot({ path: out, fullPage: true });
await b.close();

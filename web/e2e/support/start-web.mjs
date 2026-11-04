// Serves the production standalone build the way web.Dockerfile will. `pnpm build` must run first.
import { spawn } from "node:child_process";
import { cpSync, existsSync } from "node:fs";

if (!existsSync(".next/standalone/server.js")) {
  console.error("Run pnpm build before pnpm e2e.");
  process.exit(1);
}

cpSync("public", ".next/standalone/public", { recursive: true });
cpSync(".next/static", ".next/standalone/.next/static", { recursive: true });

const server = spawn(process.execPath, ["server.js"], {
  cwd: ".next/standalone",
  stdio: "inherit",
  env: { ...process.env, PORT: process.env.WEB_PORT ?? "3100", HOSTNAME: "0.0.0.0" },
});
server.on("exit", (code) => process.exit(code ?? 1));

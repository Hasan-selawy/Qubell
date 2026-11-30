import "server-only";
import { get } from "node:http";
import { cache } from "react";
import { serverConfig } from "@/shared/config/server";
import type { components } from "./schema";

export type Branding = components["schemas"]["RestaurantResponse"];

const TIMEOUT_MS = 5000;

/** node:http rather than fetch: fetch silently drops a custom Host header. */
function getJson(url: string, host: string): Promise<{ status: number; body: string }> {
  return new Promise((resolve, reject) => {
    const request = get(url, { headers: { host, accept: "application/json" }, timeout: TIMEOUT_MS }, (response) => {
      const chunks: Buffer[] = [];
      response.on("data", (chunk: Buffer) => chunks.push(chunk));
      response.on("end", () =>
        resolve({ status: response.statusCode ?? 500, body: Buffer.concat(chunks).toString("utf8") }),
      );
      response.on("error", reject);
    });
    request.on("timeout", () => request.destroy(new Error("timeout")));
    request.on("error", reject);
  });
}

/**
 * Server-rendered public branding. The API resolves tenants from the Host header, so this
 * request presents the restaurant's public host while connecting to the internal address.
 */
export const fetchBranding = cache(async (slug: string): Promise<Branding | null> => {
  try {
    const prefix = serverConfig.singleHost ? `/r/${slug}` : "";
    const url = `${serverConfig.apiUrl}${prefix}/api/v1/public/tenants/${encodeURIComponent(slug)}/branding`;
    const { status, body } = await getJson(
      url,
      serverConfig.singleHost ? serverConfig.rootDomain : `${slug}.${serverConfig.rootDomain}`,
    );
    if (status !== 200) return null;
    return (JSON.parse(body) as { data: Branding | null }).data;
  } catch {
    return null;
  }
});

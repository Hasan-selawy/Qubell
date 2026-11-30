const slugPattern = /^[a-z0-9][a-z0-9-]{1,38}[a-z0-9]$/;

// Mirrors Qubell.Shared.Constants.ReservedSubdomains.
const reserved = new Set([
  "www",
  "admin",
  "api",
  "app",
  "static",
  "assets",
  "cdn",
  "mail",
  "smtp",
  "status",
  "support",
  "help",
  "docs",
  "staging",
  "stg",
  "dev",
  "test",
]);

export const isRestaurantSlug = (slug: string) => slugPattern.test(slug) && !reserved.has(slug);

export function workspacePrefix(pathname: string): string {
  const [, kind, slug] = pathname.split("/");
  if (kind === "admin") return "/admin";
  return kind === "r" && slug && isRestaurantSlug(slug) ? `/r/${slug}` : "";
}

export type HostTarget =
  { kind: "marketing" } | { kind: "admin" } | { kind: "tenant"; slug: string } | { kind: "unknown" };

export function classifyHost(host: string | null, rootDomain: string): HostTarget {
  const name = host?.split(":")[0]?.toLowerCase();
  const root = rootDomain.toLowerCase();
  if (!name) return { kind: "unknown" };
  if (name === root || name === `www.${root}`) return { kind: "marketing" };
  if (name === `admin.${root}`) return { kind: "admin" };
  if (!name.endsWith(`.${root}`)) return { kind: "unknown" };
  const slug = name.slice(0, -(root.length + 1));
  return isRestaurantSlug(slug) ? { kind: "tenant", slug } : { kind: "unknown" };
}

/** The internal route for a public path, or null when the host owns no such surface. */
export function internalPath(target: HostTarget, pathname: string): string | null {
  switch (target.kind) {
    case "marketing":
      return pathname;
    case "admin":
      return pathname === "/" ? "/admin" : `/admin${pathname}`;
    case "tenant":
      return pathname === "/" ? `/t/${target.slug}/counter` : `/t/${target.slug}${pathname}`;
    case "unknown":
      return null;
  }
}

/** Internal prefixes are rewrite targets only; a browser asking for them directly gets a 404. */
export function isInternalPath(pathname: string): boolean {
  return /^\/(t|admin)(\/|$)/.test(pathname);
}

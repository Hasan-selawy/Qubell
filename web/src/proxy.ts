import { NextResponse, type NextRequest } from "next/server";
import { isLocale, LOCALE_COOKIE, YEAR_SECONDS } from "@/shared/config/preferences";
import { classifyHost, internalPath, isInternalPath, workspacePrefix } from "@/shared/lib/hosts";

const development = process.env.NODE_ENV === "development";

function contentSecurityPolicy(nonce: string, demoGuest: boolean): string {
  return [
    "default-src 'self'",
    `script-src 'self' 'nonce-${nonce}'${development ? " 'unsafe-eval'" : ""}`,
    `style-src 'self' 'nonce-${nonce}'`,
    "style-src-attr 'unsafe-inline'",
    "img-src 'self' data: blob:",
    "font-src 'self'",
    "connect-src 'self'",
    "media-src 'self'",
    "worker-src 'self'",
    "manifest-src 'self'",
    "object-src 'none'",
    "base-uri 'self'",
    "form-action 'self'",
    demoGuest ? "frame-ancestors 'self'" : "frame-ancestors 'none'",
  ].join("; ");
}

export function proxy(request: NextRequest) {
  const nonce = btoa(crypto.randomUUID());
  const policy = contentSecurityPolicy(nonce, /^\/demo\/o\/[a-f0-9]{64}$/.test(request.nextUrl.pathname));
  const { pathname } = request.nextUrl;
  const host = request.headers.get("host");
  const root = process.env.ROOT_DOMAIN ?? "qubell.store";
  const singleHost = process.env.SINGLE_HOST === "true";
  const onRoot = host?.split(":")[0]?.toLowerCase() === root.toLowerCase();
  const scope = singleHost && onRoot ? workspacePrefix(pathname) : "";
  const scopedSlug = scope.startsWith("/r/") ? scope.slice(3) : null;
  const target = scopedSlug
    ? { kind: "tenant" as const, slug: scopedSlug }
    : singleHost && !onRoot
      ? { kind: "unknown" as const }
      : classifyHost(host, root);

  // Plain language links on the landing page work without JavaScript and leave the URL clean.
  const language = request.nextUrl.searchParams.get("lang");
  if (target.kind === "marketing" && isLocale(language)) {
    const clean = request.nextUrl.clone();
    clean.searchParams.delete("lang");
    const redirect = NextResponse.redirect(clean);
    redirect.cookies.set(LOCALE_COOKIE, language, { path: "/", maxAge: YEAR_SECONDS, sameSite: "lax" });
    return redirect;
  }

  const headers = new Headers(request.headers);
  headers.delete("x-qubell-tenant");
  headers.set("x-nonce", nonce);
  headers.set("content-security-policy", policy);
  if (target.kind === "tenant") headers.set("x-qubell-tenant", target.slug);

  const publicPath = scopedSlug ? pathname.slice(scope.length) || "/" : pathname;
  const destination =
    scope === "/admin" ? pathname : isInternalPath(publicPath) ? null : internalPath(target, publicPath);
  const url = new URL(`${destination ?? "/not-found"}${request.nextUrl.search}`, request.url);

  const response = NextResponse.rewrite(url, { request: { headers } });
  response.headers.set("Content-Security-Policy", policy);
  response.headers.set("X-Content-Type-Options", "nosniff");
  response.headers.set("Referrer-Policy", "no-referrer");
  response.headers.set("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
  if (!development) response.headers.set("Strict-Transport-Security", "max-age=31536000; includeSubDomains");
  return response;
}

export const config = {
  matcher: [
    "/((?!api/|hubs/|health|_next/static|_next/image|brand/|fonts/|icons/|sounds/|sw\\.js|manifest\\.webmanifest|favicon\\.ico).*)",
  ],
};

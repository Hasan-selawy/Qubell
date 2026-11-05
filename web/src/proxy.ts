import { NextResponse, type NextRequest } from "next/server";
import { isLocale, LOCALE_COOKIE, YEAR_SECONDS } from "@/shared/config/preferences";
import { classifyHost, internalPath, isInternalPath } from "@/shared/lib/hosts";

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
  const target = classifyHost(request.headers.get("host"), process.env.ROOT_DOMAIN ?? "qubell.store");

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

  const destination = isInternalPath(pathname) ? null : internalPath(target, pathname);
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

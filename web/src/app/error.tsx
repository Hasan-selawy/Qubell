"use client";

import "@/styles/globals.css";

/** Rendered outside the intl provider, so it stays bilingual and text-only. */
export default function ErrorPage({ reset }: { reset: () => void }) {
  return (
    <main className="flex min-h-svh flex-col items-center justify-center gap-5 p-8 text-center">
      <h1 className="text-2xl font-extrabold">
        <span lang="ar">حدث خطأ</span> / <span lang="en">Something went wrong</span>
      </h1>
      <button type="button" className="min-h-tap rounded-control bg-brand px-5 font-semibold text-on-brand" onClick={reset}>
        <span lang="ar">حاول مجدداً</span> / <span lang="en">Try again</span>
      </button>
    </main>
  );
}

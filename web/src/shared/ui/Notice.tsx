import type { ReactNode } from "react";

const tones = {
  error: "bg-danger-bg text-danger-text",
  warning: "bg-warn-bg text-warn",
  success: "bg-brand-soft text-brand-text",
};

export function Notice({ tone = "error", children }: { tone?: keyof typeof tones; children: ReactNode }) {
  return (
    <p
      role={tone === "error" ? "alert" : "status"}
      data-testid="notice"
      className={`rounded-control px-4 py-3 text-sm font-medium ${tones[tone]}`}
    >
      {children}
    </p>
  );
}

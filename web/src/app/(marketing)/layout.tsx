import "@/styles/fonts.css";
import "@/styles/landing.css";
import type { ReactNode } from "react";

/** The landing page keeps its own compiled stylesheet and light-only look from the supplied design. */
export default function MarketingLayout({ children }: { children: ReactNode }) {
  return children;
}

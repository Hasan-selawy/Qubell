import "@/styles/fonts.css";
import "@/styles/landing-fonts.css";
import "@/styles/tokens.css";
import "@/styles/landing.css";
import type { ReactNode } from "react";

/** The landing page owns its own world (landing.css). Session creation stays on /demo?start=1. */
export default function MarketingLayout({ children }: { children: ReactNode }) {
  return children;
}

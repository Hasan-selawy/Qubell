"use client";

import { useSyncExternalStore } from "react";

const subscribeActivity = (notify: () => void) => {
  document.addEventListener("visibilitychange", notify);
  window.addEventListener("blur", notify);
  window.addEventListener("focus", notify);
  return () => {
    document.removeEventListener("visibilitychange", notify);
    window.removeEventListener("blur", notify);
    window.removeEventListener("focus", notify);
  };
};

const subscribeMotion = (notify: () => void) => {
  const query = matchMedia("(prefers-reduced-motion: reduce)");
  query.addEventListener("change", notify);
  return () => query.removeEventListener("change", notify);
};

/** Games pause while the page is inactive so tracking and alerts keep priority. */
export const useGameActivity = () =>
  useSyncExternalStore(
    subscribeActivity,
    () => document.visibilityState !== "hidden" && document.hasFocus(),
    () => true,
  );

export const useReducedMotion = () =>
  useSyncExternalStore(
    subscribeMotion,
    () => matchMedia("(prefers-reduced-motion: reduce)").matches,
    () => false,
  );

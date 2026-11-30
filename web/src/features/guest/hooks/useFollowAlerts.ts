"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import type { GuestOrder } from "../api/guestApi";
import { closeOrderNotification, disablePush, enablePush, type PushState } from "../lib/push";
import { forgetOrderLink, readOrderLink } from "../lib/orderStore";
import { releaseSound, startSound, stopSound, unlockSound } from "../lib/readySound";

interface Options {
  demo?: boolean;
  token: string;
  order: GuestOrder | undefined;
  locale: string;
  vapidPublicKey: string;
}

const READY_VIBRATION = [250, 120, 250, 120, 400];

/** One Follow tap unlocks sound, asks for notifications and subscribes to push. Nothing runs on page load. */
export function useFollowAlerts({ token, order, locale, vapidPublicKey, demo = false }: Options) {
  const [armed, setArmed] = useState(false);
  const [push, setPush] = useState<PushState>("off");
  const previousStatus = useRef<string | undefined>(undefined);
  const orderId = order?.orderId;
  const status = order?.status;

  // A reload keeps the push subscription; sound needs a fresh tap.
  useEffect(() => {
    if (!orderId) return;
    let current = true;
    readOrderLink(orderId)
      .then((link) => {
        if (current && link?.subscriptionId) setPush("on");
      })
      .catch(() => undefined);
    return () => {
      current = false;
    };
  }, [orderId]);

  useEffect(() => {
    if (status === "READY" && armed) startSound();
    else if (status === "COLLECTED" || status === "CANCELLED") releaseSound();
    else stopSound();
    if (status === "READY" && previousStatus.current === "PREPARING") {
      navigator.vibrate?.(READY_VIBRATION);
    }
    if ((status === "COLLECTED" || status === "CANCELLED") && orderId) {
      void forgetOrderLink(orderId).catch(() => undefined);
    }
    previousStatus.current = status;
  }, [status, armed, orderId]);

  useEffect(() => releaseSound, []);

  const follow = useCallback(() => {
    if (!orderId) return;
    unlockSound();
    setArmed(true);
    if (demo) return;
    setPush("working");
    enablePush({ token, orderId, language: locale === "ar" ? "Ar" : "En", vapidPublicKey })
      .then(setPush)
      .catch(() => setPush("failed"));
  }, [token, orderId, locale, vapidPublicKey, demo]);

  const stop = useCallback(() => {
    if (!orderId) return;
    releaseSound();
    setArmed(false);
    setPush("off");
    navigator.vibrate?.(0);
    void closeOrderNotification(orderId).catch(() => undefined);
    if (!demo) void disablePush(token, orderId).catch(() => undefined);
  }, [token, orderId, demo]);

  return { armed, push, follow, stop };
}

"use client";

import { Pause, Play } from "lucide-react";
import { useEffect, useRef, useState, type ReactNode } from "react";

interface FootageProps {
  /** Path without extension: `${src}.webm` is the clip and `${src}.jpg` its poster. */
  src: string;
  label: string;
  pauseLabel: string;
  playLabel: string;
  /** "view" plays while on screen; a boolean plays while true. */
  playing: "view" | boolean;
  loop?: boolean;
  priority?: boolean;
  className?: string;
  /** Restart from the first frame every time playback is requested. */
  restart?: boolean;
  hidden?: boolean;
  /** Shown beside the play/pause control, under the frame. */
  caption?: ReactNode;
}

const reducedMotion = () =>
  typeof window !== "undefined" && window.matchMedia("(prefers-reduced-motion: reduce)").matches;

/** Real Qubell footage: muted, inline, never autoplays under reduced motion, and always pausable. */
export function Footage({
  src,
  label,
  pauseLabel,
  playLabel,
  playing,
  loop = true,
  priority = false,
  className,
  restart = false,
  hidden = false,
  caption,
}: FootageProps) {
  const frame = useRef<HTMLElement>(null);
  const video = useRef<HTMLVideoElement>(null);
  const [inView, setInView] = useState(false);
  // A visitor's own pause or play, remembered only while the clip is still asked for the same way.
  const [held, setHeld] = useState<{ wanted: boolean; run: boolean } | null>(null);
  const [running, setRunning] = useState(false);

  useEffect(() => {
    if (playing !== "view" || !frame.current) return;
    const observer = new IntersectionObserver(([entry]) => setInView(Boolean(entry?.isIntersecting)), {
      threshold: 0.35,
    });
    observer.observe(frame.current);
    return () => observer.disconnect();
  }, [playing]);

  const wanted = playing === "view" ? inView : playing;
  const shouldRun = held && held.wanted === wanted ? held.run : wanted && !reducedMotion();

  useEffect(() => {
    const element = video.current;
    if (!element) return;
    if (shouldRun) {
      if (restart) element.currentTime = 0;
      element.play().catch(() => setRunning(false));
    } else element.pause();
  }, [shouldRun, restart]);

  return (
    <figure ref={frame} className={className ? `call-footage ${className}` : "call-footage"} hidden={hidden}>
      <div className="call-footage-frame">
        <video
          ref={video}
          muted
          playsInline
          loop={loop}
          preload={priority ? "auto" : "none"}
          poster={`${src}.jpg`}
          aria-label={label}
          onPlay={() => setRunning(true)}
          onPause={() => setRunning(false)}
          onEnded={() => setRunning(false)}
        >
          <source src={`${src}.webm`} type="video/webm" />
        </video>
      </div>
      <div className="call-footage-bar">
        {caption ? <figcaption>{caption}</figcaption> : null}
        <button
          type="button"
          className="call-footage-toggle"
          aria-label={running ? pauseLabel : playLabel}
          onClick={() => {
            const element = video.current;
            if (!element) return;
            if (running) element.pause();
            else {
              if (element.ended) element.currentTime = 0;
              void element.play().catch(() => setRunning(false));
            }
            setHeld({ wanted, run: !running });
          }}
        >
          {running ? (
            <Pause aria-hidden size={18} strokeWidth={2.25} />
          ) : (
            <Play aria-hidden size={18} strokeWidth={2.25} />
          )}
        </button>
      </div>
    </figure>
  );
}

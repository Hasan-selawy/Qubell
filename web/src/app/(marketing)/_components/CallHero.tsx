"use client";

import { BellRing, RotateCcw } from "lucide-react";
import { useState, type ReactNode } from "react";
import { Footage } from "./Footage";

export interface CallHeroCopy {
  shouts: string[];
  title: string;
  body: string;
  tryNow: string;
  pressReady: string;
  quietLine: string;
  again: string;
  heroVideo: string;
  readyVideo: string;
  footageNote: string;
  pause: string;
  play: string;
}

/**
 * The rush: order numbers shouted across the counter. Tapping Ready drops every voice to a whisper at once
 * and the guest's phone shows the receipt's Ready for pickup stamp in the recorded footage.
 */
export function CallHero({ copy, media, nav }: { copy: CallHeroCopy; media: string; nav: ReactNode }) {
  const [quiet, setQuiet] = useState(false);

  return (
    <section className="call-hero" data-volume={quiet ? "quiet" : "loud"} id="top" aria-labelledby="hero-title">
      {nav}
      <div className="call-wrap call-stage">
        <div className="call-field" aria-hidden="true">
          {copy.shouts.map((shout, index) => (
            // Drawn from the attribute: pure decoration, kept out of the text and accessibility tree.
            <span className="call-shout" data-i={index} data-shout={shout} key={shout} />
          ))}
        </div>
        <div className="call-copy">
          <h1 className="call-h1" id="hero-title">
            {copy.title}
          </h1>
          <p className="call-lead">{copy.body}</p>
          <div className="call-actions">
            <a className="call-btn" data-v="ink" href="/demo?start=1">
              {copy.tryNow}
            </a>
            {quiet ? (
              <button type="button" className="call-btn" data-v="line" onClick={() => setQuiet(false)}>
                <RotateCcw aria-hidden size={20} strokeWidth={2.25} />
                {copy.again}
              </button>
            ) : (
              <button type="button" className="call-btn call-ready" data-v="bell" onClick={() => setQuiet(true)}>
                <BellRing aria-hidden size={22} strokeWidth={2.25} />
                {copy.pressReady}
              </button>
            )}
          </div>
          <p className="call-quiet" role="status">
            {quiet ? copy.quietLine : ""}
          </p>
        </div>
        <div className="call-phone">
          <Footage
            className="call-phone-clip"
            src={`${media}/rail`}
            label={copy.heroVideo}
            pauseLabel={copy.pause}
            playLabel={copy.play}
            playing={!quiet}
            priority
            hidden={quiet}
            caption={copy.footageNote}
          />
          <Footage
            className="call-phone-clip"
            src={`${media}/ready`}
            label={copy.readyVideo}
            pauseLabel={copy.pause}
            playLabel={copy.play}
            playing={quiet}
            loop={false}
            priority
            restart
            hidden={!quiet}
            caption={copy.footageNote}
          />
        </div>
      </div>
    </section>
  );
}

"use client";

import { useEffect, useRef, useState } from "react";

export interface QueueStep {
  token: string;
  status: string;
  detail: string;
  ahead: number;
  ready: boolean;
}

const TABS = 3;

/**
 * The queue told by scrolling: the guest phone stays pinned while each step passes the middle of the
 * screen. Steps change on discrete crossings (IntersectionObserver), never per scroll frame.
 */
export function QueueStory({
  title,
  lead,
  place,
  branch,
  initials,
  steps,
}: {
  title: string;
  lead: string;
  place: string;
  branch: string;
  initials: string;
  steps: QueueStep[];
}) {
  const [active, setActive] = useState(0);
  const list = useRef<HTMLOListElement>(null);
  const step = steps[active]!;

  useEffect(() => {
    const items = Array.from(list.current?.children ?? []);
    const observer = new IntersectionObserver(
      (entries) => {
        for (const entry of entries) {
          if (entry.isIntersecting) setActive(Number((entry.target as HTMLElement).dataset.step));
        }
      },
      { rootMargin: "-48% 0px -48% 0px" },
    );
    items.forEach((item) => observer.observe(item));
    return () => observer.disconnect();
  }, []);

  return (
    <section className="lp-sec lp-q" data-k="ink" id="queue">
      <div className="lp-wrap">
        <div className="lp-head">
          <h2 className="lp-h2">{title}</h2>
          <p className="lp-lead">{lead}</p>
        </div>
        <div className="lp-qgrid">
          <div className="lp-qstick">
            <div className="lp-qphone" data-ready={step.ready ? "1" : "0"} aria-hidden="true">
              <div className="lp-band">
                <span className="lp-logo">{initials}</span>
                <span>
                  <b>{place}</b>
                  <span className="lp-qbranch">{branch}</span>
                </span>
              </div>
              <div className="lp-qbody">
                <span className="qb-n lp-qnum">144</span>
                <div className="lp-qstate" key={active}>
                  <b className="lp-word">{step.status}</b>
                  <span className="lp-detail">{step.detail}</span>
                </div>
                <div className="qb-rail lp-qrail" data-ahead={step.ahead}>
                  <span className="qb-tab" data-me="1">
                    144
                  </span>
                  {Array.from({ length: TABS }, (_, index) => (
                    <span className="qb-tab" key={index} data-gone={index >= step.ahead ? "1" : "0"} />
                  ))}
                  <span className="qb-belldot" data-ring={step.ready ? "1" : "0"} />
                </div>
              </div>
            </div>
          </div>
          <ol className="lp-qsteps" ref={list}>
            {steps.map((item, index) => (
              <li key={item.token} data-step={index} data-on={index === active ? "1" : "0"}>
                <span data-ready={item.ready ? "1" : "0"}>{item.token}</span>
              </li>
            ))}
          </ol>
        </div>
      </div>
    </section>
  );
}

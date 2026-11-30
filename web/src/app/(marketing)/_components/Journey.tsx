"use client";

import { useEffect, useRef, useState } from "react";
import { Footage } from "./Footage";

export interface Station {
  clip: string;
  title: string;
  body: string;
  video: string;
}

/** One order down one axis: each station the reader reaches swaps the stage to its real clip, instantly. */
export function Journey({
  stations,
  media,
  pause,
  play,
}: {
  stations: Station[];
  media: string;
  pause: string;
  play: string;
}) {
  const [active, setActive] = useState(0);
  const list = useRef<HTMLOListElement>(null);

  useEffect(() => {
    const items = Array.from(list.current?.querySelectorAll<HTMLElement>("[data-station]") ?? []);
    const observer = new IntersectionObserver(
      (entries) => {
        for (const entry of entries)
          if (entry.isIntersecting) setActive(Number(entry.target.getAttribute("data-station")));
      },
      { rootMargin: "-62% 0px -30% 0px" },
    );
    for (const item of items) observer.observe(item);
    return () => observer.disconnect();
  }, []);

  return (
    <div className="call-journey">
      <div className="call-journey-stage" data-clip={stations[active]?.clip}>
        {stations.map((station, index) => (
          <Footage
            key={station.clip}
            className="call-stage-clip"
            src={`${media}/${station.clip}`}
            label={station.video}
            pauseLabel={pause}
            playLabel={play}
            playing={index === active}
            restart
            hidden={index !== active}
          />
        ))}
      </div>
      <ol className="call-stations" ref={list}>
        {stations.map((station, index) => (
          <li
            className="call-station"
            key={station.clip}
            data-station={index}
            data-active={index === active || undefined}
          >
            <h3 className="call-station-title">{station.title}</h3>
            <p>{station.body}</p>
          </li>
        ))}
      </ol>
    </div>
  );
}

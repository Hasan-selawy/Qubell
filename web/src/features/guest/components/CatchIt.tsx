"use client";

import { useTranslations } from "next-intl";
import { useEffect, useRef, useState } from "react";
import { useGameActivity, useReducedMotion } from "../hooks/useGameActivity";
import { gameSymbols, symbolKeys } from "./gameSymbols";

const ROUND_MS = 30000;
const LIFE_MS = 2800;
const SPAWN_MS = 700;

interface Treat {
  id: number;
  symbol: number;
  x: number;
  y: number;
  born: number;
}

/** A 30-second reflex round. Positions are written directly to the DOM; React only tracks which treats exist. */
export default function CatchIt() {
  const t = useTranslations("games");
  const active = useGameActivity();
  const reduced = useReducedMotion();
  const [treats, setTreats] = useState<Treat[]>([]);
  const [score, setScore] = useState(0);
  const [remaining, setRemaining] = useState(30);
  const [finished, setFinished] = useState(false);
  const [round, setRound] = useState(0);
  const area = useRef<HTMLDivElement>(null);
  const nodes = useRef(new Map<number, HTMLButtonElement>());

  useEffect(() => {
    if (!active || finished) return;
    let elapsed = ROUND_MS - remaining * 1000;
    let nextSpawn = elapsed;
    let nextId = Date.now();
    let previous: number | undefined;
    let frame: number | undefined;
    let timer: ReturnType<typeof setTimeout> | undefined;

    const schedule = () => {
      if (reduced) timer = setTimeout(() => tick(performance.now()), 100);
      else frame = requestAnimationFrame(tick);
    };

    function tick(now: number) {
      elapsed = Math.min(ROUND_MS, elapsed + (previous === undefined ? 0 : now - previous));
      previous = now;
      setRemaining(Math.ceil((ROUND_MS - elapsed) / 1000));
      if (elapsed >= ROUND_MS) {
        setTreats([]);
        setFinished(true);
        return;
      }
      const spawn = elapsed >= nextSpawn;
      const born = elapsed;
      if (spawn) nextSpawn = elapsed + SPAWN_MS;
      setTreats((current) => {
        const alive = current.filter((treat) => born - treat.born < LIFE_MS);
        if (!spawn) return alive.length === current.length ? current : alive;
        const treat = {
          id: nextId++,
          symbol: Math.floor(Math.random() * gameSymbols.length),
          x: 4 + Math.random() * 76,
          y: 0.12 + Math.random() * 0.65,
          born,
        };
        return [...alive, treat];
      });
      const height = area.current?.clientHeight ?? 280;
      for (const node of nodes.current.values()) {
        const birth = Number(node.dataset.born);
        const travel = Math.round(((elapsed - birth) / LIFE_MS) * Math.max(0, height - 60));
        node.style.transform = reduced ? "none" : `translate3d(0, ${travel}px, 0)`;
      }
      schedule();
    }

    schedule();
    return () => {
      if (frame !== undefined) cancelAnimationFrame(frame);
      clearTimeout(timer);
    };
    // The loop restarts from `remaining` only when pausing, resuming or replaying.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [active, finished, reduced, round]);

  function replay() {
    setTreats([]);
    setScore(0);
    setRemaining(30);
    setFinished(false);
    setRound((value) => value + 1);
  }

  function catchTreat(id: number) {
    if (!active || finished) return;
    setTreats((current) => current.filter((treat) => treat.id !== id));
    setScore((value) => value + 1);
  }

  return (
    <div role="group" className="mini-game catch-game" aria-label={t("catch")}>
      <div className="game-heading">
        <h3>{t("catch")}</h3>
        <p>{t("catchInstructions")}</p>
      </div>
      <div className="game-metrics">
        <p>
          {t("score")}{" "}
          <strong data-testid="catch-score" dir="ltr">
            {score}
          </strong>
        </p>
        <p>
          {t("time")}{" "}
          <span>
            <strong data-testid="catch-time" dir="ltr">
              {remaining}
            </strong>{" "}
            {t("seconds")}
          </span>
        </p>
      </div>
      <div ref={area} className="catch-area" role="group" aria-label={t("catchInstructions")}>
        {!active && !finished ? (
          <p role="status" className="catch-overlay">
            {t("paused")}
          </p>
        ) : null}
        {finished ? (
          <div role="status" className="catch-overlay game-finish">
            <h3>{t("catchWin")}</h3>
            <p>
              {t("finalScore")}: <bdi>{score}</bdi>
            </p>
          </div>
        ) : null}
        {treats.map((treat) => (
          <button
            key={treat.id}
            ref={(node) => {
              if (node) nodes.current.set(treat.id, node);
              else nodes.current.delete(treat.id);
            }}
            type="button"
            data-testid="catch-target"
            data-born={treat.born}
            className="catch-treat"
            disabled={!active}
            aria-label={`${t("catchTarget")} ${t(`symbols.${symbolKeys[treat.symbol]!}`)}`}
            style={{ insetInlineStart: `${treat.x}%`, top: reduced ? `${treat.y * 100}%` : 0 }}
            onClick={() => catchTreat(treat.id)}
          >
            <span aria-hidden="true">{gameSymbols[treat.symbol]}</span>
          </button>
        ))}
      </div>
      {reduced ? <p className="game-notice">{t("motionNote")}</p> : null}
      <button type="button" className="guest-button game-replay" onClick={replay}>
        {t("playAgain")}
      </button>
    </div>
  );
}

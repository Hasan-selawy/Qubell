"use client";

import { useTranslations } from "next-intl";
import { useEffect, useRef, useState } from "react";
import { useGameActivity } from "../hooks/useGameActivity";
import { gameSymbols, symbolKeys } from "./gameSymbols";

const MISMATCH_MS = 750;

function shuffledDeck(): number[] {
  const deck = gameSymbols.flatMap((_, symbol) => [symbol, symbol]);
  for (let i = deck.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1));
    [deck[i], deck[j]] = [deck[j]!, deck[i]!];
  }
  return deck;
}

/** 12 cards, 6 pairs. Fully keyboard and touch accessible. */
export default function MemoryMatch() {
  const t = useTranslations("games");
  const active = useGameActivity();
  const [deck, setDeck] = useState<number[]>(shuffledDeck);
  const [selected, setSelected] = useState<number[]>([]);
  const [matched, setMatched] = useState<number[]>([]);
  const [moves, setMoves] = useState(0);
  const mismatch = useRef<ReturnType<typeof setTimeout> | undefined>(undefined);

  const pendingMismatch = selected.length === 2;
  useEffect(() => {
    if (!pendingMismatch || !active) return;
    mismatch.current = setTimeout(() => setSelected([]), MISMATCH_MS);
    return () => clearTimeout(mismatch.current);
  }, [pendingMismatch, active]);

  function reveal(index: number) {
    if (!active || pendingMismatch || selected.includes(index) || matched.includes(deck[index]!)) return;
    const first = selected[0];
    if (first === undefined) {
      setSelected([index]);
      return;
    }
    setMoves((value) => value + 1);
    if (deck[first] === deck[index]) {
      setMatched((value) => [...value, deck[index]!]);
      setSelected([]);
    } else {
      setSelected([first, index]);
    }
  }

  function replay() {
    clearTimeout(mismatch.current);
    setDeck(shuffledDeck());
    setSelected([]);
    setMatched([]);
    setMoves(0);
  }

  return (
    <div role="group" className="mini-game memory-game" aria-label={t("memory")}>
      <div className="game-heading">
        <h3>{t("memory")}</h3>
        <p>{t("memoryInstructions")}</p>
      </div>
      <div className="game-metrics">
        <p>
          {t("moves")}{" "}
          <strong data-testid="memory-moves" dir="ltr">
            {moves}
          </strong>
        </p>
        <p>
          {t("pairs")}{" "}
          <strong dir="ltr">
            {matched.length} / {gameSymbols.length}
          </strong>
        </p>
      </div>
      {active ? null : (
        <p role="status" className="game-notice">
          {t("paused")}
        </p>
      )}
      <div className="memory-grid">
        {deck.map((symbol, index) => {
          const isMatched = matched.includes(symbol);
          const shown = isMatched || selected.includes(index);
          const name = shown ? t(`symbols.${symbolKeys[symbol]!}`) : t("faceDown");
          return (
            <button
              key={index}
              type="button"
              data-testid="memory-card"
              data-state={isMatched ? "matched" : shown ? "revealed" : "hidden"}
              className="memory-card"
              disabled={isMatched || !active}
              aria-pressed={shown}
              aria-label={`${t("card")} ${index + 1}, ${name}${isMatched ? `, ${t("matched")}` : ""}`}
              onClick={() => reveal(index)}
            >
              <span aria-hidden="true">{shown ? gameSymbols[symbol] : "✦"}</span>
            </button>
          );
        })}
      </div>
      {matched.length === gameSymbols.length ? (
        <div role="status" className="game-finish">
          <h4>{t("matchedAll")}</h4>
          <p>{t("memoryWin")}</p>
        </div>
      ) : null}
      <button type="button" className="guest-button game-replay" onClick={replay}>
        {t("playAgain")}
      </button>
    </div>
  );
}

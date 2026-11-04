"use client";

import { useTranslations } from "next-intl";
import dynamic from "next/dynamic";
import { useState } from "react";
import { gameSymbols } from "./gameSymbols";

const MemoryMatch = dynamic(() => import("./MemoryMatch"), { ssr: false });
const CatchIt = dynamic(() => import("./CatchIt"), { ssr: false });

/** Optional and client-only: games load on demand and never interrupt tracking or alerts. */
export default function WaitingGames() {
  const t = useTranslations("games");
  const [game, setGame] = useState<"memory" | "catch" | null>(null);
  return (
    <section className="customer-games-menu" aria-labelledby="games-heading">
      <div className="games-intro">
        <h2 id="games-heading">{t("waiting")}</h2>
        <p>{t("hint")}</p>
      </div>
      <div className="game-choices" role="group" aria-labelledby="games-heading">
        <button type="button" aria-pressed={game === "memory"} onClick={() => setGame("memory")}>
          <span className="game-choice-art memory-choice-art" aria-hidden="true">
            <span>✦</span>
            <span>✦</span>
          </span>
          <span className="game-choice-name">{t("memory")}</span>
          <span className="game-choice-note" aria-hidden="true">
            {t("memoryPreview")}
          </span>
        </button>
        <button type="button" aria-pressed={game === "catch"} onClick={() => setGame("catch")}>
          <span className="game-choice-art catch-choice-art" aria-hidden="true">
            {gameSymbols[1]}
            <span>✦</span>
          </span>
          <span className="game-choice-name">{t("catch")}</span>
          <span className="game-choice-note" aria-hidden="true">
            {t("catchPreview")}
          </span>
        </button>
      </div>
      <div className="game-outlet">
        {game === "memory" ? <MemoryMatch /> : null}
        {game === "catch" ? <CatchIt /> : null}
      </div>
    </section>
  );
}

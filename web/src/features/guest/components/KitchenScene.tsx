import type { KitchenSceneName } from "@/shared/lib/kitchen";

/**
 * 0 idle (collected or cancelled), 1 three or more orders ahead, 2 two ahead, 3 one ahead,
 * 4 next, 5 ready. Driven only by the real queue and status, never by a timer.
 */
export type KitchenHeat = 0 | 1 | 2 | 3 | 4 | 5;

export function kitchenHeat(status: string | undefined, ordersAhead: number | null | undefined): KitchenHeat {
  if (status === "READY") return 5;
  if (status !== "PREPARING") return 0;
  if (ordersAhead == null || ordersAhead >= 3) return 1;
  return ordersAhead === 2 ? 2 : ordersAhead === 1 ? 3 : 4;
}

const many = (count: number, className: string) =>
  Array.from({ length: count }, (_, index) => <span key={index} className={className} data-i={index} />);

/** Line-drawn kitchen objects in the restaurant's colour, behind the pass window. Decorative only. */
export function KitchenScene({ scene, heat }: { scene: KitchenSceneName; heat: KitchenHeat }) {
  return (
    <div className="ks" data-scene={scene} data-heat={heat} data-testid="kitchen-scene" aria-hidden="true">
      <div className="ks-stage">
        {scene === "GRILL" ? (
          <>
            {many(3, "ks-smoke")}
            <span className="ks-grate">{many(3, "ks-patty")}</span>
            <span className="ks-flames">{many(5, "ks-flame")}</span>
          </>
        ) : scene === "COFFEE" ? (
          <>
            <span className="ks-machine">
              <span className="ks-gauge" />
              <span className="ks-group" />
            </span>
            <span className="ks-stream" />
            {many(3, "ks-steam")}
            <span className="ks-cup">
              <span className="ks-fill" />
            </span>
          </>
        ) : scene === "BAKERY" ? (
          <span className="ks-oven">
            {many(3, "ks-wave")}
            <span className="ks-door">
              <span className="ks-loaf" />
            </span>
            {many(2, "ks-dial")}
          </span>
        ) : (
          <>
            {many(3, "ks-fruit")}
            <span className="ks-jar">
              <span className="ks-juice" />
              <span className="ks-blade" />
            </span>
            <span className="ks-base" />
          </>
        )}
      </div>
    </div>
  );
}

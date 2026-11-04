const SIZE = 21;

/** The decorative 21x21 example QR from the original design, built from the same seed. It scans to nothing. */
function buildCells(): [number, number][] {
  let seed = 142;
  const next = () => (seed = (seed * 9301 + 49297) % 233280) / 233280;
  const finders = [
    [0, 0],
    [SIZE - 7, 0],
    [0, SIZE - 7],
  ] as const;
  const cells: [number, number][] = [];
  for (let y = 0; y < SIZE; y++) {
    for (let x = 0; x < SIZE; x++) {
      if (finders.some(([fx, fy]) => x >= fx && x < fx + 7 && y >= fy && y < fy + 7)) {
        const [fx, fy] = x < 7 && y < 7 ? [0, 0] : x >= SIZE - 7 ? [SIZE - 7, 0] : [0, SIZE - 7];
        const dx = x - fx!;
        const dy = y - fy!;
        const ring = dx === 0 || dy === 0 || dx === 6 || dy === 6;
        const core = dx >= 2 && dx <= 4 && dy >= 2 && dy <= 4;
        if (ring || core) cells.push([x, y]);
      } else if (next() > 0.52) {
        cells.push([x, y]);
      }
    }
  }
  return cells;
}

const cells = buildCells();

export function SlipQr({ className, size }: { className?: string; size?: number }) {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 21 21"
      width={size}
      height={size}
      className={className}
      shapeRendering="crispEdges"
    >
      {cells.map(([x, y]) => (
        <rect key={`${x}-${y}`} x={x} y={y} width="1" height="1" />
      ))}
    </svg>
  );
}

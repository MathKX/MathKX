// specs/095: subtracting two-digit numbers. Jumps back on a number line without a scale: the tens first, then the ones, by way of
// whole tens when there are too few of them. Each jump is also written as a calculation. The service supplies every number to land
// on; this only draws them. The figure is described in words.
import { translate, type Lang } from "../../i18n";

export interface TwoDigitDifferenceState {
  /** Where the jump over the tens lands, and then the whole tens on the way. */
  low?: number;
  ten?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const WIDTH = 300;
const LINE = 62;
const START = 270;
/** Where the jumps land, from the right: the first is the longest, and the figure is not to scale. */
const LANDINGS = [150, 90, 30] as const;

/** One step of the working; before the first step, the number to start at. */
export function TwoDigitDifferenceStep({ a, state, lang }: { a: number; b: number; state: TwoDigitDifferenceState | undefined; lang: Lang }) {
  const { low, ten, x } = state ?? {};
  const jumps = [low, ten, x]
    .filter((to) => to !== undefined)
    .map((to, i, all) => {
      const [from, left, right] = [i === 0 ? a : (all[i - 1] ?? a), LANDINGS[i] ?? 0, i === 0 ? START : (LANDINGS[i - 1] ?? START)];
      return { from, to, by: from - to, left, right };
    });
  const label = [translate(lang, "a11y.jumpsFrom", { a }), ...jumps.map(({ by, to }) => translate(lang, "a11y.jumpBack", { n: by, m: to }))].join(" ");
  return (
    <div className="mkx-distance-step" data-testid="two-digit-difference-step">
      <svg className="mkx-shape mkx-jumps" viewBox={`0 0 ${WIDTH} 90`} role="img" aria-label={label} data-testid="two-digit-difference-figure">
        <line className="mkx-jumps__line" x1={4} y1={LINE} x2={WIDTH - 4} y2={LINE} />
        {[{ at: START, n: a }, ...jumps.map(({ left, to }) => ({ at: left, n: to }))].map(({ at, n }) => (
          <g key={at}>
            <line className="mkx-jumps__line" x1={at} y1={LINE - 5} x2={at} y2={LINE + 5} />
            <text className="mkx-distance__km" x={at} y={LINE + 22} textAnchor="middle" data-testid="jump-number">
              {n}
            </text>
          </g>
        ))}
        {jumps.map(({ left, right, by }) => (
          <g key={left}>
            <path className="mkx-jumps__jump" d={`M ${right} ${LINE - 4} Q ${(left + right) / 2} ${LINE - 56} ${left} ${LINE - 4}`} />
            <path className="mkx-jumps__jump" d={`M ${left - 1} ${LINE - 13} L ${left} ${LINE - 4} L ${left + 8} ${LINE - 9}`} />
            <text className="mkx-distance__km" x={(left + right) / 2} y={LINE - 38} textAnchor="middle" data-testid="jump-by">
              {`−${by}`}
            </text>
          </g>
        ))}
      </svg>
      {jumps.length === 0 ? null : (
        <ul className="mkx-cuboid__lines">
          {jumps.map(({ from, by, to }) => (
            <li key={to} className={`mkx-cuboid__working${to === x ? " mkx-cuboid__total" : ""}`}>
              {`${from} − ${by} = ${to}`}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

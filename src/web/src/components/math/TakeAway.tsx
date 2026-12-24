// specs/093: subtraction within 20. Counters in one or two ten-frames, as many as the number to subtract from, and those taken away
// crossed out, the last ones first. On the last step the calculation stands under them. The service supplies every number; this only
// draws them. The figure is described in words.
import { translate, type Lang } from "../../i18n";

export interface TakeAwayState {
  all?: number;
  /** How many counters are crossed out. */
  gone?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const CELL = 26;
const ROW = 5;
const FRAME = 10;
const GAP = 12;
const WIDTH = 2 * ROW * CELL + GAP + 4;

/** One step of the working; before the first step, every counter. */
export function TakeAwayStep({ a, b, state, lang }: { a: number; b: number; state: TakeAwayState | undefined; lang: Lang }) {
  const { all = a, gone = 0, x } = state ?? {};
  const cells = Array.from({ length: all > FRAME ? 2 * FRAME : FRAME }, (_, i) => ({
    i,
    left: 2 + (i % ROW) * CELL + (i < FRAME ? 0 : ROW * CELL + GAP),
    top: 2 + Math.floor((i % FRAME) / ROW) * CELL,
  }));
  const label = `${translate(lang, "a11y.counters", { n: all })} ${translate(lang, gone > 0 ? "a11y.countersGone" : "a11y.countersNoneGone", { n: gone })}`;
  return (
    <div className="mkx-distance-step" data-testid="take-away-step">
      <svg className="mkx-shape mkx-counters-crossed" viewBox={`0 0 ${WIDTH} ${2 * CELL + 4}`} role="img" aria-label={label} data-testid="take-away-figure">
        {cells.map(({ i, left, top }) => (
          <g key={i}>
            <rect className="mkx-counters-crossed__cell" x={left} y={top} width={CELL} height={CELL} />
            {i < all ? (
              <circle className={`mkx-counters-crossed__counter${i >= all - gone ? " mkx-counters-crossed__counter--gone" : ""}`} cx={left + CELL / 2} cy={top + CELL / 2} r={9} data-testid={i >= all - gone ? "counter-gone" : "counter-left"} />
            ) : null}
            {i < all && i >= all - gone ? <line className="mkx-power-rule__crossed" x1={left + 4} y1={top + CELL - 4} x2={left + CELL - 4} y2={top + 4} /> : null}
          </g>
        ))}
      </svg>
      {x === undefined ? null : (
        <ul className="mkx-cuboid__lines">
          <li className="mkx-cuboid__working mkx-cuboid__total" data-testid="take-away-solved">
            {`${a} − ${b} = ${x}`}
          </li>
        </ul>
      )}
    </div>
  );
}

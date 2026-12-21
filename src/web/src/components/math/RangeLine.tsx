// specs/054: the range of four numbers. A number line with the four numbers marked and named; the help then marks the
// smallest, `low`, and the largest, `high`, and on its last step draws the distance between them, the range `x`, with
// the working under the line. The service supplies every number; this only draws them. The line is described in words,
// so its drawing never carries the meaning alone. The ticks have no numbers but 0, which is never a range, so no number
// on the line names the range before the last step.
import { formatNumber, translate, type Lang } from "../../i18n";

export interface DataRangeState {
  a?: number;
  b?: number;
  c?: number;
  d?: number;
  /** The smallest of the four, from the step that marks it. */
  low?: number;
  /** The largest of the four, from the step that marks it. */
  high?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const LEFT = 24;
const LENGTH = 300;
const RIGHT = 24;
const WIDTH = LEFT + LENGTH + RIGHT;
/** The lowest row of names stands this far above the line, and each row above it this much higher. */
const NAME = 16;
const ROW = 42;
/** The line lies this far below the top of the lowest row's names. */
const TOP = 46;
/** How far apart two names in one row must stand, the widest name, "−20" or "100", and some room. */
const APART = 46;

/** The stretch of the line, in whole ticks: from 0, or the smallest number when it is below 0, to the largest, or 0 when every number is below it, so 0 always lies on the line (Codex review). */
function span(numbers: number[]) {
  const [low, high] = [Math.min(0, ...numbers), Math.max(0, ...numbers)];
  const tick = high - low > 20 ? 5 : 1;
  const from = Math.floor(low / tick) * tick;
  const to = Math.max(Math.ceil(high / tick) * tick, from + tick);
  return { from, to, tick };
}

/** The number line; with `label` an image with that description, without it hidden. */
export function DataRangeFigure({
  numbers,
  low,
  high,
  x,
  label,
}: {
  numbers: number[];
  low?: number | undefined;
  high?: number | undefined;
  x?: number | undefined;
  label?: string | undefined;
}) {
  const role = label === undefined ? { "aria-hidden": true as const } : { role: "img", "aria-label": label };
  const { from, to, tick } = span(numbers);
  const X = (n: number) => LEFT + ((n - from) / (to - from)) * LENGTH;
  const ticks = Array.from({ length: (to - from) / tick + 1 }, (_, i) => from + i * tick);
  const ends = low !== undefined && high !== undefined;
  // From the smallest up, each name goes in the lowest row where it keeps apart from the last name there, in as many
  // rows as that takes, so crowded numbers such as 97, 98, 99, and 100 keep apart too (Codex review).
  const row = new Map<number, number>();
  const lasts: number[] = [];
  for (const n of [...numbers].sort((p, q) => p - q)) {
    const free = lasts.findIndex((last) => X(n) - last >= APART);
    const r = free === -1 ? lasts.length : free;
    lasts[r] = X(n);
    row.set(n, r);
  }
  const LINE = TOP + ROW * (lasts.length - 1);
  /** The distance between the ends, below the line and the name of 0. */
  const BRACKET = LINE + 40;
  const HEIGHT = BRACKET + 40;
  return (
    <svg
      className="mkx-shape mkx-range"
      viewBox={`0 0 ${WIDTH} ${HEIGHT}`}
      {...role}
      data-testid="range-line"
      data-values={numbers.join(" ")}
    >
      <line className="mkx-range__axis" x1={LEFT - 12} y1={LINE} x2={LEFT + LENGTH + 12} y2={LINE} />
      {ticks.map((t) => (
        <line key={`tick-${t}`} className="mkx-range__tick" x1={X(t)} y1={LINE - 5} x2={X(t)} y2={LINE + 5} />
      ))}
      <text className="mkx-range__zero" x={X(0)} y={LINE + 24} textAnchor="middle" data-testid="range-zero">
        {"0"}
      </text>
      {ends ? (
        <>
          <line className="mkx-range__drop" x1={X(low)} y1={LINE} x2={X(low)} y2={BRACKET} />
          <line className="mkx-range__drop" x1={X(high)} y1={LINE} x2={X(high)} y2={BRACKET} />
        </>
      ) : null}
      {ends && x !== undefined ? (
        <>
          <path
            className="mkx-range__bracket"
            d={`M ${X(low)} ${BRACKET} H ${X(high)} M ${X(low) + 6} ${BRACKET - 4} L ${X(low)} ${BRACKET} L ${X(low) + 6} ${BRACKET + 4} M ${X(high) - 6} ${BRACKET - 4} L ${X(high)} ${BRACKET} L ${X(high) - 6} ${BRACKET + 4}`}
            data-testid="range-bracket"
          />
          <text className="mkx-range__span" x={(X(low) + X(high)) / 2} y={BRACKET + 28} textAnchor="middle" data-testid="range-span">
            {formatNumber(x)}
          </text>
        </>
      ) : null}
      {numbers.map((n, i) => {
        const end = ends && (n === low || n === high);
        return (
          <g key={`number-${i}`}>
            <circle
              className={end ? "mkx-range__point mkx-range__point--end" : "mkx-range__point"}
              cx={X(n)}
              cy={LINE}
              r={end ? 7 : 5}
              data-testid={end ? "range-end" : "range-point"}
            />
            <text className="mkx-range__value" x={X(n)} y={LINE - NAME - ROW * (row.get(n) ?? 0)} textAnchor="middle" data-testid="range-value">
              {formatNumber(n)}
            </text>
          </g>
        );
      })}
    </svg>
  );
}

export function describeDataRange(lang: Lang, numbers: number[], low: number | undefined, high: number | undefined, x: number | undefined) {
  const [a, b, c, d] = numbers.map(formatNumber);
  return [
    translate(lang, "a11y.rangeLine", { a: a ?? "", b: b ?? "", c: c ?? "", d: d ?? "" }),
    ...(low === undefined || high === undefined ? [] : [translate(lang, "a11y.rangeEnds", { low, high })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.rangeSolved", { x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function DataRangeStep({
  a,
  b,
  c,
  d,
  state,
  lang,
}: {
  a: number;
  b: number;
  c: number;
  d: number;
  state: DataRangeState;
  lang: Lang;
}) {
  const numbers = [state.a ?? a, state.b ?? b, state.c ?? c, state.d ?? d];
  const { low, high, x } = state;
  return (
    <div className="mkx-range-step" data-testid="range-step">
      <DataRangeFigure numbers={numbers} low={low} high={high} x={x} label={describeDataRange(lang, numbers, low, high, x)} />
      {x !== undefined && low !== undefined && high !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="range-working">
          <li className="mkx-cuboid__working">
            {`${formatNumber(high)} − ${low < 0 ? `(${formatNumber(low)})` : formatNumber(low)}`}{" "}
            <span className="mkx-cuboid__total">{`= ${formatNumber(x)}`}</span>
          </li>
        </ul>
      ) : null}
    </div>
  );
}

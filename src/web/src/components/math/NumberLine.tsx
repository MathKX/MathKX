// A number line from −10 to 10 (specs/015 FR-002): where the calculation starts, one hop per step, and, when the service
// says so, the number the steps land on. The service supplies every stop; this only draws them. The start is a filled
// dot and the landing place a ring under an arrow, so neither shape nor direction depends on colour.
import { formatNumber, translate, type Lang } from "../../i18n";
import { spokenNumber } from "./MathExpr";

const MIN = -10;
const MAX = 10;
const STEP = 20;
const EDGE = 24;
const AXIS = 46;
const NUMBERS = Array.from({ length: MAX - MIN + 1 }, (_, i) => MIN + i);

const at = (n: number) => EDGE + (n - MIN) * STEP;

export interface NumberLineProps {
  /** The start, then every place a step reaches. */
  stops: readonly number[];
  /** The number the steps land on, only once it may be named. */
  landing?: number | undefined;
  label: string;
}

export function NumberLine({ stops, landing, label }: NumberLineProps) {
  const start = stops[0] ?? 0;
  const end = stops.at(-1) ?? start;
  const moved = stops.length > 1;
  // The start has a label of its own. So has the place the steps reach once it may be named; until then its number is
  // left out of the line too, so a −5 or 0 under the ring does not give the answer away.
  // One step apart, the two labels would touch: each leans away from the other.
  const beside = moved && stops.length === 2;
  const lean = (left: boolean) => (beside ? { textAnchor: left ? ("end" as const) : ("start" as const), dx: left ? 7 : -7 } : { textAnchor: "middle" as const });
  return (
    <svg className="mkx-line" viewBox={`0 0 ${at(MAX) + EDGE} 112`} role="img" aria-label={label} data-testid="number-line" data-start={start} data-steps={stops.length - 1}>
      <line className="mkx-line__axis" x1={at(MIN) - 14} x2={at(MAX) + 14} y1={AXIS} y2={AXIS} />
      {NUMBERS.map((n) => (
        <line key={n} className="mkx-line__tick" x1={at(n)} x2={at(n)} y1={AXIS - (n % 5 === 0 ? 8 : 5)} y2={AXIS + (n % 5 === 0 ? 8 : 5)} />
      ))}
      {NUMBERS.filter((n) => n % 5 === 0 && n !== start && n !== end).map((n) => (
        <text key={n} className="mkx-line__number" x={at(n)} y={AXIS + 28} textAnchor="middle">
          {formatNumber(n)}
        </text>
      ))}
      {stops.slice(1).map((to, i) => {
        const from = stops[i] ?? to;
        return <path key={to} className="mkx-line__hop" d={`M ${at(from)} ${AXIS - 8} Q ${(at(from) + at(to)) / 2} ${AXIS - 42} ${at(to)} ${AXIS - 8}`} data-testid="number-line-hop" />;
      })}
      <line className="mkx-line__leader" x1={at(start)} x2={at(start)} y1={AXIS} y2={AXIS + 38} />
      <circle className="mkx-line__start" cx={at(start)} cy={AXIS} r={6} />
      <text className="mkx-line__mark" x={at(start)} y={AXIS + 58} {...lean(start < end)}>
        {formatNumber(start)}
      </text>
      {moved ? (
        <>
          <path className="mkx-line__arrow" d={`M ${at(end) - 6} ${AXIS - 17} h 12 l -6 10 z`} />
          <circle className="mkx-line__end" cx={at(end)} cy={AXIS} r={6} />
        </>
      ) : null}
      {landing !== undefined && moved ? (
        <>
          <line className="mkx-line__leader" x1={at(landing)} x2={at(landing)} y1={AXIS + 7} y2={AXIS + 38} />
          <text className="mkx-line__mark mkx-line__mark--end" x={at(landing)} y={AXIS + 58} data-testid="number-line-landing" {...lean(end < start)}>
            {formatNumber(landing)}
          </text>
        </>
      ) : null}
    </svg>
  );
}

/** A help, explanation, or lesson step on the number line, as the service delivers it. */
export interface NumberLineState {
  stops?: number[];
  direction?: "left" | "right";
  /** Only on the step that names the answer. */
  x?: number;
}

/**
 * The description names the start, the direction, and the number of steps, and the landing place only when `x` is given.
 * It is only heard, so negative numbers are in words.
 */
export function describeLine(start: number, state: NumberLineState, lang: Lang): string {
  const steps = (state.stops?.length ?? 1) - 1;
  const parts = [translate(lang, "a11y.line", { start: spokenNumber(lang, start) })];
  if (steps > 0) parts.push(translate(lang, state.direction === "left" ? "a11y.lineLeft" : "a11y.lineRight", { n: steps }));
  if (state.x !== undefined) parts.push(translate(lang, "a11y.lineLanded", { x: spokenNumber(lang, state.x) }));
  return parts.join(" ");
}

export function NumberLineStep({ a, state, lang }: { a: number; state: NumberLineState; lang: Lang }) {
  return (
    <div className="mkx-line-step" data-testid="number-line-step">
      <NumberLine stops={state.stops ?? [a]} landing={state.x} label={describeLine(a, state, lang)} />
    </div>
  );
}

// specs/026: rounding. The working is a number line from the multiple of the place below a to the one above, `lower` and
// `upper`, with a on it; then the number halfway between them, `half`; then, on the last step only, the nearer of the two,
// the answer `x`, with an arrow from a to it. The service gives every number; the app only draws them. a is a filled dot
// and the answer a ring under the arrow, so neither depends on colour.
import { translate, type Lang } from "../../i18n";

export interface RoundingLineState {
  lower?: number;
  upper?: number;
  half?: number;
  x?: number;
}

const EDGE = 26;
const STEP = 22;
const AXIS = 58;
const at = (k: number) => EDGE + k * STEP;

/** The question in words, as My work and the self-check write it: "Rund av 347 til nærmeste tier". */
export const roundText = (lang: Lang, a: number, b: number) => translate(lang, b === 100 ? "record.roundHundred" : "record.roundTen", { a });

/** What the line shows, for a screen reader: only what the step has drawn. */
export function describeRounding(lang: Lang, a: number, state: RoundingLineState) {
  const parts = [translate(lang, "a11y.roundingLine", { a, lower: state.lower ?? "", upper: state.upper ?? "" })];
  if (state.half !== undefined) parts.push(translate(lang, "a11y.roundingHalf", { half: state.half }));
  if (state.x !== undefined) parts.push(translate(lang, "a11y.roundingAnswer", { a, x: state.x }));
  return parts.join(" ");
}

/** The line; before the first step, the question it answers. */
export function RoundingLineStep({ a, b, state, lang }: { a: number; b: number; state: RoundingLineState; lang: Lang }) {
  const { lower, upper, half, x } = state;
  if (lower === undefined || upper === undefined) {
    return (
      <p className="mkx-rounding__question" data-testid="rounding-question">
        {roundText(lang, a, b)}
      </p>
    );
  }
  const tick = (upper - lower) / 10; // ten ticks between the two multiples: ones for a ten, tens for a hundred
  const pos = (n: number) => at((n - lower) / tick);
  const ticks = Array.from({ length: 11 }, (_, k) => k);
  return (
    <svg
      className="mkx-line mkx-rounding"
      viewBox={`0 0 ${at(10) + EDGE} 118`}
      role="img"
      aria-label={describeRounding(lang, a, state)}
      data-testid="rounding-line"
      data-lower={lower}
      data-upper={upper}
    >
      <line className="mkx-line__axis" x1={at(0) - 12} x2={at(10) + 12} y1={AXIS} y2={AXIS} />
      {ticks.map((k) => (
        <line key={k} className="mkx-line__tick" x1={at(k)} x2={at(k)} y1={AXIS - (k % 10 === 0 ? 10 : 5)} y2={AXIS + (k % 10 === 0 ? 10 : 5)} />
      ))}
      {half !== undefined ? (
        <line className="mkx-rounding__half" x1={pos(half)} x2={pos(half)} y1={AXIS - 16} y2={AXIS + 16} data-testid="rounding-half" />
      ) : null}
      {[lower, upper].map((n) => (
        <text key={n} className={x === n ? "mkx-line__mark mkx-line__mark--end" : "mkx-line__number"} x={pos(n)} y={AXIS + 34} textAnchor="middle">
          {n}
        </text>
      ))}
      {half !== undefined ? (
        <text className="mkx-line__number mkx-rounding__half-label" x={pos(half)} y={AXIS + 34} textAnchor="middle">
          {half}
        </text>
      ) : null}
      {x !== undefined ? (
        <>
          <path
            className="mkx-line__hop"
            d={`M ${pos(a)} ${AXIS - 8} Q ${(pos(a) + pos(x)) / 2} ${AXIS - 40} ${pos(x)} ${AXIS - 8}`}
            data-testid="rounding-hop"
          />
          <path className="mkx-line__arrow" d={`M ${pos(x) - 6} ${AXIS - 17} h 12 l -6 10 z`} />
          <circle className="mkx-line__end" cx={pos(x)} cy={AXIS} r={6} data-testid="rounding-answer" />
        </>
      ) : null}
      <circle className="mkx-line__start" cx={pos(a)} cy={AXIS} r={6} data-testid="rounding-number" />
      <text className="mkx-line__mark" x={pos(a)} y={AXIS - (x !== undefined ? 44 : 18)} textAnchor="middle">
        {a}
      </text>
    </svg>
  );
}

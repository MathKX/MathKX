// specs/070: a mixed number as one fraction, on bars that are 1 each: `wholes` of them coloured, and `top` of the `parts` of the
// last one. The help then draws the cuts, `cells`, and how many parts are coloured in each bar; and on its last step it names all
// of them, `count`, and the fraction, `x`. The service supplies every number; this only draws them. Each coloured part has an
// edge and a dot, and the figure is described in words, so its colour never carries the meaning alone.
import { translate, type Lang } from "../../i18n";
import { FractionText, mixedText, mixedWords } from "./Fraction";

export interface MixedBarsState {
  wholes?: number;
  top?: number;
  parts?: number;
  mixed?: string;
  /** Once the cuts are drawn, how many parts there are in each bar. */
  cells?: number;
  /** Only on the step that names the answer. */
  count?: number;
  x?: string;
}

const WIDE = 280;
const HIGH = 26;
const GAP = 8;
const EDGE = 2;
/** Beside the bars, for how many parts are coloured in each. */
const COUNTS = 40;

/** What the figure shows before the first step gives it. */
const drawnFor = (a: number, b: number, c: number, state: MixedBarsState) => ({ wholes: state.wholes ?? a, top: state.top ?? b, parts: state.parts ?? c });

export function MixedBars({ a, b, c, state, label }: { a: number; b: number; c: number; state: MixedBarsState; label: string }) {
  const { wholes, top, parts } = drawnFor(a, b, c, state);
  const { cells } = state;
  const unit = WIDE / parts;
  return (
    <svg className="mkx-shape mkx-quotient" viewBox={`${-EDGE} ${-EDGE} ${WIDE + COUNTS + 2 * EDGE} ${(wholes + 1) * (HIGH + GAP) - GAP + 2 * EDGE}`} role="img" aria-label={label} data-testid="mixed-bars" data-values={`${a} ${b}/${c} ${cells ?? 0}`}>
      {Array.from({ length: wholes + 1 }, (_, bar) => {
        const coloured = bar < wholes ? parts : top;
        const dots = cells === undefined ? [(coloured * unit) / 2] : Array.from({ length: coloured }, (_, i) => (i + 0.5) * unit);
        return (
          <g key={bar} transform={`translate(0 ${bar * (HIGH + GAP)})`} data-testid="mixed-bar" data-coloured={coloured}>
            <rect className="mkx-tenths__part mkx-tenths__part--plain" x={0} y={0} width={WIDE} height={HIGH} />
            <rect className="mkx-tenths__part mkx-tenths__part--coloured" x={0} y={0} width={coloured * unit} height={HIGH} />
            {cells === undefined ? null : <path className="mkx-tenths__cell mkx-mixed__cell" data-testid="mixed-cells" d={Array.from({ length: cells - 1 }, (_, i) => `M ${(i + 1) * unit} 0 V ${HIGH}`).join(" ")} />}
            {dots.map((x) => (
              <circle key={x} className="mkx-tenths__dot" cx={x} cy={HIGH / 2} r={3} />
            ))}
            <rect className="mkx-tenths__edge" x={0} y={0} width={WIDE} height={HIGH} />
            {cells === undefined ? null : (
              <text className="mkx-quotient__count" x={WIDE + COUNTS - 4} y={HIGH - 6} textAnchor="end" data-testid="mixed-count">
                {coloured}
              </text>
            )}
          </g>
        );
      })}
    </svg>
  );
}

export function describeMixedBars(lang: Lang, a: number, b: number, c: number, state: MixedBarsState) {
  const { wholes, top, parts } = drawnFor(a, b, c, state);
  return [
    translate(lang, "a11y.mixedBars", { s: wholes + 1, d: mixedWords(lang, wholes, top, parts) }),
    ...(state.cells === undefined ? [] : [translate(lang, "a11y.mixedBarsCut", { c: state.cells, each: [...Array.from({ length: wholes }, () => parts), top].join(", ") })]),
    ...(state.count === undefined ? [] : [translate(lang, "a11y.mixedBarsCount", { n: state.count })]),
  ].join(" ");
}

/** One step of the working; before the first step, the mixed number on its bars. */
export function MixedBarsStep({ a, b, c, state, lang }: { a: number; b: number; c: number; state: MixedBarsState | undefined; lang: Lang }) {
  const { x, mixed } = state ?? {};
  return (
    <div className="mkx-product-step" data-testid="mixed-bars-step">
      <MixedBars a={a} b={b} c={c} state={state ?? {}} label={describeMixedBars(lang, a, b, c, state ?? {})} />
      {x === undefined ? null : (
        <p className="mkx-cuboid__working mkx-tenths__working" data-testid="mixed-solved">
          <span className="mkx-cuboid__total">
            <FractionText text={`${mixed ?? mixedText(a, b, c)} = ${x}`} lang={lang} />
          </span>
        </p>
      )}
    </div>
  );
}

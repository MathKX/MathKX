// specs/070: a mixed number as one fraction, on bars that are 1 each: `wholes` of them coloured, and `top` of the `parts` of the
// last one. The help then draws the cuts, `cells`, and how many parts are coloured in each bar; and on its last step it names all
// of them, `count`, and the fraction, `x`. The service supplies every number; this only draws them. Each coloured part has an
// edge and a dot, and the figure is described in words, so its colour never carries the meaning alone.
// specs/071: and a fraction as a mixed number, on the same bars, cut from the start: `coloured` parts fill `wholes` of them and
// `top` of the last. The help then counts the full bars, which hold `taken` of the parts, and on its last step what is left.
// specs/073: and a whole number times a fraction, `top` parts of each of `times` bars, counted bar by bar.
import { translate, type Lang } from "../../i18n";
import { FractionText, fractionWords, mixedText, mixedWords } from "./Fraction";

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
/** Beside the bars, for how many parts are coloured in each, or for the fraction of one that is. */
const COUNTS = 40;
const FRACTIONS = 64;

/**
 * Bars that are 1 each, of `parts` equal parts, and how many of them are coloured in `each`. Once they are cut, each part has a dot
 * of its own. `beside` is what stands to the right of each bar.
 */
function PartBars({ each, parts, cut, beside, room = COUNTS, label, testId, values }: { each: number[]; parts: number; cut: boolean; beside: (string | number)[]; room?: number; label: string; testId: string; values: string }) {
  const unit = WIDE / parts;
  return (
    <svg className="mkx-shape mkx-quotient" viewBox={`${-EDGE} ${-EDGE} ${WIDE + room + 2 * EDGE} ${each.length * (HIGH + GAP) - GAP + 2 * EDGE}`} role="img" aria-label={label} data-testid={testId} data-values={values}>
      {each.map((coloured, bar) => {
        const dots = cut ? Array.from({ length: coloured }, (_, i) => (i + 0.5) * unit) : [(coloured * unit) / 2];
        return (
          <g key={bar} transform={`translate(0 ${bar * (HIGH + GAP)})`} data-testid="mixed-bar" data-coloured={coloured}>
            <rect className="mkx-tenths__part mkx-tenths__part--plain" x={0} y={0} width={WIDE} height={HIGH} />
            <rect className="mkx-tenths__part mkx-tenths__part--coloured" x={0} y={0} width={coloured * unit} height={HIGH} />
            {cut ? <path className="mkx-tenths__cell mkx-mixed__cell" data-testid="mixed-cells" d={Array.from({ length: parts - 1 }, (_, i) => `M ${(i + 1) * unit} 0 V ${HIGH}`).join(" ")} /> : null}
            {dots.map((x) => (
              <circle key={x} className="mkx-tenths__dot" cx={x} cy={HIGH / 2} r={3} />
            ))}
            <rect className="mkx-tenths__edge" x={0} y={0} width={WIDE} height={HIGH} />
            {beside[bar] === undefined ? null : (
              <text className="mkx-quotient__count" x={WIDE + room - 4} y={HIGH - 6} textAnchor="end" data-testid="mixed-count">
                {beside[bar]}
              </text>
            )}
          </g>
        );
      })}
    </svg>
  );
}

/** How many parts are coloured in each bar, for whole bars and `top` parts of one more. */
const inEach = (wholes: number, top: number, parts: number) => [...Array.from({ length: wholes }, () => parts), top];

/** What the figure shows before the first step gives it. */
const drawnFor = (a: number, b: number, c: number, state: MixedBarsState) => ({ wholes: state.wholes ?? a, top: state.top ?? b, parts: state.parts ?? c });

export function MixedBars({ a, b, c, state, label }: { a: number; b: number; c: number; state: MixedBarsState; label: string }) {
  const { wholes, top, parts } = drawnFor(a, b, c, state);
  const { cells } = state;
  return <PartBars each={inEach(wholes, top, parts)} parts={parts} cut={cells !== undefined} beside={cells === undefined ? [] : inEach(wholes, top, parts)} label={label} testId="mixed-bars" values={`${a} ${b}/${c} ${cells ?? 0}`} />;
}

export function describeMixedBars(lang: Lang, a: number, b: number, c: number, state: MixedBarsState) {
  const { wholes, top, parts } = drawnFor(a, b, c, state);
  return [
    translate(lang, "a11y.mixedBars", { s: wholes + 1, d: mixedWords(lang, wholes, top, parts) }),
    ...(state.cells === undefined ? [] : [translate(lang, "a11y.mixedBarsCut", { c: state.cells, each: inEach(wholes, top, parts).join(", ") })]),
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

export interface WholeBarsState {
  coloured?: number;
  parts?: number;
  wholes?: number;
  top?: number;
  fraction?: string;
  /** Once the full bars are counted, how many parts they hold. */
  taken?: number;
  /** Only on the step that names the answer. */
  x?: string;
}

/** One step of the working; before the first step, the fraction on its bars. */
export function WholeBarsStep({ a, b, state, lang }: { a: number; b: number; state: WholeBarsState | undefined; lang: Lang }) {
  const { coloured = a, parts = b, wholes, top, fraction = `${a}/${b}`, taken, x } = state ?? {};
  // The parts laid out from the first bar on; how many wholes they make, and what is left, is for the service to say.
  const each = Array.from({ length: Math.ceil(coloured / parts) }, (_, bar) => Math.min(parts, coloured - bar * parts));
  const label = [
    translate(lang, "a11y.wholeBars", { s: each.length, b: parts, each: each.join(", ") }),
    ...(taken === undefined || wholes === undefined ? [] : [translate(lang, "a11y.wholeBarsFull", { w: wholes, t: taken })]),
    ...(x === undefined || top === undefined ? [] : [translate(lang, "a11y.wholeBarsRest", { r: top })]),
  ].join(" ");
  const beside = taken === undefined ? [] : [...Array.from({ length: wholes ?? 0 }, () => 1), ...(x === undefined ? [] : [`${top}/${parts}`])];
  return (
    <div className="mkx-product-step" data-testid="whole-bars-step">
      <PartBars each={each} parts={parts} cut beside={beside} room={FRACTIONS} label={label} testId="whole-bars" values={`${a}/${b} ${taken ?? 0}`} />
      {x === undefined ? null : (
        <p className="mkx-cuboid__working mkx-tenths__working" data-testid="whole-solved">
          <span className="mkx-cuboid__total">
            <FractionText text={`${fraction} = ${x}`} lang={lang} />
          </span>
        </p>
      )}
    </div>
  );
}

export interface RepeatedBarsState {
  times?: number;
  top?: number;
  parts?: number;
  product?: string;
  /** Once the coloured parts are counted, how many there are after each bar, and in all. */
  counts?: number[];
  count?: number;
  /** Only on the step that names the answer, with the fraction in lowest terms when that is another. */
  x?: string;
  lowest?: string;
}

/** specs/073: a whole number times a fraction, with the fraction on as many bars; before the first step, the bars alone. */
export function RepeatedBarsStep({ a, b, c, state, lang }: { a: number; b: number; c: number; state: RepeatedBarsState | undefined; lang: Lang }) {
  const { times = a, top = b, parts = c, product = `${a} · ${b}/${c}`, counts, count, x, lowest } = state ?? {};
  const label = [
    translate(lang, "a11y.repeatedBars", { s: times, c: parts, b: top, f: fractionWords(lang, top, parts) }),
    ...(counts === undefined || count === undefined ? [] : [translate(lang, "a11y.repeatedBarsCounts", { each: counts.join(", "), n: count })]),
  ].join(" ");
  const each = Array.from({ length: times }, () => top);
  return (
    <div className="mkx-product-step" data-testid="repeated-bars-step">
      <PartBars each={each} parts={parts} cut beside={counts ?? []} label={label} testId="repeated-bars" values={`${product} ${count ?? 0}`} />
      {x === undefined ? null : (
        <p className="mkx-cuboid__working mkx-tenths__working" data-testid="repeated-solved">
          <span className="mkx-cuboid__total">
            <FractionText text={[product, x, ...(lowest === undefined ? [] : [lowest])].join(" = ")} lang={lang} />
          </span>
        </p>
      )}
    </div>
  );
}

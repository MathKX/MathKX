// specs/060: a fraction divided by a fraction. Two bars of one whole each: on the upper one the `first` coloured parts, on
// the lower one the `second`; the help then cuts both into the same equal parts; and on its last step it brackets off
// how many whole `times` the lower one's coloured parts fit in the upper one's, and the parts left, `rest`, and gives the
// quotient, `x`, with the fraction in lowest terms, `lowest`, when it can be simplified. The service supplies every
// number; this only draws them. The figure is described in words, so its colours never carry the meaning alone.
import { Fragment } from "react";
import { translate, type Lang } from "../../i18n";
import { FractionText, fractionWords } from "./Fraction";
import { divisionSign } from "./MultiplicationFigures";

export interface QuotientBarsState {
  firstParts?: number;
  first?: number;
  secondParts?: number;
  second?: number;
  /** Into how many each part of the question's own fraction is cut. */
  firstCut?: number;
  secondCut?: number;
  /** Only on the step that names the answer. */
  times?: number;
  rest?: number;
  x?: string;
  lowest?: string;
}

const WIDE = 320;
const HIGH = 40;
const FIRST = 32;
const SECOND = 152;
const range = (n: number) => Array.from({ length: n }, (_, i) => i);

function Bar({ top, parts, coloured, cut, name, id }: { top: number; parts: number; coloured: number; cut: number; name: string; id: string }) {
  const wide = WIDE / parts;
  return (
    <g data-testid={`quotient-${id}`}>
      <text className="mkx-quotient__name" x={0} y={top - 9} data-testid={`quotient-${id}-name`}>
        {name}
      </text>
      {range(parts).map((i) => (
        <rect key={i} className={`mkx-quotient__part mkx-quotient__part--${i < coloured ? id : "plain"}`} x={i * wide} y={top} width={wide} height={HIGH} data-testid={i < coloured ? "quotient-coloured" : "quotient-plain"} />
      ))}
      {/* Where the question's own parts meet, once each is cut into smaller ones. */}
      {cut > 1 ? range(parts / cut - 1).map((i) => <path key={i} className="mkx-quotient__joint" d={`M ${(i + 1) * cut * wide} ${top} v ${HIGH}`} />) : null}
    </g>
  );
}

interface BarsProps {
  /** The question's own fractions, as text. */
  names: [string, string];
  state: Required<Pick<QuotientBarsState, "firstParts" | "first" | "secondParts" | "second">> & QuotientBarsState;
  label: string;
}

export function QuotientBars({ names, state, label }: BarsProps) {
  const { firstParts, first, secondParts, second, firstCut = 1, secondCut = 1, times, rest = 0 } = state;
  const wide = WIDE / firstParts;
  const named = (name: string, coloured: number, parts: number) => (name === `${coloured}/${parts}` ? name : `${name} = ${coloured}/${parts}`);
  const bracket = (from: number, to: number, text: string, id: string) => (
    <g key={`${id} ${from}`} data-testid={id}>
      <path className="mkx-product__span" d={`M ${from * wide + 2} ${FIRST + HIGH + 5} v 6 H ${to * wide - 2} v -6`} />
      <text className="mkx-quotient__count" x={((from + to) / 2) * wide} y={FIRST + HIGH + 34} textAnchor="middle">
        {text}
      </text>
    </g>
  );
  return (
    <svg className="mkx-shape mkx-quotient" viewBox={`-14 0 ${WIDE + 28} ${SECOND + HIGH + 3}`} role="img" aria-label={label} data-testid="quotient-bars" data-values={`${first}/${firstParts} ${second}/${secondParts} ${times ?? "-"}`}>
      <Bar id="first" top={FIRST} parts={firstParts} coloured={first} cut={firstCut} name={named(names[0], first, firstParts)} />
      <Bar id="second" top={SECOND} parts={secondParts} coloured={second} cut={secondCut} name={named(names[1], second, secondParts)} />
      {times === undefined ? null : (
        <>
          {range(times).map((i) => bracket(i * second, (i + 1) * second, `${i + 1}`, "quotient-time"))}
          {rest > 0 ? bracket(times * second, first, `${rest}/${second}`, "quotient-rest") : null}
        </>
      )}
    </svg>
  );
}

/** A value the service wrote, "9/8" or "3", in words. */
const words = (lang: Lang, x: string) => {
  const [top = "", bottom] = x.split("/");
  return bottom === undefined ? top : fractionWords(lang, top, bottom);
};

export function describeQuotientBars(lang: Lang, { firstParts, first, secondParts, second, times, rest, x }: BarsProps["state"]) {
  return [
    translate(lang, "a11y.quotientBars", { a: first, b: firstParts, c: second, d: secondParts }),
    ...(times === undefined || rest === undefined || x === undefined ? [] : [translate(lang, "a11y.quotientTimes", { q: times, r: rest, x: words(lang, x) })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own fractions. */
export function QuotientBarsStep({ a, b, c, d, state, lang }: { a: number; b: number; c: number; d: number; state: QuotientBarsState; lang: Lang }) {
  const shown = { firstParts: b, first: a, secondParts: d, second: c, ...state };
  const { first, second, x, lowest } = shown;
  const sign = divisionSign(lang);
  return (
    <div className="mkx-product-step" data-testid="quotient-step">
      <QuotientBars names={[`${a}/${b}`, `${c}/${d}`]} state={shown} label={describeQuotientBars(lang, shown)} />
      {x === undefined ? null : (
        <p className="mkx-cuboid__working" data-testid="quotient-solved">
          {/* On a narrow screen the working breaks before an equals sign, and nowhere else. */}
          {[`${a}/${b} ${sign} ${c}/${d}`, `= ${first} ${sign} ${second}`, `= ${x}`, ...(lowest === undefined ? [] : [`= ${lowest}`])].map((part, i) => (
            <Fragment key={i}>
              {i === 0 ? null : " "}
              <span className="mkx-cuboid__total">
                <FractionText text={part} lang={lang} />
              </span>
            </Fragment>
          ))}
        </p>
      )}
    </div>
  );
}

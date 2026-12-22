// specs/064: a decimal divided by a whole number or a decimal, as a bar. The bar is `a`, ticked in `tenths` like a ruler; the
// help then cuts it into `parts` equal parts, or into pieces of `size` tenths; and on its last step it gives the other of the
// two and the answer, `x`. The service supplies every number; this only draws them. The cuts are heavy lines and the figure
// is described in words, so its colour never carries the meaning alone.
import { Fragment } from "react";
import { localDecimal, translate, type Lang } from "../../i18n";
import { shownDecimal } from "./Decimals";
import { writtenQuestion } from "./MathExpr";
import { divisionSign } from "./MultiplicationFigures";

export interface DecimalBarState {
  tenths?: number;
  /** How many parts: from the second step when b is whole, and otherwise only on the step that names the answer. */
  parts?: number;
  /** How many tenths in each: from the second step when b has tenths, and otherwise only on that last step. */
  size?: number;
  x?: string;
}

const LEFT = 8;
const TOP = 40;
const WIDE = 304;
const HIGH = 56;
const BELOW = TOP + HIGH;
/** Pieces narrower than this are not numbered; the working still says how many there are. */
const NUMBERED = 22;

interface BarProps {
  a: number;
  b: number;
  state: DecimalBarState;
  lang: Lang;
  label: string;
}

export function DecimalBar({ a, b, state: { tenths = a / 10, parts, size, x }, lang, label }: BarProps) {
  const shared = b % 100 === 0;
  const tick = WIDE / tenths;
  // The width of one piece, once the bar is cut.
  const wide = size !== undefined ? size * tick : parts !== undefined ? WIDE / parts : undefined;
  const pieces = wide === undefined ? 0 : Math.round(WIDE / wide);
  const at = (i: number, step: number) => LEFT + i * step;
  // What one piece is: known from the start when b has tenths, and the answer when b is whole.
  const piece = wide === undefined ? undefined : shared ? (x === undefined ? undefined : localDecimal(lang, x)) : shownDecimal(lang, b);
  const counted = !shared && x !== undefined && wide !== undefined && wide >= NUMBERED;
  return (
    <svg className="mkx-shape mkx-product" viewBox={`0 0 ${LEFT * 2 + WIDE} ${BELOW + 38}`} role="img" aria-label={label} data-testid="decimal-bar" data-values={`${a} ${b} ${wide === undefined ? 0 : 1}`}>
      <text className="mkx-product__name" x={LEFT + WIDE / 2} y={22} textAnchor="middle" data-testid="bar-whole">
        {shownDecimal(lang, a)}
      </text>
      <path className="mkx-product__span" d={`M ${LEFT + 1} ${TOP - 4} V ${TOP - 10} H ${LEFT + WIDE - 1} V ${TOP - 4}`} />
      <rect className="mkx-area__taken" x={LEFT} y={TOP} width={WIDE} height={HIGH} />
      <path
        className="mkx-bar__tick"
        data-testid="bar-ticks"
        d={Array.from({ length: tenths - 1 }, (_, i) => `M ${at(i + 1, tick)} ${TOP} v ${(i + 1) % 10 === 0 ? 20 : 10}`).join(" ")}
      />
      {wide === undefined ? null : <path className="mkx-bar__cut" data-testid="bar-cuts" d={Array.from({ length: pieces - 1 }, (_, i) => `M ${at(i + 1, wide)} ${TOP} v ${HIGH}`).join(" ")} />}
      <rect className="mkx-area__edge" x={LEFT} y={TOP} width={WIDE} height={HIGH} />
      {counted
        ? Array.from({ length: pieces }, (_, i) => (
            <text key={i} className="mkx-product__name" x={at(i, wide) + wide / 2} y={BELOW - 10} textAnchor="middle" data-testid="bar-number">
              {i + 1}
            </text>
          ))
        : null}
      {piece === undefined || wide === undefined ? null : (
        <g data-testid="bar-piece">
          <path className="mkx-product__span" d={`M ${LEFT + 1} ${BELOW + 5} v 6 H ${LEFT + wide - 1} v -6`} />
          <text className="mkx-product__name" x={Math.max(LEFT + wide / 2, LEFT + 17)} y={BELOW + 32} textAnchor="middle">
            {piece}
          </text>
        </g>
      )}
    </svg>
  );
}

export function describeDecimalBar(lang: Lang, a: number, b: number, { tenths, parts, size, x }: DecimalBarState) {
  const shared = b % 100 === 0;
  const cut = shared ? parts : size;
  const found = shared ? size : parts;
  return [
    translate(lang, "a11y.decimalBar", { a: shownDecimal(lang, a), m: tenths ?? a / 10 }),
    ...(cut === undefined ? [] : [translate(lang, shared ? "a11y.decimalBarParts" : "a11y.decimalBarPieces", { n: cut })]),
    ...(x === undefined || found === undefined ? [] : [translate(lang, shared ? "a11y.decimalBarEach" : "a11y.decimalBarCount", { p: found, x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the number to divide. */
export function DecimalBarStep({ a, b, state, lang }: { a: number; b: number; state: DecimalBarState | undefined; lang: Lang }) {
  const { tenths, parts, size, x } = state ?? {};
  const [by, found] = b % 100 === 0 ? [parts, size] : [size, parts];
  return (
    <div className="mkx-product-step" data-testid="decimal-bar-step">
      <DecimalBar a={a} b={b} state={state ?? {}} lang={lang} label={describeDecimalBar(lang, a, b, state ?? {})} />
      {x === undefined || by === undefined || found === undefined ? null : (
        <ul className="mkx-cuboid__lines" data-testid="bar-working">
          <li className="mkx-cuboid__working">{translate(lang, "a11y.decimalBarTenths", { m: tenths ?? "", sign: divisionSign(lang), n: by, p: found })}</li>
          <li className="mkx-cuboid__working" data-testid="bar-solved">
            {/* On a narrow screen the working breaks before an equals sign, and nowhere else. */}
            {[writtenQuestion(lang, "decimal-quotient", a, b), `= ${localDecimal(lang, x)}`].map((part, i) => (
              <Fragment key={i}>
                {i === 0 ? null : " "}
                <span className="mkx-cuboid__total">{part}</span>
              </Fragment>
            ))}
          </li>
        </ul>
      )}
    </div>
  );
}

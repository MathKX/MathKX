// specs/063: a decimal times a whole number or a decimal, as an area. A rectangle `a` high and `b` wide stands on squares with
// sides of 1; the help then cuts every square into tenths, across and, when both numbers have tenths, down too, which makes
// `rows` rows with `columns` parts each; and on its last step it gives the `count` of the parts and the product, `x`, also
// without a needless zero, `shorter`. The service supplies every number; this only draws them. The rectangle has a heavy
// edge and is described in words, so its colour never carries the meaning alone.
import { Fragment } from "react";
import { localDecimal, translate, type Lang } from "../../i18n";
import { shownDecimal } from "./Decimals";
import { writtenQuestion } from "./MathExpr";

export interface DecimalAreaState {
  /** From the step that cuts the squares. */
  rows?: number;
  columns?: number;
  /** Only on the step that names the answer. */
  count?: number;
  x?: string;
  shorter?: string;
}

const LEFT = 58;
const TOP = 40;
const WIDE = 260;
const HIGH = 240;
const LARGEST = 200;
const EDGE = 3;

/** The rectangle on its squares; a and b are hundredths. */
export function DecimalArea({ a, b, cut, lang, label }: { a: number; b: number; cut: boolean; lang: Lang; label: string }) {
  const [across, down] = [Math.ceil(b / 100), Math.ceil(a / 100)];
  const unit = Math.min(WIDE / across, HIGH / down, LARGEST);
  const [wide, high] = [(b / 100) * unit, (a / 100) * unit];
  const [right, bottom] = [LEFT + across * unit, TOP + down * unit];
  const lines = (count: number) => Array.from({ length: count + 1 }, (_, i) => i);
  const flat = (parts: number) => lines(down * parts).map((i) => `M ${LEFT} ${TOP + (i * unit) / parts} H ${right}`);
  const upright = (parts: number) => lines(across * parts).map((i) => `M ${LEFT + (i * unit) / parts} ${TOP} V ${bottom}`);
  const downToo = b % 100 !== 0;
  return (
    <svg className="mkx-shape mkx-product" viewBox={`0 0 ${LEFT + WIDE + EDGE} ${bottom + EDGE}`} role="img" aria-label={label} data-testid="decimal-area" data-values={`${a} ${b} ${cut ? 1 : 0}`}>
      <text className="mkx-product__name" x={LEFT + wide / 2} y={22} textAnchor="middle" data-testid="area-wide">
        {shownDecimal(lang, b)}
      </text>
      <path className="mkx-product__span" d={`M ${LEFT + 2} ${TOP - 4} V ${TOP - 10} H ${LEFT + wide - 2} V ${TOP - 4}`} />
      <text className="mkx-product__name" x={LEFT - 15} y={TOP + high / 2 + 7} textAnchor="end" data-testid="area-high">
        {shownDecimal(lang, a)}
      </text>
      <path className="mkx-product__span" d={`M ${LEFT - 4} ${TOP + 2} H ${LEFT - 10} V ${TOP + high - 2} H ${LEFT - 4}`} />
      <rect className="mkx-area__ground" x={LEFT} y={TOP} width={across * unit} height={down * unit} />
      <rect className="mkx-area__taken" x={LEFT} y={TOP} width={wide} height={high} />
      {cut ? <path className="mkx-area__part" data-testid="area-parts" d={[...flat(10), ...(downToo ? upright(10) : [])].join(" ")} /> : null}
      <path className="mkx-area__square" d={[...flat(1), ...upright(1)].join(" ")} />
      <rect className="mkx-area__edge" x={LEFT} y={TOP} width={wide} height={high} />
    </svg>
  );
}

export function describeDecimalArea(lang: Lang, a: number, b: number, { rows, columns, count, x }: DecimalAreaState) {
  return [
    translate(lang, "a11y.decimalArea", { a: shownDecimal(lang, a), b: shownDecimal(lang, b) }),
    ...(rows === undefined || columns === undefined ? [] : [translate(lang, "a11y.decimalAreaCut", { m: rows, n: columns })]),
    ...(count === undefined || x === undefined ? [] : [translate(lang, "a11y.decimalAreaCount", { p: count, x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question it answers. */
export function DecimalAreaStep({ a, b, state, lang }: { a: number; b: number; state: DecimalAreaState | undefined; lang: Lang }) {
  const { rows, columns, count, x, shorter } = state ?? {};
  const question = writtenQuestion(lang, "decimal-product", a, b);
  return (
    <div className="mkx-product-step" data-testid="decimal-area-step">
      <DecimalArea a={a} b={b} cut={rows !== undefined} lang={lang} label={describeDecimalArea(lang, a, b, state ?? {})} />
      {count === undefined || x === undefined ? null : (
        <ul className="mkx-cuboid__lines" data-testid="area-working">
          <li className="mkx-cuboid__working">{translate(lang, "a11y.decimalAreaAll", { m: rows ?? "", n: columns ?? "", p: count })}</li>
          <li className="mkx-cuboid__working" data-testid="area-solved">
            {/* On a narrow screen the working breaks before an equals sign, and nowhere else. */}
            {[question, `= ${localDecimal(lang, x)}`, ...(shorter === undefined ? [] : [`= ${localDecimal(lang, shorter)}`])].map((part, i) => (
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

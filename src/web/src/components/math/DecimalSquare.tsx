// specs/065: a fraction as a decimal, on squares that are 1 each. Every square is cut into `parts` equal parts, and `coloured`
// of them are coloured, from the left; the help then cuts every square into `cells` tenths or hundredths; and on its last step
// it counts the coloured ones and writes the decimal, `x`. The service supplies every number; this only draws them. A coloured
// part has a dot, and the figure is described in words, so its colour never carries the meaning alone.
import { Fragment } from "react";
import { localDecimal, translate, type Lang } from "../../i18n";
import { FractionText } from "./Fraction";

export interface DecimalSquareState {
  squares?: number;
  parts?: number;
  coloured?: number;
  /** 10 or 100, once the squares are cut into tenths or hundredths. */
  cells?: number;
  /** Only on the step that names the answer. */
  count?: number;
  x?: string;
  /** `x` without the zero at its end. */
  shorter?: string;
}

/** How wide and high each part is, in tenths of the square's side, so that tenths and hundredths fit into the parts. */
const PART: Record<number, readonly [number, number]> = { 2: [5, 10], 4: [5, 5], 5: [2, 10], 10: [1, 10], 20: [1, 5], 25: [2, 2], 50: [1, 2] };
const WIDE = 320;
const GAP = 8;
const EDGE = 3;
/** The side of a square when there are one, two, or three of them. */
const SIDES = [190, 150, 99];

/** How many squares the fraction needs, before the first step gives it. */
const squaresFor = (a: number, b: number) => Math.floor(a / b) + 1;

interface SquareProps {
  a: number;
  b: number;
  state: DecimalSquareState;
  label: string;
}

export function DecimalSquare({ a, b, state: { squares = squaresFor(a, b), parts = b, coloured = a, cells }, label }: SquareProps) {
  const side = SIDES[squares - 1] ?? 99;
  const left = (WIDE - squares * side - (squares - 1) * GAP) / 2;
  const [w, h] = PART[parts] ?? [10 / parts, 10];
  const unit = side / 10;
  const down = Math.round(10 / h);
  const lines = (n: number) => Array.from({ length: n }, (_, i) => i + 1);
  return (
    <svg className="mkx-shape mkx-tenths" viewBox={`0 0 ${WIDE} ${side + 2 * EDGE}`} role="img" aria-label={label} data-testid="decimal-square" data-values={`${a} ${b} ${cells ?? 0}`}>
      {Array.from({ length: squares }, (_, square) => (
        <g key={square} transform={`translate(${left + square * (side + GAP)} ${EDGE})`} data-testid="decimal-square-one">
          {Array.from({ length: parts }, (_, i) => {
            const on = square * parts + i < coloured;
            const [x, y] = [Math.floor(i / down) * w * unit, (i % down) * h * unit];
            return (
              <rect key={i} className={`mkx-tenths__part mkx-tenths__part--${on ? "coloured" : "plain"}`} x={x} y={y} width={w * unit} height={h * unit} data-testid={on ? "square-coloured" : "square-plain"} />
            );
          })}
          {cells === undefined ? null : (
            <path className="mkx-tenths__cell" data-testid="square-cells" d={[...lines(9).map((i) => `M ${i * unit} 0 V ${side}`), ...(cells === 100 ? lines(9).map((i) => `M 0 ${i * unit} H ${side}`) : [])].join(" ")} />
          )}
          {Array.from({ length: Math.max(0, Math.min(parts, coloured - square * parts)) }, (_, i) => (
            <circle key={i} className="mkx-tenths__dot" cx={(Math.floor(i / down) + 0.5) * w * unit} cy={((i % down) + 0.5) * h * unit} r={side / 50} />
          ))}
          <rect className="mkx-tenths__edge" x={0} y={0} width={side} height={side} />
        </g>
      ))}
    </svg>
  );
}

const cellKey = (kind: "Cut" | "Count", cells: number) => `a11y.decimalSquare${kind}${cells === 10 ? "Tenths" : "Hundredths"}` as const;

export function describeDecimalSquare(lang: Lang, a: number, b: number, { squares = squaresFor(a, b), parts = b, coloured = a, cells, count }: DecimalSquareState) {
  return [
    translate(lang, squares > 1 ? "a11y.decimalSquares" : "a11y.decimalSquare", { s: squares, n: parts, a: coloured }),
    ...(cells === undefined ? [] : [translate(lang, cellKey("Cut", cells))]),
    ...(cells === undefined || count === undefined ? [] : [translate(lang, cellKey("Count", cells), { n: count })]),
  ].join(" ");
}

/** One step of the working; before the first step, the fraction on its squares. */
export function DecimalSquareStep({ a, b, state, lang }: { a: number; b: number; state: DecimalSquareState | undefined; lang: Lang }) {
  const { cells, count, x, shorter } = state ?? {};
  const ends = [x, shorter].flatMap((n) => (n === undefined ? [] : [`= ${localDecimal(lang, n)}`]));
  return (
    <div className="mkx-product-step" data-testid="decimal-square-step">
      <DecimalSquare a={a} b={b} state={state ?? {}} label={describeDecimalSquare(lang, a, b, state ?? {})} />
      {x === undefined || cells === undefined || count === undefined ? null : (
        <p className="mkx-cuboid__working mkx-tenths__working" data-testid="square-solved">
          {/* On a narrow screen the working breaks before an equals sign, and nowhere else. */}
          {[`${a}/${b}`, ...(cells === b ? [] : [`= ${count}/${cells}`]), ...ends].map((part, i) => (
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

// specs/066: a decimal as a fraction, on squares that are 1 each. `coloured` of the `parts` in each square, tenths or hundredths,
// are coloured, column by column from the left; the help then draws the cuts, `cells`; and on its last step it names the
// fraction, `x`, and the same one in `lowest` terms. The service supplies every number; this only draws them. The coloured part
// has an edge and a dot, and the figure is described in words, so its colour never carries the meaning alone.
import { Fragment } from "react";
import { localDecimal, translate, type Lang } from "../../i18n";
import { decimalText } from "./Decimals";
import { FractionText } from "./Fraction";

export interface PlaceSquareState {
  squares?: number;
  parts?: number;
  coloured?: number;
  decimal?: string;
  /** 10 or 100, once the cuts are drawn. */
  cells?: number;
  /** Only on the step that names the answer. */
  x?: string;
  /** The fraction in lowest terms, when that is another. */
  lowest?: string;
}

const WIDE = 320;
const GAP = 8;
const EDGE = 3;
/** The side of a square when there are one, two, or three of them. */
const SIDES = [190, 150, 99];

/** What the figure shows before the first step gives it. */
const drawnFor = (a: number, b: number, state: PlaceSquareState) => ({
  squares: state.squares ?? Math.floor(a / b) + 1,
  parts: state.parts ?? b,
  coloured: state.coloured ?? a,
  decimal: state.decimal ?? decimalText(a, b),
});

export function PlaceSquare({ a, b, state, label }: { a: number; b: number; state: PlaceSquareState; label: string }) {
  const { squares, parts, coloured } = drawnFor(a, b, state);
  const { cells } = state;
  const side = SIDES[squares - 1] ?? 99;
  const left = (WIDE - squares * side - (squares - 1) * GAP) / 2;
  const unit = side / 10;
  const lines = Array.from({ length: 9 }, (_, i) => (i + 1) * unit);
  return (
    <svg className="mkx-shape mkx-tenths" viewBox={`0 0 ${WIDE} ${side + 2 * EDGE}`} role="img" aria-label={label} data-testid="place-square" data-values={`${a} ${b} ${cells ?? 0}`}>
      {Array.from({ length: squares }, (_, square) => {
        // In tenths of the side: whole columns, and then how far down the next one.
        const here = (Math.max(0, Math.min(parts, coloured - square * parts)) * 100) / parts;
        const [full, over] = [Math.floor(here / 10), here % 10];
        const [cx, cy] = full > 0 ? [full / 2, 5] : [0.5, over / 2];
        return (
          <g key={square} transform={`translate(${left + square * (side + GAP)} ${EDGE})`} data-testid="place-square-one">
            <rect className="mkx-tenths__part mkx-tenths__part--plain" x={0} y={0} width={side} height={side} />
            <path
              className="mkx-tenths__part mkx-tenths__part--coloured"
              data-testid="place-coloured"
              data-hundredths={here}
              d={`M 0 0 H ${(over > 0 ? full + 1 : full) * unit} V ${over > 0 ? over * unit : side} H ${full * unit} V ${side} H 0 Z`}
            />
            {cells === undefined ? null : (
              <path className="mkx-tenths__cell" data-testid="place-cells" d={[...lines.map((at) => `M ${at} 0 V ${side}`), ...(cells === 100 ? lines.map((at) => `M 0 ${at} H ${side}`) : [])].join(" ")} />
            )}
            <circle className="mkx-tenths__dot" cx={cx * unit} cy={cy * unit} r={side / 50} />
            <rect className="mkx-tenths__edge" x={0} y={0} width={side} height={side} />
          </g>
        );
      })}
    </svg>
  );
}

export function describePlaceSquare(lang: Lang, a: number, b: number, state: PlaceSquareState) {
  const { squares, coloured, decimal } = drawnFor(a, b, state);
  const unit = state.cells === 10 ? "Tenths" : "Hundredths";
  return [
    translate(lang, squares > 1 ? "a11y.placeSquares" : "a11y.placeSquare", { s: squares, d: decimal }),
    ...(state.cells === undefined ? [] : [translate(lang, `a11y.placeSquareCut${unit}`)]),
    ...(state.x === undefined ? [] : [translate(lang, `a11y.decimalSquareCount${unit}`, { n: coloured })]),
  ].join(" ");
}

/** One step of the working; before the first step, the decimal on its squares. */
export function PlaceSquareStep({ a, b, state, lang }: { a: number; b: number; state: PlaceSquareState | undefined; lang: Lang }) {
  const { x, lowest } = state ?? {};
  const { decimal } = drawnFor(a, b, state ?? {});
  return (
    <div className="mkx-product-step" data-testid="place-square-step">
      <PlaceSquare a={a} b={b} state={state ?? {}} label={describePlaceSquare(lang, a, b, state ?? {})} />
      {x === undefined ? null : (
        <p className="mkx-cuboid__working mkx-tenths__working" data-testid="place-solved">
          {/* On a narrow screen the working breaks before an equals sign, and nowhere else. */}
          {[localDecimal(lang, decimal), `= ${x}`, ...(lowest === undefined ? [] : [`= ${lowest}`])].map((part, i) => (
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

// specs/101: expected numbers. A bar for all the draws, split into as many equal parts as there are balls, with one marked for each red
// ball. The help finds how many draws a part is, and on its last step how many the marked ones are together. The service supplies every
// number; this only draws them, writes the colour under the marked parts, and describes the bar in words.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface ExpectedState {
  /** As many parts as there are balls, and as many of them marked as there are red ones. */
  parts?: number;
  marked?: number;
  /** From the second step: how many draws a part is. */
  each?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const SIDE = 18;
const LONG = 240;
const TOP = 28;
const HIGH = 44;
/** Half the width of the longest text under the bar, "røde: 120". */
const HALF = 52;
const FLOOR = TOP + HIGH;

/** One step of the working; before the first step, the whole bar. */
export function ExpectedStep({ a, c, state, lang }: { a: number; b: number; c: number; state: ExpectedState | undefined; lang: Lang }) {
  const { parts = 1, marked = 0, each, x } = state ?? {};
  const wide = LONG / parts;
  const label = [
    marked === 0 ? translate(lang, "a11y.drawsBlank", { c }) : translate(lang, "a11y.drawsBar", { c, n: parts, a: marked }),
    ...(each === undefined ? [] : [translate(lang, "a11y.drawsEach", { k: each })]),
    ...(x !== undefined ? [translate(lang, "a11y.drawsSolved", { x })] : marked === 0 ? [] : [translate(lang, "a11y.drawsAsked")]),
  ].join(" ");
  const lines = [...(each === undefined ? [] : [`${c}\u00a0${divisionSign(lang)}\u00a0${parts} = ${each}`]), ...(x === undefined ? [] : [`${each} · ${a} = ${x}`])];
  return (
    <div className="mkx-distance-step" data-testid="expected-count-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${LONG + 2 * SIDE} ${FLOOR + 34}`} role="img" aria-label={label} data-testid="expected-count-figure">
        <text className="mkx-distance__km" x={SIDE + LONG / 2} y={TOP - 9} textAnchor="middle">
          {c}
        </text>
        {Array.from({ length: parts }, (_, i) => (
          <rect key={i} className={i < marked ? "mkx-probability__ball mkx-probability__ball--red" : "mkx-travel__road"} x={SIDE + i * wide} y={TOP} width={wide} height={HIGH} data-testid={i < marked ? "draws-marked" : "draws-part"} />
        ))}
        {marked === 0 ? null : (
          <>
            <path className="mkx-product__span" d={`M ${SIDE} ${FLOOR + 5} v 6 H ${SIDE + marked * wide} v -6`} />
            <text className="mkx-distance__km" x={Math.max(SIDE + (marked * wide) / 2, HALF)} y={FLOOR + 29} textAnchor="middle" data-testid="draws-red">
              {translate(lang, "a11y.drawsRed", { x: x ?? "?" })}
            </text>
          </>
        )}
      </svg>
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines">
          {lines.map((line, i) => (
            <li key={line} className={`mkx-cuboid__working${i === 1 ? " mkx-cuboid__total" : ""}`}>
              {line}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

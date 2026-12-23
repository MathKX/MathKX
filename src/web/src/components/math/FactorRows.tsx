// specs/085: two powers of the same base, multiplied or divided. The factors of each power stand in a row; when the powers are
// divided, the first row is over a fraction line and the second under it. The help counts the factors, or crosses out as many over
// the line as under it, and on its last step gives the exponent, `x`. The service supplies every number; this only draws them.
// Factors crossed out have a line through them, and the rows are described in words, so colour never carries the meaning alone.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";
import { powerText } from "./PowerFigures";

export interface PowerRuleState {
  base?: number;
  first?: number;
  second?: number;
  /** 1 when the first power is divided by the second. */
  divide?: number;
  /** 1 from the step that counts the factors of powers multiplied. */
  counted?: number;
  /** How many factors are crossed out in each row, from the step that does it. */
  crossed?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const LABEL = 56;
const PITCH = 30;
const CELL = 24;
const HIGH = 26;
const ROWS = [24, 80];
const BETWEEN = 65;
/** A short row is not drawn larger than a row of this many factors would be. */
const FEWEST = 6;

/** One step of the working; before the first step, the question's own numbers. */
export function PowerRuleStep({ a, b, c, state, lang }: { a: number; b: number; c: number; state: PowerRuleState | undefined; lang: Lang }) {
  const { base = a, first = b, second = Math.abs(c), divide = c < 0 ? 1 : 0, counted, crossed = 0, x } = state ?? {};
  const over = divide === 1;
  const counts = counted !== undefined || crossed > 0;
  const label = [
    translate(lang, over ? "a11y.powerRowsOver" : "a11y.powerRowsTimes", { a: base, b: first, n: second }),
    ...(crossed > 0 ? [translate(lang, "a11y.powerRowsCrossed", { n: crossed })] : []),
    ...(x === undefined ? [] : [translate(lang, over ? "a11y.powerRowsLeft" : "a11y.powerRowsAll", { x })]),
  ].join(" ");
  const marked = (row: number, i: number) => x !== undefined && (!over || (row === 0 && i >= crossed));
  // The raised exponents are also said in words, since a screen reader may read 5² as 52 (PR 168 review).
  const lines: { question: string; result: string; spoken?: string }[] = x === undefined ? [] : [
    { question: `${first} ${over ? "−" : "+"} ${second}`, result: `${x}` },
    {
      question: `${powerText(base, first)} ${over ? divisionSign(lang) : "·"} ${powerText(base, second)}`,
      result: powerText(base, x),
      spoken: translate(lang, over ? "a11y.powerSolvedOver" : "a11y.powerSolvedTimes", { a: base, b: first, n: second, x }),
    },
  ];
  return (
    <div className="mkx-distance-step" data-testid="power-rule-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${LABEL + Math.max(first, second, FEWEST) * PITCH} 128`} role="img" aria-label={label} data-testid="power-rule-figure">
        {[first, second].map((factors, row) => {
          const top = ROWS[row] ?? 0;
          return (
            <g key={row}>
              <text className="mkx-shape__length" x={0} y={top + 20} data-testid="power-rule-power">
                {powerText(base, factors)}
              </text>
              {Array.from({ length: factors }, (_, i) => {
                const left = LABEL + i * PITCH;
                return (
                  <g key={i} data-testid={marked(row, i) ? "power-rule-marked" : "power-rule-factor"}>
                    <rect className={marked(row, i) ? "mkx-distance__part" : "mkx-travel__road"} x={left} y={top} width={CELL} height={HIGH} />
                    <text className="mkx-distance__km" x={left + CELL / 2} y={top + 19} textAnchor="middle">
                      {base}
                    </text>
                    {i === factors - 1 ? null : <circle className="mkx-choice__mark" cx={left + (CELL + PITCH) / 2} cy={top + HIGH / 2} r={1.5} />}
                    {i < crossed ? <line className="mkx-power-rule__crossed" x1={left - 1} y1={top + HIGH + 2} x2={left + CELL + 1} y2={top - 2} data-testid="power-rule-crossed" /> : null}
                  </g>
                );
              })}
              {counts ? (
                <text className="mkx-distance__km" x={LABEL} y={row === 0 ? 16 : top + HIGH + 18} data-testid="power-rule-count">
                  {translate(lang, "a11y.powerRowsCount", { n: factors })}
                </text>
              ) : null}
            </g>
          );
        })}
        {over ? <line className="mkx-distance__tick" x1={0} y1={BETWEEN} x2={LABEL + Math.max(first, second) * PITCH - PITCH + CELL} y2={BETWEEN} data-testid="power-rule-line" /> : <circle className="mkx-choice__mark" cx={14} cy={BETWEEN} r={3} data-testid="power-rule-times" />}
      </svg>
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines" data-testid="power-rule-working">
          {lines.map(({ question, result, spoken }) => (
            <li key={question} className="mkx-cuboid__working" data-testid={spoken === undefined ? undefined : "power-rule-solved"}>
              {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
              <span aria-hidden={spoken === undefined ? undefined : true}>
                <span className="mkx-cuboid__total">{question}</span> <span className="mkx-cuboid__total">{`= ${result}`}</span>
              </span>
              {spoken === undefined ? null : <span className="mkx-visually-hidden">{spoken}</span>}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

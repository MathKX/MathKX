// specs/084: in how many ways one thing of each kind can be chosen. A column is a sweater and a row a pair of trousers, so a square
// is one of each; with hats too, the last step draws one such grid for each hat. The service supplies every number; this only
// draws them. The marked squares also have a mark in them, so their colour never carries the meaning alone.
import { translate, type Lang } from "../../i18n";

export interface ChoiceState {
  first?: number;
  second?: number;
  third?: number;
  /** The ways with one sweater, when there are two kinds of things. */
  each?: number;
  /** The ways with one hat, when there are three. */
  pair?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const WIDTH = 300;
const TOP = 28;
const CELL = 26;
const SMALL = 18;
const LABEL = 26;
const PER_ROW = 2;

/** The question's own numbers, before the first step. */
const asked = (a: number, b: number, c: number): ChoiceState => ({ first: a, second: b, ...(c > 1 ? { third: c } : {}) });

/** One step of the working. */
export function ChoiceStep({ a, b, c, state, lang }: { a: number; b: number; c: number; state: ChoiceState | undefined; lang: Lang }) {
  const { first = a, second = b, third, each, pair, x } = state?.first === undefined ? asked(a, b, c) : state;
  const grids = third !== undefined && x !== undefined ? third : 1;
  const cell = grids > 1 ? SMALL : CELL;
  const [wide, high] = [first * cell, second * cell];
  const label = [
    translate(lang, "a11y.choiceGrid", { a: first, b: second }),
    ...(grids > 1 ? [translate(lang, "a11y.choiceHats", { c: grids })] : []),
    ...(each !== undefined && x === undefined ? [translate(lang, "a11y.choiceEach", { b: each })] : []),
    ...(pair !== undefined ? [translate(lang, "a11y.choicePair", { p: pair })] : []),
    ...(x !== undefined ? [translate(lang, "a11y.choiceAll", { x })] : []),
  ].join(" ");
  const marked = (column: number) => x !== undefined || pair !== undefined || (each !== undefined && column === 0);
  const rows = Math.ceil(grids / PER_ROW);
  const rowHigh = high + (grids > 1 ? LABEL + 8 : 0);
  const bottom = TOP + rows * rowHigh;
  const left = (grid: number) => (grids === 1 ? (WIDTH - wide) / 2 : (WIDTH / PER_ROW) * (grid % PER_ROW) + (WIDTH / PER_ROW - wide) / 2);
  const lines: [string, string][] = [
    ...(pair === undefined ? [] : [[`${first} · ${second}`, `${pair}`] as [string, string]]),
    ...(x === undefined ? [] : [[third === undefined ? `${first} · ${second}` : `${pair} · ${third}`, `${x}`] as [string, string]]),
  ];
  return (
    <div className="mkx-distance-step" data-testid="choice-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${WIDTH} ${bottom + LABEL}`} role="img" aria-label={label} data-testid="choice-figure">
        <text className="mkx-distance__km" x={WIDTH / 2} y={18} textAnchor="middle" data-testid="choice-across">
          {translate(lang, "a11y.choiceAcross", { a: first })}
        </text>
        {Array.from({ length: grids }, (_, grid) => {
          const top = TOP + Math.floor(grid / PER_ROW) * rowHigh;
          return (
            <g key={grid} data-testid="choice-grid">
              {Array.from({ length: first * second }, (_, i) => {
                const [column, row] = [i % first, Math.floor(i / first)];
                const [cx, cy] = [left(grid) + column * cell, top + row * cell];
                return (
                  <g key={i} data-testid={marked(column) ? "choice-marked" : "choice-square"}>
                    <rect className={marked(column) ? "mkx-distance__part" : "mkx-travel__road"} x={cx} y={cy} width={cell} height={cell} />
                    {marked(column) ? <circle className="mkx-choice__mark" cx={cx + cell / 2} cy={cy + cell / 2} r={cell / 6} /> : null}
                  </g>
                );
              })}
              {grids === 1 ? null : (
                <text className="mkx-distance__km" x={left(grid) + wide / 2} y={top + high + 18} textAnchor="middle" data-testid="choice-hat">
                  {translate(lang, "a11y.choiceHat", { n: grid + 1 })}
                </text>
              )}
            </g>
          );
        })}
        <text className="mkx-distance__km" x={WIDTH / 2} y={bottom + 20} textAnchor="middle" data-testid="choice-down">
          {translate(lang, "a11y.choiceDown", { b: second })}
        </text>
      </svg>
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines" data-testid="choice-working">
          {lines.map(([question, result], i) => (
            <li key={question} className="mkx-cuboid__working" data-testid={x !== undefined && i === lines.length - 1 ? "choice-solved" : undefined}>
              {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
              <span className="mkx-cuboid__total">{question}</span> <span className="mkx-cuboid__total">{`= ${result}`}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

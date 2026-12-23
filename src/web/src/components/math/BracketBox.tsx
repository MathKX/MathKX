// specs/088: expanding brackets. A box with the number in front at its side and the two terms over it; each cell is the number at
// the side times the term over it. The first cell is filled in on the second step and the last, `x`, on the last step. The service
// supplies every number; this only draws them. The box is described in words, so its layout and colour never carry the meaning alone.
import { translate, type Lang } from "../../i18n";
import { bracketsText, spokenBrackets, spokenNumber, spokenX, xText } from "./MathExpr";

export interface BracketBoxState {
  a?: number;
  b?: number;
  /** Negative when it is subtracted. */
  c?: number;
  /** The number before x without the brackets, from the second step. */
  first?: number;
  /** The number without x, only on the step that names the answer. */
  x?: number;
}

const SIDE = 60;
const TOP = 34;
const CELL = 104;
const HIGH = 56;

/** A number without x as a term, with its sign, +12 or −12, as a learner may type it. */
export const term = (n: number) => `${n < 0 ? "−" : "+"}${Math.abs(n)}`;

/** The box: a number at the side, a term over each cell, and in the cell the two multiplied; a cell filled in last is marked. Also for specs/089. */
export function BracketGrid({ side, columns, label }: { side: string; columns: { key: string; over: string | undefined; cell: string | undefined; fresh: boolean }[]; label: string }) {
  return (
    <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${SIDE + 2 * CELL + 2} ${TOP + HIGH + 2}`} role="img" aria-label={label} data-testid="bracket-box-figure">
      <text className="mkx-distance__km" x={SIDE - 12} y={TOP + HIGH / 2 + 6} textAnchor="end" data-testid="bracket-box-side">
        {`${side} ·`}
      </text>
      {columns.map(({ key, over, cell, fresh }, i) => (
        <g key={key}>
          {over === undefined ? null : (
            <text className="mkx-distance__km" x={SIDE + (i + 0.5) * CELL} y={TOP - 11} textAnchor="middle" data-testid="bracket-box-over">
              {over}
            </text>
          )}
          <rect className={cell !== undefined && fresh ? "mkx-distance__part" : "mkx-travel__road"} x={SIDE + i * CELL} y={TOP} width={CELL} height={HIGH} />
          {cell === undefined ? null : (
            <text className="mkx-distance__km" x={SIDE + (i + 0.5) * CELL} y={TOP + HIGH / 2 + 6} textAnchor="middle" data-testid="bracket-box-cell">
              {cell}
            </text>
          )}
        </g>
      ))}
    </svg>
  );
}

/** One step of the working; before the first step, the question's own numbers. */
export function BracketBoxStep({ a: askedA, b: askedB, c: askedC, state, lang }: { a: number; b: number; c: number; state: BracketBoxState | undefined; lang: Lang }) {
  const { a = askedA, b = askedB, c = askedC, first, x } = state ?? {};
  const columns = [
    { key: "first", over: xText(b), cell: first === undefined ? undefined : xText(first), fresh: x === undefined },
    { key: "last", over: term(c), cell: x === undefined ? undefined : term(x), fresh: true },
  ];
  const label = [
    translate(lang, "a11y.bracketBox", { a: spokenNumber(lang, a), t: spokenX(lang, b), c: spokenNumber(lang, c) }),
    ...(first === undefined ? [] : [translate(lang, "a11y.bracketCell", { t: spokenX(lang, b), n: spokenX(lang, first) })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.bracketCell", { t: spokenNumber(lang, c), n: spokenNumber(lang, x) })]),
  ].join(" ");
  return (
    <div className="mkx-distance-step" data-testid="bracket-box-step">
      <BracketGrid side={`${a < 0 ? "−" : ""}${Math.abs(a)}`} columns={columns} label={label} />
      {x === undefined || first === undefined ? null : (
        <ul className="mkx-cuboid__lines">
          <li className="mkx-cuboid__working" data-testid="bracket-box-solved">
            {/* The brackets and minus signs are also said in words, and on a narrow screen the working breaks before the equals sign only. */}
            <span aria-hidden="true">
              <span className="mkx-cuboid__total">{bracketsText(a, b, c)}</span> <span className="mkx-cuboid__total">{`= ${xText(first)} ${x < 0 ? "−" : "+"} ${Math.abs(x)}`}</span>
            </span>
            <span className="mkx-visually-hidden">{translate(lang, x < 0 ? "a11y.bracketSolvedMinus" : "a11y.bracketSolvedPlus", { e: spokenBrackets(lang, a, b, c), t: spokenX(lang, first), v: Math.abs(x) })}</span>
          </li>
        </ul>
      )}
    </div>
  );
}

// specs/092: two equations with two unknowns, one under the other with x, y, the equals sign, and the totals in columns. The help
// first says whether to add or subtract them; then y is crossed out and what is left stands under a line; and the last step gives
// `x`. The service supplies every number; this only draws them. The figure is described in words.
import { translate, type Lang } from "../../i18n";
import { UNKNOWN, spokenPair, spokenX, xText } from "./MathExpr";

export interface EquationPairState {
  /** Whether to add the equations, or subtract the second from the first. */
  combine?: "add" | "subtract";
  /** How many x are left when y is gone, and what they come to. */
  count?: number;
  amount?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const ROW = 34;
const BASE = 24;
/** Where each column ends or starts. */
const AT = { sign: 4, x: 84, y: 98, equals: 158, total: 228 };

/** One step of the working; before the first step, the two equations. */
export function EquationPairStep({ a, b, c, d, state, lang }: { a: number; b: number; c: number; d: number; state: EquationPairState | undefined; lang: Lang }) {
  const { combine, count, amount, x } = state ?? {};
  const gone = count !== undefined && amount !== undefined;
  const rows = [
    { key: "first", x: xText(a), y: "+ y", total: c },
    { key: "second", x: xText(Math.abs(b)), y: b < 0 ? "− y" : "+ y", total: d },
    ...(gone ? [{ key: "together", x: xText(count), y: undefined, total: amount }] : []),
  ];
  const label = [
    translate(lang, "a11y.pairColumns", { p: spokenPair(lang, a, 1, c), q: spokenPair(lang, Math.abs(b), b, d) }),
    ...(combine === undefined ? [] : [translate(lang, combine === "add" ? "a11y.pairAdd" : "a11y.pairSubtract")]),
    ...(gone ? [translate(lang, "a11y.pairGone", { t: spokenX(lang, count), n: amount })] : []),
  ].join(" ");
  return (
    <div className="mkx-distance-step" data-testid="equation-pair-step">
      <svg className="mkx-shape mkx-pair" viewBox={`0 0 236 ${rows.length * ROW + 4}`} role="img" aria-label={label} data-testid="equation-pair-figure">
        {rows.map((row, i) => {
          const base = i * ROW + BASE + (i === 2 ? 4 : 0);
          return (
            <g key={row.key} data-testid="equation-pair-row" data-row={row.key}>
              {i === 1 && combine !== undefined ? (
                <text className="mkx-distance__km" x={AT.sign} y={base} data-testid="equation-pair-sign">
                  {combine === "add" ? "+" : "−"}
                </text>
              ) : null}
              <text className="mkx-distance__km" x={AT.x} y={base} textAnchor="end">
                {row.x}
              </text>
              {row.y === undefined ? null : (
                <text className="mkx-distance__km" x={AT.y} y={base}>
                  {row.y}
                </text>
              )}
              {gone && row.y !== undefined ? <line className="mkx-power-rule__crossed" x1={AT.y - 4} y1={base + 2} x2={AT.y + 38} y2={base - 14} data-testid="equation-pair-crossed" /> : null}
              <text className="mkx-distance__km" x={AT.equals} y={base}>
                =
              </text>
              <text className="mkx-distance__km" x={AT.total} y={base} textAnchor="end">
                {row.total}
              </text>
            </g>
          );
        })}
        {gone ? <line className="mkx-distance__bracket" x1={0} y1={2 * ROW + 2} x2={234} y2={2 * ROW + 2} /> : null}
      </svg>
      {x === undefined ? null : (
        <ul className="mkx-cuboid__lines">
          <li className="mkx-cuboid__working mkx-cuboid__total" data-testid="equation-pair-solved">
            {`${UNKNOWN} = ${x}`}
          </li>
        </ul>
      )}
    </div>
  );
}

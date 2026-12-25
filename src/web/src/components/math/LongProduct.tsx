// specs/100: multiplying two two-digit numbers. The rectangle of specs/096 split both ways: the tens and the ones of the first number
// along the top, those of the second down the side. The upper two parts are filled in on one step, the lower two on the next, and on
// the last the four are added. The service supplies the lengths of the parts and every product; this only draws them. The rectangle is not to scale, and is
// described in words.
import { translate, type Lang } from "../../i18n";

type Pair = readonly [number, number];

export interface LongProductState {
  /** The tens and the ones of the first number, and of the second; absent before the first step. */
  across?: Pair;
  down?: Pair;
  /** What the tens of the second number make with each part of the first, and then its ones. */
  upper?: Pair;
  lower?: Pair;
  /** Only on the step that names the answer. */
  x?: number;
}

const SIDE = 44;
const TOP = 28;
/** The tens are the longer part, and the higher one. */
const LONG = [150, 80] as const;
const HIGH = [78, 48] as const;

/** One step of the working; before the first step, the rectangle in one piece. */
export function LongProductStep({ a, b, state, lang }: { a: number; b: number; state: LongProductState | undefined; lang: Lang }) {
  const { across, down, upper, lower, x } = state ?? {};
  if (across === undefined || down === undefined) return <WholeRectangle a={a} b={b} lang={lang} />;
  const [[m, n], [k, l]] = [across, down];
  const rows = [
    { top: TOP, high: HIGH[0], by: k, inside: upper },
    { top: TOP + HIGH[0], high: HIGH[1], by: l, inside: lower },
  ];
  const parts = rows.flatMap(({ top, high, by, inside }) => [
    { left: SIDE, wide: LONG[0], over: m, top, high, by, inside: inside?.[0] },
    { left: SIDE + LONG[0], wide: LONG[1], over: n, top, high, by, inside: inside?.[1] },
  ]);
  const known = parts.filter((part) => part.inside !== undefined);
  const label = [translate(lang, "a11y.fourParts", { m, n, k, l }), ...known.map(({ over, by, inside = 0 }) => translate(lang, "a11y.fourPart", { m: over, k: by, p: inside }))].join(" ");
  return (
    <div className="mkx-distance-step" data-testid="long-product-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${SIDE + LONG[0] + LONG[1] + 2} ${TOP + HIGH[0] + HIGH[1] + 2}`} role="img" aria-label={label} data-testid="long-product-figure">
        <text className="mkx-distance__km" x={SIDE + LONG[0] / 2} y={TOP - 9} textAnchor="middle">
          {m}
        </text>
        <text className="mkx-distance__km" x={SIDE + LONG[0] + LONG[1] / 2} y={TOP - 9} textAnchor="middle">
          {n}
        </text>
        {rows.map(({ top, high, by }) => (
          <text key={top} className="mkx-distance__km" x={SIDE - 8} y={top + high / 2 + 6} textAnchor="end">
            {by}
          </text>
        ))}
        {parts.map(({ left, wide, top, high, inside }) => (
          <g key={`${left} ${top}`}>
            <rect className={inside === undefined ? "mkx-travel__road" : "mkx-distance__part"} x={left} y={top} width={wide} height={high} />
            {inside === undefined ? null : (
              <text className="mkx-distance__km" x={left + wide / 2} y={top + high / 2 + 6} textAnchor="middle" data-testid="grid-part">
                {inside}
              </text>
            )}
          </g>
        ))}
      </svg>
      {known.length === 0 ? null : (
        <ul className="mkx-cuboid__lines">
          {known.map(({ over, by, inside }) => (
            <li key={`${over} ${by}`} className="mkx-cuboid__working">
              {`${over} · ${by} = ${inside}`}
            </li>
          ))}
          {x === undefined ? null : (
            <li className="mkx-cuboid__working" data-testid="four-parts-sum">
              {/* On a narrow screen the sum breaks between its terms, and the answer stays with its equals sign. */}
              {known.map(({ inside }) => inside).join(" + ")} <span className="mkx-cuboid__total">{`= ${x}`}</span>
            </li>
          )}
        </ul>
      )}
    </div>
  );
}

/** The rectangle with the two numbers of the question on its sides. */
function WholeRectangle({ a, b, lang }: { a: number; b: number; lang: Lang }) {
  const [wide, high] = [LONG[0] + LONG[1], HIGH[0] + HIGH[1]];
  return (
    <div className="mkx-distance-step" data-testid="long-product-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${SIDE + wide + 2} ${TOP + high + 2}`} role="img" aria-label={translate(lang, "a11y.wholeRectangle", { a, b })} data-testid="long-product-figure">
        <text className="mkx-distance__km" x={SIDE + wide / 2} y={TOP - 9} textAnchor="middle">
          {a}
        </text>
        <text className="mkx-distance__km" x={SIDE - 8} y={TOP + high / 2 + 6} textAnchor="end">
          {b}
        </text>
        <rect className="mkx-travel__road" x={SIDE} y={TOP} width={wide} height={high} />
      </svg>
    </div>
  );
}

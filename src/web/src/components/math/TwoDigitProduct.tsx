// specs/096: multiplying two-digit numbers. A rectangle as long as the two-digit number and as high as the other, split where the
// tens end. Each part is filled in on its own step, and on the last step the two are added. The service supplies every product; this
// only draws them. The rectangle is not to scale, and is described in words.
import { translate, type Lang } from "../../i18n";

export interface TwoDigitProductState {
  /** What the tens come to, and then the ones. */
  tens?: number;
  ones?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const SIDE = 34;
const TOP = 28;
const HIGH = 72;
/** The tens are the longer part. */
const LONG = [150, 80] as const;

/** One step of the working; before the first step, the rectangle split in two. */
export function TwoDigitProductStep({ a, b, state, lang }: { a: number; b: number; state: TwoDigitProductState | undefined; lang: Lang }) {
  const { tens, ones, x } = state ?? {};
  const [m, n] = [a - (a % 10), a % 10];
  const label = [
    translate(lang, "a11y.splitRectangle", { b, m, n }),
    ...(tens === undefined ? [] : [translate(lang, "a11y.splitTens", { m, t: tens })]),
    ...(ones === undefined ? [] : [translate(lang, "a11y.splitOnes", { n, e: ones })]),
  ].join(" ");
  const parts = [
    { left: SIDE, wide: LONG[0], over: m, inside: tens },
    { left: SIDE + LONG[0], wide: LONG[1], over: n, inside: ones },
  ];
  const lines = [
    ...(tens === undefined ? [] : [`${m} · ${b} = ${tens}`]),
    ...(ones === undefined ? [] : [`${n} · ${b} = ${ones}`]),
    ...(x === undefined ? [] : [`${tens} + ${ones} = ${x}`]),
  ];
  return (
    <div className="mkx-distance-step" data-testid="two-digit-product-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${SIDE + LONG[0] + LONG[1] + 2} ${TOP + HIGH + 2}`} role="img" aria-label={label} data-testid="two-digit-product-figure">
        <text className="mkx-distance__km" x={SIDE - 12} y={TOP + HIGH / 2 + 6} textAnchor="end">
          {b}
        </text>
        {parts.map(({ left, wide, over, inside }) => (
          <g key={left}>
            <text className="mkx-distance__km" x={left + wide / 2} y={TOP - 9} textAnchor="middle">
              {over}
            </text>
            <rect className={inside === undefined ? "mkx-travel__road" : "mkx-distance__part"} x={left} y={TOP} width={wide} height={HIGH} />
            {inside === undefined ? null : (
              <text className="mkx-distance__km" x={left + wide / 2} y={TOP + HIGH / 2 + 6} textAnchor="middle" data-testid="split-part">
                {inside}
              </text>
            )}
          </g>
        ))}
      </svg>
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines">
          {lines.map((line, i) => (
            <li key={line} className={`mkx-cuboid__working${i === 2 ? " mkx-cuboid__total" : ""}`}>
              {line}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

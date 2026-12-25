// specs/098: dividing larger numbers. The rectangle of specs/096 the other way: its height and what its two parts hold are known, and
// the steps find how long each part is. On the last step the two lengths are added. The service supplies every number; this only draws
// them. The rectangle is not to scale, and is described in words.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface TwoDigitQuotientState {
  /** What the two parts hold. */
  large?: number;
  small?: number;
  /** How long each part is, found on the second and third steps. */
  tens?: number;
  ones?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const SIDE = 34;
const TOP = 28;
const HIGH = 72;
/** The first part is the longer one. */
const LONG = [150, 80] as const;

/** One step of the working; before the first step, the rectangle split in two. */
export function TwoDigitQuotientStep({ b, state, lang }: { a: number; b: number; state: TwoDigitQuotientState | undefined; lang: Lang }) {
  const { large, small, tens, ones, x } = state ?? {};
  const label = [
    large === undefined || small === undefined ? translate(lang, "a11y.quotientBlank", { b }) : translate(lang, "a11y.quotientParts", { b, m: large, n: small }),
    ...(large === undefined || tens === undefined ? [] : [translate(lang, "a11y.quotientPart", { m: large, t: tens })]),
    ...(small === undefined || ones === undefined ? [] : [translate(lang, "a11y.quotientPart", { m: small, t: ones })]),
  ].join(" ");
  const parts = [
    { left: SIDE, wide: LONG[0], holds: large, long: tens },
    { left: SIDE + LONG[0], wide: LONG[1], holds: small, long: ones },
  ];
  const sign = `\u00a0${divisionSign(lang)}\u00a0`;
  const lines = [
    ...(tens === undefined ? [] : [`${large}${sign}${b} = ${tens}`]),
    ...(ones === undefined ? [] : [`${small}${sign}${b} = ${ones}`]),
    ...(x === undefined ? [] : [`${tens} + ${ones} = ${x}`]),
  ];
  return (
    <div className="mkx-distance-step" data-testid="two-digit-quotient-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${SIDE + LONG[0] + LONG[1] + 2} ${TOP + HIGH + 2}`} role="img" aria-label={label} data-testid="two-digit-quotient-figure">
        <text className="mkx-distance__km" x={SIDE - 12} y={TOP + HIGH / 2 + 6} textAnchor="end">
          {b}
        </text>
        {parts.map(({ left, wide, holds, long }) => (
          <g key={left}>
            {long === undefined ? null : (
              <text className="mkx-distance__km" x={left + wide / 2} y={TOP - 9} textAnchor="middle" data-testid="split-length">
                {long}
              </text>
            )}
            <rect className={long === undefined ? "mkx-travel__road" : "mkx-distance__part"} x={left} y={TOP} width={wide} height={HIGH} />
            {holds === undefined ? null : (
              <text className="mkx-distance__km" x={left + wide / 2} y={TOP + HIGH / 2 + 6} textAnchor="middle" data-testid="split-part">
                {holds}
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

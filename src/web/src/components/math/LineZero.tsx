// specs/104: where a line crosses the x-axis. The two axes with the line through the constant on the y-axis, `b`, and a question mark
// where it crosses the x-axis, until the last step names it; and under it the equation as it is solved. The service supplies every
// number of the working; this only draws the line, with a scale of its own on each axis, and describes it in words.
import { formatNumber, translate, type Lang } from "../../i18n";
import { termsText, xText } from "./MathExpr";
import { divisionSign } from "./MultiplicationFigures";

export interface LineZeroState {
  a?: number;
  b?: number;
  /** What the term with x is, once the constant is moved. */
  right?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

/** How far one step along the x-axis is, and how far the constant is from 0 on the y-axis, whatever it is. */
const STEP = 14;
const HIGH = 70;
/** How far the line goes on past each axis. */
const PAST = 30;
const MIDDLE_X = 172;
const MIDDLE_Y = 122;

/** One step of the working; before the first step, the question's own line. */
export function LineZeroStep({ a, b, state, lang }: { a: number; b: number; state: LineZeroState | undefined; lang: Lang }) {
  const { right, x } = state ?? {};
  // Where the drawing puts the crossing; the number itself comes from the service, on the last step.
  const across = (-b / a) * STEP;
  const up = b < 0 ? HIGH : -HIGH; // down the screen for a negative constant
  const length = Math.hypot(across, up);
  const [dx, dy] = [(across / length) * PAST, (up / length) * PAST];
  const side = across < 0 ? -1 : 1;
  const label = [
    translate(lang, a < 0 ? "a11y.zeroFalls" : "a11y.zeroRises", { b }),
    x === undefined ? translate(lang, across < 0 ? "a11y.zeroLeft" : "a11y.zeroRight") : translate(lang, "a11y.zeroFound", { x }),
  ].join(" ");
  const lines = [
    ...(state?.a === undefined ? [] : [`${termsText(a, b)} = 0`]),
    ...(right === undefined ? [] : [`${xText(a)} = ${formatNumber(right)}`]),
    ...(right === undefined || x === undefined ? [] : [`x = ${formatNumber(right)}\u00a0${divisionSign(lang)}\u00a0${a < 0 ? `(${formatNumber(a)})` : a} = ${formatNumber(x)}`]),
  ];
  return (
    <div className="mkx-distance-step" data-testid="line-zero-step">
      <svg className="mkx-shape mkx-intercept" viewBox={`0 0 ${2 * MIDDLE_X + 16} ${2 * MIDDLE_Y}`} role="img" aria-label={label} data-testid="line-zero-figure">
        <path className="mkx-intercept__axis" d={`M 4 ${MIDDLE_Y} H ${2 * MIDDLE_X - 4} m -6 -4 l 6 4 l -6 4`} />
        <path className="mkx-intercept__axis" d={`M ${MIDDLE_X} ${2 * MIDDLE_Y - 4} V 20 m -4 6 l 4 -6 l 4 6`} />
        <text className="mkx-intercept__axis-name" x={2 * MIDDLE_X + 2} y={MIDDLE_Y + 5}>
          {"x"}
        </text>
        <text className="mkx-intercept__axis-name" x={MIDDLE_X} y={13} textAnchor="middle">
          {"y"}
        </text>
        <line className="mkx-intercept__line" x1={MIDDLE_X - dx} y1={MIDDLE_Y + up + dy} x2={MIDDLE_X + across + dx} y2={MIDDLE_Y - dy} data-testid="line-zero-line" />
        <circle className="mkx-intercept__point" cx={MIDDLE_X} cy={MIDDLE_Y + up} r={5} />
        {/* Each number stands on the side of its point where the line does not go; the zero also away from the y-axis, however near it is. */}
        <text className="mkx-intercept__name" x={MIDDLE_X - side * 10} y={MIDDLE_Y + up + (up < 0 ? 20 : -8)} textAnchor={side < 0 ? "start" : "end"} data-testid="line-zero-constant">
          {formatNumber(b)}
        </text>
        <circle className="mkx-intercept__crossing" cx={MIDDLE_X + across} cy={MIDDLE_Y} r={6} />
        <text className="mkx-intercept__value" x={MIDDLE_X + across + side * 4} y={MIDDLE_Y + (up < 0 ? -12 : 24)} textAnchor={side < 0 ? "end" : "start"} data-testid="line-zero-value">
          {x === undefined ? "?" : formatNumber(x)}
        </text>
      </svg>
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines">
          {lines.map((line, i) => (
            <li key={line} className={`mkx-cuboid__working${x !== undefined && i === lines.length - 1 ? " mkx-cuboid__total" : ""}`}>
              {line}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

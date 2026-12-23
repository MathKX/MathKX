// specs/076: the circumference of a circle. The question draws the circle with its diameter, or its radius, and the length in
// cm. The help finds the diameter from a radius, `diameter`; then straightens the circumference to a line under the circle,
// where three diameters, `three` cm, do not quite reach the end; and on its last step gives the circumference, `x`. The service
// supplies every number; this only draws them, always the same size, as the numbers say how large the circle is. The
// circumference is dashed both round the circle and along the line, and the figure is described in words, so its colour never
// carries the meaning alone.
import { Fragment } from "react";
import { localDecimal, translate, type Lang } from "../../i18n";

export interface CircleState {
  radius?: number;
  diameter?: number;
  /** Three diameters in cm, from the step that straightens the circumference. */
  three?: number;
  /** Only on the step that names the answer. */
  x?: string;
}

const R = 48;
const ACROSS = 2 * R;
const AROUND = Math.PI * ACROSS;
const EDGE = 5;
const MIDDLE = EDGE + R;
/** The straightened circumference, and the three diameters under it. */
const LINE = 2 * MIDDLE + 20;

/**
 * The circle with one length drawn in it; with `unrolled`, its circumference as a line under it, and three of those lengths. With
 * `around`, how long the circumference is, the line is there from the start with that length over it (specs/078).
 */
export function CircleFigure({ length, radius = false, unrolled = false, around, label }: { length: number | "?"; radius?: boolean; unrolled?: boolean; around?: string; label?: string }) {
  const straight = unrolled || around !== undefined;
  const wide = straight ? AROUND + 2 * EDGE : 2 * MIDDLE;
  const line = around === undefined ? LINE : LINE + 24;
  const x = wide / 2;
  const role = label === undefined ? { "aria-hidden": true as const } : { role: "img", "aria-label": label };
  return (
    <svg className={`mkx-shape ${straight ? "mkx-circle--unrolled" : "mkx-circle"}`} viewBox={`0 0 ${wide} ${unrolled ? line + 44 : straight ? line + 12 : 2 * MIDDLE}`} {...role} data-testid="circle-figure" data-values={`${radius ? "radius" : "diameter"} ${length}${unrolled ? " unrolled" : ""}`} data-around={around}>
      <circle className="mkx-shape__face" cx={x} cy={MIDDLE} r={R} />
      <circle className={straight ? "mkx-shape__edge--marked" : "mkx-shape__edge"} cx={x} cy={MIDDLE} r={R} fill="none" />
      <line className="mkx-circle__length" x1={radius ? x : x - R} y1={MIDDLE} x2={x + R} y2={MIDDLE} />
      <circle className="mkx-shape__dot" cx={x} cy={MIDDLE} r={3.5} />
      <text className="mkx-shape__length mkx-shape__length--inside" x={x} y={radius ? MIDDLE + 24 : MIDDLE - 9} textAnchor="middle" data-testid="circle-length">
        {`${length} cm`}
      </text>
      {straight ? (
        <g data-testid="circle-line">
          <path className="mkx-shape__edge--marked" d={`M ${EDGE} ${line} h ${AROUND}`} />
          {/* Where the circumference starts and ends, so what the diameters leave is plain to see. */}
          <path className="mkx-product__span" d={`M ${EDGE} ${line - 9} v 16 M ${EDGE + AROUND} ${line - 9} v 16`} />
          {around === undefined ? null : (
            <text className="mkx-shape__length" x={x} y={line - 12} textAnchor="middle" data-testid="circle-around">
              {around}
            </text>
          )}
          {(unrolled ? [0, 1, 2] : []).map((i) => (
            <Fragment key={i}>
              <path className="mkx-product__span" d={`M ${EDGE + i * ACROSS + 2} ${line + 8} v 7 h ${ACROSS - 4} v -7`} />
              <text className="mkx-shape__length" x={EDGE + (i + 0.5) * ACROSS} y={line + 38} textAnchor="middle" data-testid="circle-across">
                {`${length} cm`}
              </text>
            </Fragment>
          ))}
        </g>
      ) : null}
    </svg>
  );
}

/** One step of the working; before the first step, the question's own circle. */
export function CircleStep({ a, b, state, lang }: { a: number; b: number; state: CircleState | undefined; lang: Lang }) {
  const { radius = b === 2 ? a : undefined, diameter = b === 2 ? undefined : a, three, x } = state ?? {};
  const label = [
    ...(radius === undefined ? [] : [translate(lang, "a11y.circleRadius", { r: radius })]),
    ...(diameter === undefined ? [] : [translate(lang, radius === undefined ? "a11y.circleDiameter" : "a11y.circleAcross", { d: diameter })]),
    ...(three === undefined || diameter === undefined ? [] : [translate(lang, "a11y.circleLine", { d: diameter })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.circleSolved", { x })]),
  ].join(" ");
  return (
    <div className="mkx-circle-step" data-testid="circle-step">
      <CircleFigure length={diameter ?? a} radius={diameter === undefined} unrolled={three !== undefined} label={label} />
      {diameter === undefined || (radius === undefined && three === undefined) ? null : (
        <ul className="mkx-cuboid__lines" data-testid="circle-working">
          {radius === undefined ? null : <li className="mkx-cuboid__working">{`2 · ${radius} = ${diameter}`}</li>}
          {three === undefined ? null : <li className="mkx-cuboid__working">{`3 · ${diameter} = ${three}`}</li>}
          {x === undefined ? null : (
            <li className="mkx-cuboid__working" data-testid="circle-solved">
              {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
              <span className="mkx-cuboid__total">{`${localDecimal(lang, "3.14")} · ${diameter}`}</span> <span className="mkx-cuboid__total">{`= ${localDecimal(lang, x)}`}</span>
            </li>
          )}
        </ul>
      )}
    </div>
  );
}

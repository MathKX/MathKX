// specs/036: the area of a triangle. The triangle stands on its base on a centimetre grid, with its height dashed from
// the base straight up to its top corner. The help draws the rectangle around it, base times height, `rectangle`; then
// marks the two parts the height cuts the rectangle into, each half inside the triangle and half outside, `mark`; then
// halves the rectangle, the area `x`. The service supplies every number, the top corner's place `apex` included; this
// only draws them. The triangle is described in words, so the drawing never carries the meaning alone.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface TriangleAreaState {
  base?: number;
  height?: number;
  /** Where the top corner stands above the base, in centimetres from its left end. */
  apex?: number;
  /** The rectangle around the triangle, base times height. */
  rectangle?: number;
  /** The parts of the rectangle inside and outside the triangle marked. */
  mark?: "halves";
  /** Only on the step that names the answer. */
  x?: number;
}

/**
 * Where the question's own triangle has its top corner before the help has given it: a third of the way along, at
 * least one centimetre, as the service draws it (specs/036 FR-003). It places the corner and computes no mathematics.
 */
export const questionApex = (base: number) => Math.max(1, Math.floor(base / 3));

const WIDTH = 240;
const HEIGHT = 170;
/** Room beside the triangle for the widest side label, "10 cm", at the phone font size. */
const MARGIN = 76;

type Point = [number, number];

/** The triangle with base `g`, height `h`, and its top corner `apex` along; with `label` an image with that description, without it hidden. */
export function TriangleAreaFigure({
  g,
  h,
  apex,
  rectangle = false,
  halves = false,
  label,
}: {
  g: number;
  h: number;
  apex: number;
  rectangle?: boolean;
  halves?: boolean;
  label?: string | undefined;
}) {
  const unit = Math.min(WIDTH / g, HEIGHT / h, 40);
  // Centimetres, y up, to the drawing's units, y down.
  const at = ([x, y]: Point): Point => [x * unit, -y * unit];
  const points = (corners: Point[]) =>
    corners.map((p) => at(p).join(",")).join(" ");
  const range = (n: number) => Array.from({ length: n + 1 }, (_, i) => i);
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  const right = g * unit;
  const top = -h * unit;
  // A tall, narrow triangle is centred in the full width, so its labels are no larger than a wide one's.
  const span = Math.max(right, WIDTH);
  const left = -MARGIN - (span - right) / 2;
  const foot = at([apex, 0]);
  const corner = Math.min(10, unit / 2);
  return (
    <svg
      className="mkx-shape mkx-triangle-area"
      viewBox={`${left} ${top - 16} ${span + 2 * MARGIN} ${-top + 56}`}
      {...role}
      data-testid="triangle-area-figure"
      data-sides={`${g} ${h} ${apex}`}
    >
      {halves ? (
        <g data-testid="triangle-area-halves">
          <polygon
            className="mkx-triangle-area__outside"
            points={points([
              [0, 0],
              [apex, h],
              [0, h],
            ])}
          />
          <polygon
            className="mkx-triangle-area__outside"
            points={points([
              [g, 0],
              [g, h],
              [apex, h],
            ])}
          />
        </g>
      ) : null}
      <polygon
        className="mkx-triangle-area__inside"
        points={points([
          [0, 0],
          [g, 0],
          [apex, h],
        ])}
        data-testid="triangle-area-shape"
      />
      {/* The grid above the fills, so every square can be counted, and below the outlines (PR 117 review). */}
      <g className="mkx-triangle-area__grid">
        {range(g).map((i) => {
          const [x1, y1] = at([i, 0]);
          const [x2, y2] = at([i, h]);
          return <line key={`v${i}`} x1={x1} y1={y1} x2={x2} y2={y2} />;
        })}
        {range(h).map((j) => {
          const [x1, y1] = at([0, j]);
          const [x2, y2] = at([g, j]);
          return <line key={`h${j}`} x1={x1} y1={y1} x2={x2} y2={y2} />;
        })}
      </g>
      {rectangle ? (
        <polygon
          className="mkx-shape__split"
          points={points([
            [0, 0],
            [g, 0],
            [g, h],
            [0, h],
          ])}
          data-testid="triangle-area-rectangle"
        />
      ) : null}
      <line
        className="mkx-shape__split"
        x1={foot[0]}
        y1={foot[1]}
        x2={foot[0]}
        y2={top}
        data-testid="triangle-area-height"
      />
      <polyline
        className="mkx-triangle__right"
        fill="none"
        points={`${foot[0]},${foot[1] - corner} ${foot[0] + corner},${foot[1] - corner} ${foot[0] + corner},${foot[1]}`}
      />
      <polygon
        className="mkx-shape__edge"
        points={points([
          [0, 0],
          [g, 0],
          [apex, h],
        ])}
      />
      <text
        className="mkx-shape__length"
        x={right / 2}
        y={26}
        textAnchor="middle"
        data-testid="triangle-area-base"
      >
        {`${g} cm`}
      </text>
      <text
        className="mkx-shape__length"
        x={-10}
        y={top / 2}
        textAnchor="end"
        dominantBaseline="middle"
        data-testid="triangle-area-height-label"
      >
        {`${h} cm`}
      </text>
    </svg>
  );
}

export function describeTriangleArea(
  lang: Lang,
  g: number,
  h: number,
  state: TriangleAreaState,
) {
  return [
    translate(lang, "a11y.triangleArea", { g, h }),
    ...(state.rectangle === undefined
      ? []
      : [
          translate(lang, "a11y.triangleAreaRectangle", {
            g,
            h,
            r: state.rectangle,
          }),
        ]),
    ...(state.mark === "halves"
      ? [translate(lang, "a11y.triangleAreaHalves")]
      : []),
    ...(state.x === undefined
      ? []
      : [translate(lang, "a11y.triangleAreaSolved", { x: state.x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own triangle. */
export function TriangleAreaStep({
  a,
  b,
  state,
  lang,
}: {
  a: number;
  b: number;
  state: TriangleAreaState;
  lang: Lang;
}) {
  const g = state.base ?? a;
  const h = state.height ?? b;
  const apex = state.apex ?? questionApex(g);
  return (
    <div className="mkx-triangle-area-step" data-testid="triangle-area-step">
      <TriangleAreaFigure
        g={g}
        h={h}
        apex={apex}
        rectangle={state.rectangle !== undefined}
        halves={state.mark === "halves" && state.x === undefined}
        label={describeTriangleArea(lang, g, h, state)}
      />
      {state.rectangle !== undefined ? (
        <p className="mkx-cuboid__working" data-testid="triangle-area-working">
          {state.x === undefined ? (
            `${g} · ${h} = ${state.rectangle} cm²`
          ) : (
            <>
              {`${g} · ${h} ${divisionSign(lang)} 2`}{" "}
              <span className="mkx-cuboid__total">{`= ${state.x} cm²`}</span>
            </>
          )}
        </p>
      ) : null}
    </div>
  );
}

// specs/049: the area of a parallelogram. The parallelogram stands on its base on a centimetre grid, its top side moved
// `shift` centimetres to the right, with its height dashed from its top left corner straight down to the base. The help
// marks the triangle left of the height, `mark` "cut"; moves it to the right end, where the parallelogram becomes a
// rectangle as long as the base and as high as the height, `mark` "moved"; then multiplies, the area `x`. The service
// supplies every number, the shift included; this only draws them. The figure is described in words, so the drawing
// never carries the meaning alone.
import { translate, type Lang } from "../../i18n";

export interface ParallelogramAreaState {
  base?: number;
  height?: number;
  /** How far the top side stands to the right of the base, in centimetres. */
  shift?: number;
  /** The triangle left of the height marked, or moved to the right end. */
  mark?: "cut" | "moved";
  /** Only on the step that names the answer. */
  x?: number;
}

/**
 * How far the question's own parallelogram has its top side moved before the help has given it: a third of the base,
 * at least one centimetre, as the service draws it (specs/049 FR-003). It places the side and computes no mathematics.
 */
export const questionShift = (base: number) => Math.max(1, Math.floor(base / 3));

const WIDTH = 240;
const HEIGHT = 170;
/** Room beside the figure for the widest side label, "10 cm", at the phone font size. */
const MARGIN = 76;

type Point = [number, number];

/** The parallelogram with base `g`, height `h`, and its top side `shift` along; with `label` an image with that description, without it hidden. */
export function ParallelogramAreaFigure({
  g,
  h,
  shift,
  mark,
  label,
}: {
  g: number;
  h: number;
  shift: number;
  mark?: "cut" | "moved" | undefined;
  label?: string | undefined;
}) {
  const s = shift;
  const unit = Math.min(WIDTH / (g + s), HEIGHT / h, 40);
  // Centimetres, y up, to the drawing's units, y down.
  const at = ([x, y]: Point): Point => [x * unit, -y * unit];
  const points = (corners: Point[]) =>
    corners.map((p) => at(p).join(",")).join(" ");
  const range = (n: number) => Array.from({ length: n + 1 }, (_, i) => i);
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  const right = (g + s) * unit;
  const top = -h * unit;
  // A tall, narrow figure is centred in the full width, so its labels are no larger than a wide one's.
  const span = Math.max(right, WIDTH);
  const left = -MARGIN - (span - right) / 2;
  const foot = at([s, 0]);
  const corner = Math.min(10, unit / 2);
  const moved = mark === "moved";
  const triangle: Point[] = [
    [0, 0],
    [s, 0],
    [s, h],
  ];
  const shape: Point[] = moved
    ? [
        [s, 0],
        [g + s, 0],
        [g + s, h],
        [s, h],
      ]
    : [
        [0, 0],
        [g, 0],
        [g + s, h],
        [s, h],
      ];
  // The base's label stands under the base: the parallelogram's own, or the rectangle's once the triangle has moved.
  const baseFrom = moved ? s : 0;
  return (
    <svg
      className="mkx-shape mkx-parallelogram-area"
      viewBox={`${left} ${top - 16} ${span + 2 * MARGIN} ${-top + 56}`}
      {...role}
      data-testid="parallelogram-area-figure"
      data-sides={`${g} ${h} ${s}`}
    >
      <polygon
        className="mkx-parallelogram-area__inside"
        points={points(shape)}
        data-testid="parallelogram-area-shape"
      />
      {mark === "cut" ? (
        <polygon
          className="mkx-parallelogram-area__outside"
          points={points(triangle)}
          data-testid="parallelogram-area-cut"
        />
      ) : null}
      {moved ? (
        <polygon
          className="mkx-parallelogram-area__outside"
          points={points(triangle.map(([x, y]) => [x + g, y] as Point))}
          data-testid="parallelogram-area-moved"
        />
      ) : null}
      {/* The grid above the fills, so every square can be counted, and below the outlines. */}
      <g className="mkx-parallelogram-area__grid">
        {range(g + s).map((i) => {
          const [x1, y1] = at([i, 0]);
          const [x2, y2] = at([i, h]);
          return <line key={`v${i}`} x1={x1} y1={y1} x2={x2} y2={y2} />;
        })}
        {range(h).map((j) => {
          const [x1, y1] = at([0, j]);
          const [x2, y2] = at([g + s, j]);
          return <line key={`h${j}`} x1={x1} y1={y1} x2={x2} y2={y2} />;
        })}
      </g>
      {moved ? (
        <polygon
          className="mkx-shape__split"
          points={points(triangle)}
          fill="none"
          data-testid="parallelogram-area-left"
        />
      ) : null}
      {moved ? (
        // Where the moved triangle has landed, drawn as a line so the step does not rely on colour (PR 131 review).
        <line
          className="mkx-triangle__right"
          x1={at([g, 0])[0]}
          y1={0}
          x2={at([g + s, h])[0]}
          y2={top}
          data-testid="parallelogram-area-seam"
        />
      ) : null}
      <line
        className="mkx-shape__split"
        x1={foot[0]}
        y1={foot[1]}
        x2={foot[0]}
        y2={top}
        data-testid="parallelogram-area-height"
      />
      <polyline
        className="mkx-triangle__right"
        fill="none"
        points={`${foot[0]},${foot[1] - corner} ${foot[0] + corner},${foot[1] - corner} ${foot[0] + corner},${foot[1]}`}
      />
      <polygon className="mkx-shape__edge" points={points(shape)} />
      <text
        className="mkx-shape__length"
        x={(baseFrom + g / 2) * unit}
        y={26}
        textAnchor="middle"
        data-testid="parallelogram-area-base"
      >
        {`${g} cm`}
      </text>
      {/* The height's label stands beside the dashed height, not beside the slanted side it must not be read as (PR 131 review). */}
      <text
        className="mkx-shape__length mkx-shape__length--inside"
        x={foot[0] + 8}
        y={top / 2}
        textAnchor="start"
        dominantBaseline="middle"
        data-testid="parallelogram-area-height-label"
      >
        {`${h} cm`}
      </text>
    </svg>
  );
}

export function describeParallelogramArea(
  lang: Lang,
  g: number,
  h: number,
  state: ParallelogramAreaState,
) {
  return [
    translate(lang, "a11y.parallelogramArea", { g, h }),
    ...(state.mark === "cut" ? [translate(lang, "a11y.parallelogramAreaCut")] : []),
    ...(state.mark === "moved" ? [translate(lang, "a11y.parallelogramAreaMoved", { g, h })] : []),
    ...(state.x === undefined
      ? []
      : [translate(lang, "a11y.parallelogramAreaSolved", { x: state.x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own parallelogram. */
export function ParallelogramAreaStep({
  a,
  b,
  state,
  lang,
}: {
  a: number;
  b: number;
  state: ParallelogramAreaState;
  lang: Lang;
}) {
  const g = state.base ?? a;
  const h = state.height ?? b;
  const shift = state.shift ?? questionShift(g);
  return (
    <div className="mkx-parallelogram-area-step" data-testid="parallelogram-area-step">
      <ParallelogramAreaFigure
        g={g}
        h={h}
        shift={shift}
        mark={state.mark}
        label={describeParallelogramArea(lang, g, h, state)}
      />
      {state.x !== undefined ? (
        <p className="mkx-cuboid__working" data-testid="parallelogram-area-working">
          {`${g} · ${h}`}{" "}
          <span className="mkx-cuboid__total">{`= ${state.x} cm²`}</span>
        </p>
      ) : null}
    </div>
  );
}

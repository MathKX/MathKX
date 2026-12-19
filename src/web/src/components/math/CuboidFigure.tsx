// specs/034: the volume of a box. The box is drawn from the side and a little from above, with a cube for each cubic
// centimetre: the front shows its length and height, the top its length and width, and the right side its width and
// height. On the help's second step, the bottom layer is shaded; the working writes the cubes in a layer, `base`, then
// the layer times the height, the volume `x`. The service supplies every number; this only draws them. The box is
// described in words, so the drawing never carries the meaning alone.
import { translate, type Lang } from "../../i18n";

export interface CuboidState {
  length?: number;
  width?: number;
  height?: number;
  /** The cubes in the bottom layer. */
  base?: number;
  /** The bottom layer marked without its count, for a box one layer high, where that count is the answer. */
  layer?: boolean;
  /** Only on the step that names the answer. */
  x?: number;
}

/** How far one centimetre of width goes back, across and up, in centimetres of the front. */
const DEPTH: [number, number] = [0.45, 0.3];
const WIDTH = 220;
const HEIGHT = 170;
/** Room beside the box for the widest side label, "10 cm", at the phone font size (PR 115 review). */
const MARGIN = 76;

type Point = [number, number];

/** The box `a` long, `b` wide, and `c` high; with `label` an image with that description, without it hidden. */
export function CuboidFigure({
  a,
  b,
  c,
  layer = false,
  label,
}: {
  a: number;
  b: number;
  c: number;
  layer?: boolean;
  label?: string | undefined;
}) {
  const across = a + b * DEPTH[0];
  const up = c + b * DEPTH[1];
  const unit = Math.min(WIDTH / across, HEIGHT / up, 44);
  // Centimetres, y up, to the drawing's units, y down.
  const at = ([x, y]: Point, back = 0): Point => [
    (x + back * DEPTH[0]) * unit,
    -(y + back * DEPTH[1]) * unit,
  ];
  const line = (
    p: Point,
    q: Point,
    key: string,
    className = "mkx-cuboid__grid",
  ) => {
    const [x1, y1] = p;
    const [x2, y2] = q;
    return (
      <line key={key} className={className} x1={x1} y1={y1} x2={x2} y2={y2} />
    );
  };
  const polygon = (points: Point[], className: string, key?: string) => (
    <polygon
      key={key}
      className={className}
      points={points.map((p) => p.join(",")).join(" ")}
    />
  );
  const range = (n: number) => Array.from({ length: n + 1 }, (_, i) => i);
  const front = [at([0, 0]), at([a, 0]), at([a, c]), at([0, c])];
  const top = [at([0, c]), at([a, c]), at([a, c], b), at([0, c], b)];
  const side = [at([a, 0]), at([a, 0], b), at([a, c], b), at([a, c])];
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  const [right] = at([a, 0], b);
  const [, topY] = at([0, c], b);
  // A tall, narrow box is centred in the full width, so its labels are no larger than a wide box's.
  const span = Math.max(right, WIDTH);
  const left = -MARGIN - (span - right) / 2;
  return (
    <svg
      className="mkx-shape mkx-cuboid"
      viewBox={`${left} ${topY - 24} ${span + 2 * MARGIN} ${-topY + 64}`}
      {...role}
      data-testid="cuboid-figure"
      data-sides={`${a} ${b} ${c}`}
    >
      {polygon(front, "mkx-cuboid__front")}
      {polygon(top, "mkx-cuboid__top")}
      {polygon(side, "mkx-cuboid__side")}
      {layer ? (
        <g data-testid="cuboid-layer">
          {polygon(
            [at([0, 0]), at([a, 0]), at([a, 1]), at([0, 1])],
            "mkx-cuboid__layer",
          )}
          {polygon(
            [at([a, 0]), at([a, 0], b), at([a, 1], b), at([a, 1])],
            "mkx-cuboid__layer",
          )}
        </g>
      ) : null}
      {range(a).map((i) => line(at([i, 0]), at([i, c]), `fv${i}`))}
      {range(c).map((j) => line(at([0, j]), at([a, j]), `fh${j}`))}
      {range(b).map((k) => line(at([0, c], k), at([a, c], k), `tx${k}`))}
      {range(a).map((i) => line(at([i, c]), at([i, c], b), `td${i}`))}
      {range(b).map((k) => line(at([a, 0], k), at([a, c], k), `sv${k}`))}
      {range(c).map((j) => line(at([a, j]), at([a, j], b), `sd${j}`))}
      {polygon(
        [
          at([0, 0]),
          at([a, 0]),
          at([a, 0], b),
          at([a, c], b),
          at([0, c], b),
          at([0, c]),
        ],
        "mkx-shape__edge",
      )}
      {line(at([a, c]), at([a, 0]), "edge-front", "mkx-shape__edge")}
      {line(at([a, c]), at([0, c]), "edge-top", "mkx-shape__edge")}
      {line(at([a, c]), at([a, c], b), "edge-back", "mkx-shape__edge")}
      <text
        className="mkx-shape__length"
        x={at([a / 2, 0])[0]}
        y={at([a / 2, 0])[1] + 26}
        textAnchor="middle"
        data-testid="cuboid-length"
      >
        {`${a} cm`}
      </text>
      <text
        className="mkx-shape__length"
        x={-10}
        y={at([0, c / 2])[1]}
        textAnchor="end"
        dominantBaseline="middle"
        data-testid="cuboid-height"
      >
        {`${c} cm`}
      </text>
      <text
        className="mkx-shape__length"
        x={at([a, 0], b / 2)[0] + 10}
        y={at([a, 0], b / 2)[1] + 16}
        data-testid="cuboid-width"
      >
        {`${b} cm`}
      </text>
    </svg>
  );
}

export function describeCuboid(
  lang: Lang,
  a: number,
  b: number,
  c: number,
  base: number | undefined,
  x: number | undefined,
  layer = false,
) {
  return [
    translate(lang, "a11y.cuboid", { a, b, c }),
    ...(base !== undefined
      ? [translate(lang, "a11y.cuboidLayer", { base })]
      : layer
        ? [translate(lang, "a11y.cuboidLayerMarked")]
        : []),
    ...(x === undefined ? [] : [translate(lang, "a11y.cuboidSolved", { x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own box. */
export function CuboidStep({
  a,
  b,
  c,
  state,
  lang,
}: {
  a: number;
  b: number;
  c: number | undefined;
  state: CuboidState;
  lang: Lang;
}) {
  const length = state.length ?? a;
  const width = state.width ?? b;
  const height = state.height ?? c ?? 1;
  return (
    <div className="mkx-cuboid-step" data-testid="cuboid-step">
      <CuboidFigure
        a={length}
        b={width}
        c={height}
        layer={state.base !== undefined || state.layer === true}
        label={describeCuboid(
          lang,
          length,
          width,
          height,
          state.base,
          state.x,
          state.layer === true,
        )}
      />
      {state.x !== undefined && state.base !== undefined ? (
        <p
          className="mkx-cuboid__working"
          data-testid="cuboid-working"
        >{`${state.base} · ${height} = ${state.x} cm³`}</p>
      ) : state.base !== undefined ? (
        <p
          className="mkx-cuboid__working"
          data-testid="cuboid-working"
        >{`${length} · ${width} = ${state.base}`}</p>
      ) : null}
    </div>
  );
}

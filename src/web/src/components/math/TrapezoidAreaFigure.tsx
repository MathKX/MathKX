// specs/050: the area of a trapezoid. The trapezoid stands on its long parallel side, the bottom `a`, on a centimetre
// grid, with its short side, the top `b`, starting `shift` centimetres in and its height dashed from the top's left end
// straight down to the bottom. The help puts a copy turned upside down against its right side, so the two make a
// parallelogram whose base is the two parallel sides added, `sum`, `mark` "copy"; gives that parallelogram's area,
// `whole`; then halves it, the area `x`. The service supplies every number; this only draws them. The figure is
// described in words, so the drawing never carries the meaning alone.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface TrapezoidAreaState {
  bottom?: number;
  top?: number;
  height?: number;
  /** Where the top starts above the bottom, in centimetres from its left end. */
  shift?: number;
  /** The copy turned upside down beside the trapezoid. */
  mark?: "copy";
  /** The two parallel sides added, the parallelogram's base. */
  sum?: number;
  /** The parallelogram's area, both copies together. */
  whole?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const WIDTH = 240;
const HEIGHT = 170;
/** Room beside the figure for the widest label, "12 cm", at the phone font size. */
const MARGIN = 40;

type Point = [number, number];

/**
 * The trapezoid with bottom `a`, top `b`, and height `h`, its top starting `shift` in; with `copy`, the copy turned
 * upside down beside it; with `label` an image with that description, without it hidden. Where the question has not
 * been given its steps yet, the top stands in the middle, rounded down and at least 1 cm in, as the service draws it (specs/050 FR-003).
 */
export function TrapezoidAreaFigure({
  a,
  b,
  h,
  shift = Math.max(1, Math.floor((a - b) / 2)),
  copy = false,
  label,
}: {
  a: number;
  b: number;
  h: number;
  shift?: number;
  copy?: boolean;
  label?: string | undefined;
}) {
  const s = shift;
  // With the copy the parallelogram's top right corner stands where the top starts plus both parallel sides; the
  // question's own figure reaches only as far as its bottom.
  const span = copy ? s + a + b : a;
  const unit = Math.min(WIDTH / span, HEIGHT / h, 40);
  // Centimetres, y up, to the drawing's units, y down.
  const at = ([x, y]: Point): Point => [x * unit, -y * unit];
  const points = (corners: Point[]) =>
    corners.map((p) => at(p).join(",")).join(" ");
  const range = (n: number) => Array.from({ length: n + 1 }, (_, i) => i);
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  const right = span * unit;
  const top = -h * unit;
  const width = Math.max(right, WIDTH);
  const left = -MARGIN - (width - right) / 2;
  const foot = at([s, 0]);
  const corner = Math.min(10, unit / 2);
  const shape: Point[] = [
    [0, 0],
    [a, 0],
    [s + b, h],
    [s, h],
  ];
  // Turned half a turn about the middle of the right side, the copy has its short side at the bottom.
  const turned: Point[] = [
    [a + s + b, h],
    [s + b, h],
    [a, 0],
    [a + b, 0],
  ];
  return (
    <svg
      className="mkx-shape mkx-trapezoid-area"
      viewBox={`${left} ${top - 34} ${width + 2 * MARGIN} ${-top + 72}`}
      {...role}
      data-testid="trapezoid-area-figure"
      data-sides={`${a} ${b} ${h} ${s}`}
    >
      <polygon
        className="mkx-trapezoid-area__inside"
        points={points(shape)}
        data-testid="trapezoid-area-shape"
      />
      {copy ? (
        <polygon
          className="mkx-trapezoid-area__copy"
          points={points(turned)}
          data-testid="trapezoid-area-copy"
        />
      ) : null}
      {/* The grid above the fills, so every square can be counted, and below the outlines. */}
      <g className="mkx-trapezoid-area__grid">
        {range(span).map((i) => {
          const [x1, y1] = at([i, 0]);
          const [x2, y2] = at([i, h]);
          return <line key={`v${i}`} x1={x1} y1={y1} x2={x2} y2={y2} />;
        })}
        {range(h).map((j) => {
          const [x1, y1] = at([0, j]);
          const [x2, y2] = at([span, j]);
          return <line key={`h${j}`} x1={x1} y1={y1} x2={x2} y2={y2} />;
        })}
      </g>
      <line
        className="mkx-shape__split"
        x1={foot[0]}
        y1={foot[1]}
        x2={foot[0]}
        y2={top}
        data-testid="trapezoid-area-height"
      />
      <polyline
        className="mkx-triangle__right"
        fill="none"
        points={`${foot[0]},${foot[1] - corner} ${foot[0] + corner},${foot[1] - corner} ${foot[0] + corner},${foot[1]}`}
      />
      <polygon className="mkx-shape__edge" points={points(shape)} />
      {copy ? (
        // The copy's outline is dashed, so the two pieces are told apart without colour.
        <polygon
          className="mkx-shape__edge mkx-trapezoid-area__copy-edge"
          points={points(turned)}
        />
      ) : null}
      <text
        className="mkx-shape__length"
        x={(a / 2) * unit}
        y={26}
        textAnchor="middle"
        data-testid="trapezoid-area-bottom"
      >
        {`${a} cm`}
      </text>
      <text
        className="mkx-shape__length"
        x={(s + b / 2) * unit}
        y={top - 10}
        textAnchor="middle"
        data-testid="trapezoid-area-top"
      >
        {`${b} cm`}
      </text>
      {copy ? (
        <>
          <text
            className="mkx-shape__length"
            x={(a + b / 2) * unit}
            y={26}
            textAnchor="middle"
            data-testid="trapezoid-area-copy-bottom"
          >
            {`${b} cm`}
          </text>
        </>
      ) : null}
      {/* The height's label stands beside the dashed height, not beside a slanted side. */}
      <text
        className="mkx-shape__length mkx-shape__length--inside"
        x={foot[0] + 8}
        y={top / 2}
        textAnchor="start"
        dominantBaseline="middle"
        data-testid="trapezoid-area-height-label"
      >
        {`${h} cm`}
      </text>
    </svg>
  );
}

export function describeTrapezoidArea(
  lang: Lang,
  a: number,
  b: number,
  h: number,
  state: TrapezoidAreaState,
) {
  return [
    translate(lang, "a11y.trapezoidArea", { a, b, h }),
    ...(state.mark === "copy" && state.sum !== undefined
      ? [translate(lang, "a11y.trapezoidAreaCopy", { a, b, s: state.sum })]
      : []),
    ...(state.whole !== undefined && state.x === undefined
      ? [translate(lang, "a11y.trapezoidAreaWhole", { w: state.whole })]
      : []),
    ...(state.x === undefined
      ? []
      : [translate(lang, "a11y.trapezoidAreaSolved", { x: state.x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own trapezoid. */
export function TrapezoidAreaStep({
  a,
  b,
  c,
  state,
  lang,
}: {
  a: number;
  b: number;
  c: number;
  state: TrapezoidAreaState;
  lang: Lang;
}) {
  const bottom = state.bottom ?? a;
  const top = state.top ?? b;
  const h = state.height ?? c;
  return (
    <div className="mkx-trapezoid-area-step" data-testid="trapezoid-area-step">
      <TrapezoidAreaFigure
        a={bottom}
        b={top}
        h={h}
        {...(state.shift === undefined ? {} : { shift: state.shift })}
        copy={state.mark === "copy"}
        label={describeTrapezoidArea(lang, bottom, top, h, state)}
      />
      {state.sum !== undefined ? (
        <p className="mkx-cuboid__working" data-testid="trapezoid-area-working">
          {state.whole === undefined ? (
            `${bottom} + ${top} = ${state.sum} cm`
          ) : state.x === undefined ? (
            `${state.sum} · ${h} = ${state.whole} cm²`
          ) : (
            <>
              {`${state.whole} ${divisionSign(lang)} 2`}{" "}
              <span className="mkx-cuboid__total">{`= ${state.x} cm²`}</span>
            </>
          )}
        </p>
      ) : null}
    </div>
  );
}

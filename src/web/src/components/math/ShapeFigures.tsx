// The figures for area and perimeter (specs/018 FR-006): a rectangle on a grid, a sketch of a rectangle with its sides in
// cm, and an L-shape on a grid. The service supplies every number, also the sides and areas a step names; these only draw
// them. A marked side is thick and dashed and has its length beside it, rows are told apart by a dot as well as by colour,
// and the two parts of a cut figure by a pattern, so colour never carries the meaning alone.
import { useId } from "react";
import { translate, type Lang } from "../../i18n";

const range = (n: number) => Array.from({ length: n }, (_, i) => i);

const SQUARE = 28;
const PAD = 34;
/** The room the running totals take to the right of the rows: up to three digits. */
const TOTALS = 40;

type Role = { "aria-hidden": true } | { role: "img"; "aria-label": string };
const roleOf = (label: string | undefined): Role => (label === undefined ? { "aria-hidden": true } : { role: "img", "aria-label": label });

/** A length beside a side: below or above a side across, left or right of one up. Inside the figure it has a halo. */
function Length({ x, y, text, testid, inside = false }: { x: number; y: number; text: string; testid: string; inside?: boolean }) {
  return (
    <text
      className={`mkx-shape__length${inside ? " mkx-shape__length--inside" : ""}`}
      x={x}
      y={y}
      textAnchor="middle"
      dominantBaseline="middle"
      data-testid={testid}
    >
      {text}
    </text>
  );
}

export type RectangleMark = "none" | "sides" | "all" | "rows";

/**
 * A rectangle `width` squares across and `height` up. "sides" marks the bottom and the left side, "all" every side. With a
 * `frame`, the figure has room for a rectangle that many squares each way, and the rectangle stands in its bottom left
 * corner, so the squares keep their size and the controls below stay in place as it changes (specs/018 FR-007).
 */
export function GridRectangle({
  width,
  height,
  mark = "none",
  frame,
  totals,
  label,
}: {
  width: number;
  height: number;
  mark?: RectangleMark;
  frame?: number | undefined;
  /** The running totals beside the rows, from the top: a product's last step (specs/020 FR-006). */
  totals?: number[] | undefined;
  label?: string | undefined;
}) {
  const [w, h] = [width * SQUARE, height * SQUARE];
  const marked = mark === "sides" || mark === "all";
  const [across, up] = frame === undefined ? [w, h] : [frame * SQUARE, frame * SQUARE];
  const room = totals === undefined ? 0 : TOTALS;
  return (
    <svg
      className="mkx-shape"
      viewBox={`${-PAD} ${-PAD} ${across + 2 * PAD + room} ${up + 2 * PAD}`}
      {...roleOf(label)}
      data-testid="grid-rectangle"
      data-width={width}
      data-height={height}
      data-mark={mark}
    >
      <g transform={`translate(0 ${up - h})`}>
        {range(height).map((row) =>
          range(width).map((column) => (
            <rect
              key={`${row}-${column}`}
              className={`mkx-shape__square${mark === "rows" && row % 2 === 1 ? " mkx-shape__square--row" : ""}`}
              x={column * SQUARE}
              y={row * SQUARE}
              width={SQUARE}
              height={SQUARE}
            />
          )),
        )}
        <rect className="mkx-shape__edge" x={0} y={0} width={w} height={h} />
        {mark === "rows"
          ? range(height).map((row) => <circle key={row} className="mkx-shape__dot" cx={w + 14} cy={(row + 0.5) * SQUARE} r={5} data-testid="row-dot" />)
          : null}
        {totals?.map((total, row) => (
          <text key={row} className="mkx-shape__length" x={w + 28} y={(row + 0.5) * SQUARE} dominantBaseline="middle" data-testid="row-total">
            {total}
          </text>
        ))}
        {marked ? (
          <g className="mkx-shape__marked" data-testid="marked-sides">
            <path d={`M 0 0 V ${h} H ${w}`} />
            <Length x={w / 2} y={h + 18} text={`${width}`} testid="length-bottom" />
            <Length x={-18} y={h / 2} text={`${height}`} testid="length-left" />
          </g>
        ) : null}
        {mark === "all" ? (
          <g className="mkx-shape__marked">
            <path d={`M 0 0 H ${w} V ${h}`} />
            <Length x={w / 2} y={-16} text={`${width}`} testid="length-top" />
            <Length x={w + 18} y={h / 2} text={`${height}`} testid="length-right" />
          </g>
        ) : null}
      </g>
    </svg>
  );
}

const ACROSS = 240;
const UP = 150;

/**
 * A sketch of a rectangle: to scale when `toScale`, so squares of 1 cm² drawn in it are square (PR 99 review); otherwise
 * wider when it is wider, but never so thin that its lengths do not fit.
 */
function sketch(width: number, height: number, toScale: boolean) {
  if (toScale) {
    const scale = Math.min(ACROSS / width, UP / height);
    return { w: width * scale, h: height * scale };
  }
  const ratio = Math.min(2.5, Math.max(0.5, width / height));
  return ratio >= ACROSS / UP ? { w: ACROSS, h: ACROSS / ratio } : { w: UP * ratio, h: UP };
}

/**
 * A rectangle with its sides in cm: two lengths, or all four, and squares of 1 cm² inside when `squares`. An area question
 * draws it `toScale` in every step, so it keeps its shape when the squares appear.
 */
export function SideRectangle({
  width,
  height,
  labels = "two",
  squares = false,
  toScale = false,
  label,
}: {
  width: number;
  height: number;
  labels?: "two" | "four";
  squares?: boolean;
  toScale?: boolean;
  label?: string | undefined;
}) {
  const { w, h } = sketch(width, height, toScale);
  const cm = (n: number) => `${n} cm`;
  return (
    <svg
      className="mkx-shape mkx-shape--sketch"
      viewBox={`${-PAD - 30} ${-PAD} ${w + 2 * PAD + 60} ${h + 2 * PAD}`}
      {...roleOf(label)}
      data-testid="side-rectangle"
      data-width={width}
      data-height={height}
      data-labels={labels}
      data-to-scale={toScale}
    >
      <rect className="mkx-shape__face" x={0} y={0} width={w} height={h} />
      {squares ? (
        <g className="mkx-shape__lines" data-testid="unit-squares">
          {range(width - 1).map((i) => (
            <line key={`v${i}`} x1={((i + 1) * w) / width} y1={0} x2={((i + 1) * w) / width} y2={h} />
          ))}
          {range(height - 1).map((i) => (
            <line key={`h${i}`} x1={0} y1={((i + 1) * h) / height} x2={w} y2={((i + 1) * h) / height} />
          ))}
        </g>
      ) : null}
      <rect className="mkx-shape__edge" x={0} y={0} width={w} height={h} />
      <Length x={w / 2} y={h + 18} text={cm(width)} testid="length-bottom" />
      <Length x={-34} y={h / 2} text={cm(height)} testid="length-left" />
      {labels === "four" ? (
        <g className="mkx-shape__marked">
          <path d={`M 0 0 H ${w} V ${h}`} />
          <Length x={w / 2} y={-16} text={cm(width)} testid="length-top" />
          <Length x={w + 34} y={h / 2} text={cm(height)} testid="length-right" />
        </g>
      ) : null}
    </svg>
  );
}

export interface LShapeProps {
  width: number;
  height: number;
  cutWidth: number;
  cutHeight: number;
  mark?: "none" | "split" | "parts" | "sides" | undefined;
  /** The areas of the bottom and the top rectangle, once a step names them. */
  bottom?: number | undefined;
  top?: number | undefined;
  /** The six sides from the bottom left corner to the right, once a step names them. */
  sides?: number[] | undefined;
  label?: string | undefined;
}

/** An L-shape: a rectangle with a rectangle cut from its top right corner. */
export function LShape({ width, height, cutWidth, cutHeight, mark = "none", bottom, top, sides, label }: LShapeProps) {
  const pattern = useId();
  const [w, h, left, cut] = [width * SQUARE, height * SQUARE, (width - cutWidth) * SQUARE, cutHeight * SQUARE];
  const inTop = (row: number) => row < cutHeight;
  const split = mark !== "none" && mark !== "sides";
  // A small cut leaves no room for both of its lengths outside the figure, so the upright one goes inside (PR 99 review).
  const cramped = cutWidth <= 2 || cutHeight <= 2;
  const outline = `M 0 0 H ${left} V ${cut} H ${w} V ${h} H 0 Z`;
  return (
    <svg className="mkx-shape" viewBox={`${-PAD} ${-PAD} ${w + 2 * PAD} ${h + 2 * PAD}`} {...roleOf(label)} data-testid="l-shape" data-mark={mark}>
      <defs>
        <pattern id={pattern} width={8} height={8} patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
          <line className="mkx-shape__hatch" x1={0} y1={0} x2={0} y2={8} />
        </pattern>
      </defs>
      {range(height).map((row) =>
        range(inTop(row) ? width - cutWidth : width).map((column) => (
          <rect
            key={`${row}-${column}`}
            className={`mkx-shape__square${mark === "parts" ? (inTop(row) ? " mkx-shape__square--top" : " mkx-shape__square--bottom") : ""}`}
            x={column * SQUARE}
            y={row * SQUARE}
            width={SQUARE}
            height={SQUARE}
          />
        )),
      )}
      {mark === "parts" ? <rect x={0} y={0} width={left} height={cut} fill={`url(#${pattern})`} data-testid="top-part" /> : null}
      <path className={`mkx-shape__edge${mark === "sides" ? " mkx-shape__edge--marked" : ""}`} d={outline} />
      {split ? <path className="mkx-shape__split" d={`M 0 ${cut} H ${left}`} data-testid="split-line" /> : null}
      {mark === "parts" && bottom !== undefined && top !== undefined ? (
        <g className="mkx-shape__areas">
          <text x={w / 2} y={(cut + h) / 2} textAnchor="middle" dominantBaseline="middle" data-testid="area-bottom">
            {bottom}
          </text>
          <text x={left / 2} y={cut / 2} textAnchor="middle" dominantBaseline="middle" data-testid="area-top">
            {top}
          </text>
        </g>
      ) : null}
      {mark === "sides" && sides?.length === 6 ? (
        <g data-testid="l-sides">
          <Length x={w / 2} y={h + 18} text={`${sides[0]}`} testid="side-1" />
          <Length x={w + 18} y={(cut + h) / 2} text={`${sides[1]}`} testid="side-2" />
          <Length x={(left + w) / 2} y={cut - 16} text={`${sides[2]}`} testid="side-3" />
          <Length x={cramped ? left - 16 : left + 18} y={cut / 2} text={`${sides[3]}`} testid="side-4" inside={cramped} />
          <Length x={left / 2} y={-16} text={`${sides[4]}`} testid="side-5" />
          <Length x={-18} y={h / 2} text={`${sides[5]}`} testid="side-6" />
        </g>
      ) : null}
    </svg>
  );
}

/** A help, explanation, or lesson step on one of these figures, as the service delivers it. */
export interface ShapeState {
  width?: number;
  height?: number;
  cutWidth?: number;
  cutHeight?: number;
  mark?: RectangleMark | "split" | "parts";
  labels?: "two" | "four";
  squares?: boolean;
  bottom?: number;
  top?: number;
  sides?: number[];
  /** Only on the step that names the answer. */
  x?: number;
}

const REPRESENTATIONS: ReadonlySet<string> = new Set(["grid-rectangle", "side-rectangle", "grid-l-shape"]);
export const isShapeFigure = (representation: string | undefined) => representation !== undefined && REPRESENTATIONS.has(representation);

export const describeGridRectangle = (lang: Lang, width: number, height: number, mark: RectangleMark = "none") =>
  [
    translate(lang, "a11y.gridRectangle", { width, height }),
    ...(mark === "sides" ? [translate(lang, "a11y.rectangleSides", { width, height })] : []),
    ...(mark === "all" ? [translate(lang, "a11y.rectangleAll", { width, height })] : []),
    ...(mark === "rows" ? [translate(lang, "a11y.rectangleRows", { width, height })] : []),
  ].join(" ");

export const describeSideRectangle = (lang: Lang, width: number, height: number, labels: "two" | "four" = "two", squares = false) =>
  [
    translate(lang, "a11y.sideRectangle", { width, height }),
    ...(labels === "four" ? [translate(lang, "a11y.sideRectangleFour", { width, height })] : []),
    ...(squares ? [translate(lang, "a11y.sideRectangleSquares", { width, height })] : []),
  ].join(" ");

export function describeLShape(lang: Lang, { width, height, cutWidth, cutHeight, mark = "none", bottom, top, sides }: Omit<LShapeProps, "label">) {
  return [
    translate(lang, "a11y.lShape", { width, height, cutWidth, cutHeight }),
    ...(mark === "split" || mark === "parts" ? [translate(lang, "a11y.lShapeSplit")] : []),
    ...(mark === "parts" ? [translate(lang, "a11y.lShapeHatched")] : []),
    ...(mark === "parts" && bottom !== undefined && top !== undefined ? [translate(lang, "a11y.lShapeParts", { bottom, top })] : []),
    ...(mark === "sides" && sides?.length === 6 ? [translate(lang, "a11y.lShapeSides", Object.fromEntries(sides.map((s, i) => [`s${i + 1}`, s])))] : []),
  ].join(" ");
}

/** A figure question as a picture: the figure, without anything a step would name. */
export function ShapeQuestion({ form, a, b, c, d }: { form: string; a: number; b: number; c?: number | undefined; d?: number | undefined }) {
  if (form === "side-perimeter" || form === "side-area") return <SideRectangle width={a} height={b} toScale={form === "side-area"} />;
  if (form === "l-area" || form === "l-perimeter") return <LShape width={a} height={b} cutWidth={c ?? 1} cutHeight={d ?? 1} />;
  return <GridRectangle width={a} height={b} />;
}

/** One step of any of these representations. Before the first step it shows the question's own figure. */
export function ShapeStep({
  representation,
  a,
  b,
  c,
  d,
  state,
  lang,
  measure,
}: {
  representation: string;
  a: number;
  b: number;
  c?: number | undefined;
  d?: number | undefined;
  state: ShapeState;
  lang: Lang;
  measure: "perimeter" | "area";
}) {
  const width = state.width ?? a;
  const height = state.height ?? b;
  const named =
    state.x === undefined
      ? []
      : [
          translate(lang, measure === "perimeter" ? "a11y.shapePerimeter" : representation === "side-rectangle" ? "a11y.shapeAreaCm" : "a11y.shapeArea", {
            x: state.x,
          }),
        ];
  let figure;
  if (representation === "side-rectangle") {
    const labels = state.labels ?? "two";
    const squares = state.squares ?? false;
    figure = (
      <SideRectangle
        width={width}
        height={height}
        labels={labels}
        squares={squares}
        toScale={measure === "area"}
        label={[describeSideRectangle(lang, width, height, labels, squares), ...named].join(" ")}
      />
    );
  } else if (representation === "grid-l-shape") {
    const shape = {
      width,
      height,
      cutWidth: state.cutWidth ?? c ?? 1,
      cutHeight: state.cutHeight ?? d ?? 1,
      mark: (state.mark ?? "none") as LShapeProps["mark"],
      bottom: state.bottom,
      top: state.top,
      sides: state.sides,
    };
    figure = <LShape {...shape} label={[describeLShape(lang, shape), ...named].join(" ")} />;
  } else {
    const mark = (state.mark ?? "none") as RectangleMark;
    figure = <GridRectangle width={width} height={height} mark={mark} label={[describeGridRectangle(lang, width, height, mark), ...named].join(" ")} />;
  }
  return (
    <div className="mkx-fraction-step" data-testid="shape-step">
      {figure}
    </div>
  );
}

/** Which a form asks for, so a step can name it. */
export const measureOf = (form: string | undefined): "perimeter" | "area" =>
  form === "grid-area" || form === "side-area" || form === "l-area" ? "area" : "perimeter";

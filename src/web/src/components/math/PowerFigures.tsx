// The figures for powers, square roots, and Pythagoras (specs/019 FR-006): a square on a grid (the grid rectangle of
// specs/018), a power as its factors multiplied one at a time, and a right triangle with a square on each side. The
// service supplies every number, also each product and each square's area; these only draw them. A square's area is
// written in it, and the side a question asks for is marked "?", so colour never carries the meaning alone.
import { translate, type Lang } from "../../i18n";
import { GridRectangle, describeGridRectangle, type RectangleMark } from "./ShapeFigures";

type Role = { "aria-hidden": true } | { role: "img"; "aria-label": string };
const roleOf = (label: string | undefined): Role => (label === undefined ? { "aria-hidden": true } : { role: "img", "aria-label": label });

/** `a^b`, in MathML. */
export function Power({ a, b }: { a: number; b: number }) {
  return (
    <msup>
      <mn>{a}</mn>
      <mn>{b}</mn>
    </msup>
  );
}

const RAISED = "⁰¹²³⁴⁵⁶⁷⁸⁹";

/** `a^b` in text, with the exponent raised (specs/085), and its minus sign too (specs/086). */
export const powerText = (a: number, b: number) => `${a}${b < 0 ? "⁻" : ""}${[...String(Math.abs(b))].map((digit) => RAISED[Number(digit)]).join("")}`;

/** `a^b` and what is left to multiply: the product so far, then the factors not yet used (specs/019 FR-006). */
export function FactorRow({ base, exponent, factors }: { base: number; exponent: number; factors: number[] }) {
  return (
    <math display="block" className="mkx-factors" data-testid="factor-row" data-factors={factors.join(" ")}>
      <mrow>
        <Power a={base} b={exponent} />
        <mo>=</mo>
        {factors.map((f, i) => (
          <mrow key={i}>
            {i > 0 ? <mo>·</mo> : null}
            <mn>{f}</mn>
          </mrow>
        ))}
      </mrow>
    </math>
  );
}

export type TriangleMark = "none" | "squares" | "all";

export interface TriangleProps {
  /** The short side across the bottom, in cm. */
  across: number;
  /** The short side up, in cm, when it is known; a triangle without it is a sketch, so it does not show the answer. */
  up?: number | undefined;
  /** The hypotenuse, in cm, when the question gives it. */
  long?: number | undefined;
  /** The side the question asks for. */
  find: "long" | "up";
  mark?: TriangleMark;
  acrossSquare?: number | undefined;
  upSquare?: number | undefined;
  longSquare?: number | undefined;
  /** The side asked for, on the step that names it. */
  x?: number | undefined;
  /** Room for the squares on the sides, so a figure keeps its size from step to step. */
  room?: boolean;
  label?: string | undefined;
}

/** How tall a sketch is drawn beside its side across: the side up is the answer, so the sketch does not show it. */
const SKETCH = 0.75;
const SIZE = 300;
const PAD = 44;

/**
 * A right triangle with its right angle at the bottom left: `across` along the bottom, `up` up the left side, and the
 * hypotenuse between them. With `mark` "squares" or "all", the known sides, or all three, have a square on them with its
 * area written in it. A side's length is written along the side, just outside the triangle, so it sits at the edge of the
 * square on that side and clear of the area in its middle; a square too small for both has the length beyond it.
 */
export function RightTriangle({ across, up, long, find, mark = "none", acrossSquare, upSquare, longSquare, x, room = false, label }: TriangleProps) {
  const sketch = up === undefined;
  const [a, u] = [across, up ?? across * SKETCH];
  // Every point the figure may use, in cm: the triangle, and with room the squares below, left of, and beyond it.
  const [minX, maxX, minY, maxY] = room ? [-u, a + u, -u - a, a] : [0, a, -u, 0];
  const scale = SIZE / Math.max(maxX - minX, maxY - minY);
  const p = (px: number, py: number) => `${px * scale},${py * scale}`;
  const cm = (n: number | undefined) => (n === undefined ? "?" : `${n} cm`);
  const showsAcross = mark !== "none" && acrossSquare !== undefined;
  const showsUp = mark !== "none" && upSquare !== undefined;
  const showsLong = mark !== "none" && longSquare !== undefined;
  const lengths = { across: cm(across), up: find === "up" ? cm(x) : cm(up), long: find === "long" ? cm(x) : cm(long) };
  // The outward direction of the hypotenuse, from its midpoint, and the angle it falls at, for the label along it.
  const len = Math.hypot(a, u);
  const [ox, oy] = [u / len, -a / len];
  const slope = (Math.atan2(u, a) * 180) / Math.PI;
  // How far out a side's length is written: by the side, or beyond a square too small to hold it and its area.
  const out = (shown: boolean, side: number) => (shown && side * scale < ROOMY ? side * scale + OFFSET : OFFSET);
  const [outAcross, outUp, outLong] = [out(showsAcross, a), out(showsUp, u), out(showsLong, len)];
  const right = Math.min(a, u) * 0.18;
  return (
    <svg
      className="mkx-shape mkx-triangle"
      viewBox={`${minX * scale - PAD} ${minY * scale - PAD} ${(maxX - minX) * scale + 2 * PAD} ${(maxY - minY) * scale + 2 * PAD}`}
      {...roleOf(label)}
      data-testid="right-triangle"
      data-across={across}
      data-up={find === "long" ? (up ?? "") : ""}
      data-long={long ?? ""}
      data-find={find}
      data-mark={mark}
      data-sketch={sketch}
    >
      {showsAcross ? (
        <polygon
          className="mkx-triangle__square mkx-triangle__square--across"
          points={[p(0, 0), p(a, 0), p(a, a), p(0, a)].join(" ")}
          data-testid="square-across"
        />
      ) : null}
      {showsUp ? (
        <polygon
          className="mkx-triangle__square mkx-triangle__square--up"
          points={[p(0, 0), p(0, -u), p(-u, -u), p(-u, 0)].join(" ")}
          data-testid="square-up"
        />
      ) : null}
      {showsLong ? (
        <polygon
          className="mkx-triangle__square mkx-triangle__square--long"
          points={[p(a, 0), p(0, -u), p(u, -u - a), p(a + u, -a)].join(" ")}
          data-testid="square-long"
        />
      ) : null}
      <polygon className="mkx-shape__face" points={[p(0, 0), p(a, 0), p(0, -u)].join(" ")} />
      <path className="mkx-triangle__right" d={`M ${p(right, 0)} L ${p(right, -right)} L ${p(0, -right)}`} />
      <polygon className="mkx-shape__edge" points={[p(0, 0), p(a, 0), p(0, -u)].join(" ")} />
      <g className="mkx-shape__areas">
        {showsAcross ? <Area cx={(a / 2) * scale} cy={(a / 2) * scale} text={`${acrossSquare}`} testid="area-across" /> : null}
        {showsUp ? <Area cx={(-u / 2) * scale} cy={(-u / 2) * scale} text={`${upSquare}`} testid="area-up" /> : null}
        {showsLong ? <Area cx={((a + u) / 2) * scale} cy={((-u - a) / 2) * scale} text={`${longSquare}`} testid="area-long" /> : null}
      </g>
      <Side x={(a / 2) * scale} y={outAcross} angle={0} text={lengths.across} testid="side-across" />
      <Side x={-outUp} y={(-u / 2) * scale} angle={-90} text={lengths.up} testid="side-up" />
      <Side x={(a / 2) * scale + ox * outLong} y={(-u / 2) * scale + oy * outLong} angle={slope} text={lengths.long} testid="side-long" />
    </svg>
  );
}

function Area({ cx, cy, text, testid }: { cx: number; cy: number; text: string; testid: string }) {
  return (
    <text x={cx} y={cy} textAnchor="middle" dominantBaseline="middle" data-testid={testid}>
      {text}
    </text>
  );
}

/** How far a side's length is written from the side, in the figure's units. */
const OFFSET = 16;
/** The smallest square, in the figure's units, with room for a length at its edge and an area in its middle. */
const ROOMY = 72;

/** A side's length, turned to run along the side; a lone "?" stays upright. */
function Side({ x, y, angle, text, testid }: { x: number; y: number; angle: number; text: string; testid: string }) {
  return (
    <text
      className="mkx-shape__length mkx-shape__length--inside"
      x={x}
      y={y}
      transform={angle === 0 || text === "?" ? undefined : `rotate(${angle} ${x} ${y})`}
      textAnchor="middle"
      dominantBaseline="middle"
      data-testid={testid}
    >
      {text}
    </text>
  );
}

export function describeTriangle(
  lang: Lang,
  { across, up, long, find, mark = "none", acrossSquare, upSquare, longSquare, x }: Omit<TriangleProps, "label" | "room">,
) {
  const shows = (area: number | undefined) => mark !== "none" && area !== undefined;
  return [
    find === "long" ? translate(lang, "a11y.triangleLegs", { across, up: up ?? "" }) : translate(lang, "a11y.triangleLeg", { across, long: long ?? "" }),
    ...(shows(acrossSquare) ? [translate(lang, "a11y.squareAcross", { across, area: acrossSquare ?? "" })] : []),
    ...(shows(upSquare)
      ? [
          find === "long"
            ? translate(lang, "a11y.squareUp", { up: up ?? "", area: upSquare ?? "" })
            : translate(lang, "a11y.squareMissing", { area: upSquare ?? "" }),
        ]
      : []),
    ...(shows(longSquare)
      ? [
          find === "long"
            ? translate(lang, "a11y.squareHypotenuse", { area: longSquare ?? "" })
            : translate(lang, "a11y.squareLong", { long: long ?? "", area: longSquare ?? "" }),
        ]
      : []),
    ...(x === undefined ? [] : [translate(lang, "a11y.triangleSolved", { x })]),
  ].join(" ");
}

/** A triangle question as a picture: the two sides it gives, and "?" on the one it asks for. */
export function TriangleQuestion({ form, a, b }: { form: string; a: number; b: number }) {
  return form === "leg" ? <RightTriangle across={a} long={b} find="up" /> : <RightTriangle across={a} up={b} find="long" />;
}

const isTriangleForm = (form: string) => form === "hypotenuse" || form === "leg";

/** A help, explanation, or lesson step on one of these figures, as the service delivers it. */
export interface PowerState {
  width?: number;
  height?: number;
  mark?: RectangleMark | TriangleMark;
  base?: number;
  exponent?: number;
  factors?: number[];
  across?: number;
  up?: number;
  long?: number;
  find?: "long" | "up";
  acrossSquare?: number;
  upSquare?: number;
  longSquare?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const REPRESENTATIONS: ReadonlySet<string> = new Set(["grid-square", "repeated-factors", "right-triangle"]);
export const isPowerFigure = (representation: string | undefined) => representation !== undefined && REPRESENTATIONS.has(representation);

/**
 * A square on a grid, for its square number or its root. For a root the description does not count the rows before the
 * last step, as the step's sentence does not: the side is the answer (specs/019 FR-006).
 */
export function describeSquare(lang: Lang, form: string, a: number, side: number, mark: RectangleMark, x: number | undefined) {
  if (form === "square-root") {
    return [
      translate(lang, "a11y.squareGrid", { square: a }),
      ...(mark === "rows" ? [translate(lang, "a11y.squareRows")] : []),
      ...(x === undefined ? [] : [translate(lang, "a11y.squareSide", { x })]),
    ].join(" ");
  }
  return [describeGridRectangle(lang, side, side, mark), ...(x === undefined ? [] : [translate(lang, "a11y.shapeArea", { x })])].join(" ");
}

/** One step of any of these representations. Before the first step it shows the question's own figure. */
export function PowerStep({
  representation,
  form,
  a,
  b,
  state,
  lang,
}: {
  representation: string;
  form: string;
  a: number;
  b: number;
  state: PowerState;
  lang: Lang;
}) {
  let figure;
  if (Object.keys(state).length === 0 && representation !== "grid-square") {
    // Before the first step: the question itself, which the steps then work out (PR 100 review).
    figure = isTriangleForm(form) ? (
      <TriangleQuestion form={form} a={a} b={b} />
    ) : (
      <math display="block" className="mkx-factors" data-testid="power-question">
        <Power a={a} b={b} />
      </math>
    );
  } else if (Object.keys(state).length === 0 && form === "square-root") {
    figure = (
      <math display="block" className="mkx-factors" data-testid="power-question">
        <msqrt>
          <mn>{a}</mn>
        </msqrt>
      </math>
    );
  } else if (representation === "repeated-factors") {
    figure = <FactorRow base={state.base ?? a} exponent={state.exponent ?? b} factors={state.factors ?? [a]} />;
  } else if (representation === "right-triangle") {
    const triangle = {
      across: state.across ?? a,
      up: state.up,
      long: state.long,
      find: state.find ?? (form === "leg" ? "up" : "long"),
      mark: (state.mark ?? "none") as TriangleMark,
      acrossSquare: state.acrossSquare,
      upSquare: state.upSquare,
      longSquare: state.longSquare,
      x: state.x,
    } as const;
    figure = <RightTriangle {...triangle} room label={describeTriangle(lang, triangle)} />;
  } else {
    const side = state.width ?? a;
    const mark = (state.mark ?? "none") as RectangleMark;
    figure = (
      <>
        <GridRectangle width={side} height={state.height ?? side} mark={mark} label={describeSquare(lang, form, a, side, mark, state.x)} />
        {form === "square-root" && mark === "rows" ? (
          // The step asks the learner to count the rows; a screen reader counts these, one for each dot (PR 100 review).
          <ol className="mkx-visually-hidden" data-testid="row-list">
            {Array.from({ length: state.height ?? side }, (_, i) => (
              <li key={i}>{translate(lang, "a11y.squareRow", { n: i + 1 })}</li>
            ))}
          </ol>
        ) : null}
      </>
    );
  }
  return (
    <div className="mkx-fraction-step" data-testid="power-step">
      {figure}
    </div>
  );
}

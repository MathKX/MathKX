// specs/040: a side from the perimeter. A sketch of a rectangle, not to scale, with its perimeter above it and the
// side given on the top and the bottom; the other two sides say "?" until the last step. The help then marks one side
// of each length, the top and the right, as half the perimeter, and on its last step names the other side. The
// service supplies every number; this only draws them, and describes the sketch in words.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface PerimeterSideState {
  perimeter?: number;
  side?: number;
  /** Half the perimeter: one side of each length. */
  half?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const LEFT = 60;
const TOP = 48;
const WIDTH = 170;
const HIGH = 120;
const RIGHT = LEFT + WIDTH;
const BOTTOM = TOP + HIGH;

/** The sketch; with `label` an image with that description, without it hidden. */
export function PerimeterSideSketch({
  perimeter,
  side,
  half,
  x,
  label,
  lang,
}: {
  perimeter: number;
  side: number;
  half?: number | undefined;
  x?: number | undefined;
  label?: string | undefined;
  lang: Lang;
}) {
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  const other = x === undefined ? "?" : `${x} cm`;
  const marked = half !== undefined;
  return (
    <svg
      className="mkx-shape mkx-side"
      viewBox={`0 0 ${RIGHT + 60} ${BOTTOM + 30}`}
      {...role}
      data-testid="side-sketch"
      data-values={`${perimeter} ${side}`}
    >
      <text
        className="mkx-shape__length"
        x={(LEFT + RIGHT) / 2}
        y={14}
        textAnchor="middle"
        data-testid="side-perimeter"
      >
        {translate(lang, "a11y.sidePerimeterLabel", { a: perimeter })}
      </text>
      <rect
        className="mkx-side__shape"
        x={LEFT}
        y={TOP}
        width={WIDTH}
        height={HIGH}
      />
      {marked ? (
        <polyline
          className="mkx-side__half"
          points={`${LEFT},${TOP} ${RIGHT},${TOP} ${RIGHT},${BOTTOM}`}
          data-testid="side-half"
        />
      ) : null}
      <text
        className="mkx-shape__length"
        x={(LEFT + RIGHT) / 2}
        y={TOP - 8}
        textAnchor="middle"
      >{`${side} cm`}</text>
      <text
        className="mkx-shape__length"
        x={(LEFT + RIGHT) / 2}
        y={BOTTOM + 20}
        textAnchor="middle"
      >{`${side} cm`}</text>
      <text
        className="mkx-shape__length"
        x={LEFT - 8}
        y={(TOP + BOTTOM) / 2 + 5}
        textAnchor="end"
        data-testid="side-other"
      >
        {other}
      </text>
      <text
        className="mkx-shape__length"
        x={RIGHT + 8}
        y={(TOP + BOTTOM) / 2 + 5}
      >
        {other}
      </text>
    </svg>
  );
}

export function describePerimeterSide(
  lang: Lang,
  perimeter: number,
  side: number,
  half: number | undefined,
  x: number | undefined,
) {
  return [
    translate(
      lang,
      x === undefined ? "a11y.sideSketch" : "a11y.sideSketchSolved",
      {
        a: perimeter,
        b: side,
      },
    ),
    ...(half === undefined
      ? []
      : [translate(lang, "a11y.sideHalf", { h: half })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.sideSolved", { x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function PerimeterSideStep({
  a,
  b,
  state,
  lang,
}: {
  a: number;
  b: number;
  state: PerimeterSideState;
  lang: Lang;
}) {
  const perimeter = state.perimeter ?? a;
  const side = state.side ?? b;
  return (
    <div className="mkx-side-step" data-testid="side-step">
      <PerimeterSideSketch
        perimeter={perimeter}
        side={side}
        half={state.half}
        x={state.x}
        label={describePerimeterSide(
          lang,
          perimeter,
          side,
          state.half,
          state.x,
        )}
        lang={lang}
      />
      {state.half !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="side-working">
          <li className="mkx-cuboid__working">{`${perimeter} ${divisionSign(lang)} 2 = ${state.half}`}</li>
          {state.x !== undefined ? (
            <li className="mkx-cuboid__working">
              {`${state.half} − ${side}`}{" "}
              <span className="mkx-cuboid__total">{`= ${state.x} cm`}</span>
            </li>
          ) : null}
        </ul>
      ) : null}
    </div>
  );
}

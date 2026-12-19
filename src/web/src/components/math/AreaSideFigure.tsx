// specs/041: a side from the area. A rectangle with its area inside and the side given along the bottom; the other
// side says "?" and the rectangle is drawn dashed and not to scale until the last step. The help then lays one row of
// 1 cm² squares along the bottom, and on its last step fills the rectangle with that many rows, to scale, and names
// the other side. The service supplies every number; this only draws them, and describes them in words.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface AreaSideState {
  area?: number;
  side?: number;
  /** The squares in one row along the side given. */
  row?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const CELL = 20;
const LEFT = 50;
const TOP = 26;
/** Before the last step the height is a sketch: three and a half rows, so it never shows the answer. */
const SKETCH = 70;

/** The rectangle; with `label` an image with that description, without it hidden. */
export function AreaSideRectangle({
  area,
  side,
  row,
  x,
  label,
  lang,
}: {
  area: number;
  side: number;
  row?: number | undefined;
  x?: number | undefined;
  label?: string | undefined;
  lang: Lang;
}) {
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  const width = side * CELL;
  const high = x === undefined ? SKETCH : x * CELL;
  const right = LEFT + width;
  const bottom = TOP + high;
  const cells: { x: number; y: number }[] = [];
  const rows = x ?? (row === undefined ? 0 : 1);
  for (let r = 0; r < rows; r++)
    for (let c = 0; c < side; c++)
      cells.push({ x: LEFT + c * CELL, y: bottom - (r + 1) * CELL });
  return (
    <svg
      className="mkx-shape mkx-width"
      viewBox={`0 0 ${right + 60} ${bottom + 26}`}
      style={{ maxWidth: `${Math.max(12, (right + 60) / 16)}rem` }}
      {...role}
      data-testid="width-rectangle"
      data-values={`${area} ${side}`}
    >
      <text
        className="mkx-shape__length"
        x={(LEFT + right) / 2}
        y={TOP - 8}
        textAnchor="middle"
        data-testid="width-area"
      >
        {translate(lang, "a11y.widthAreaLabel", { a: area })}
      </text>
      {cells.map((cell, i) => (
        <rect
          key={i}
          className={
            i < side
              ? "mkx-width__cell mkx-width__cell--row"
              : "mkx-width__cell"
          }
          x={cell.x}
          y={cell.y}
          width={CELL}
          height={CELL}
          data-testid={i < side ? "width-row-cell" : "width-cell"}
        />
      ))}
      <rect
        className={
          x === undefined
            ? "mkx-width__shape mkx-width__shape--sketch"
            : "mkx-width__shape"
        }
        x={LEFT}
        y={TOP}
        width={width}
        height={high}
      />
      <text
        className="mkx-shape__length"
        x={(LEFT + right) / 2}
        y={bottom + 20}
        textAnchor="middle"
      >{`${side} cm`}</text>
      <text
        className="mkx-shape__length"
        x={right + 8}
        y={(TOP + bottom) / 2 + 5}
        data-testid="width-other"
      >
        {x === undefined ? "?" : `${x} cm`}
      </text>
    </svg>
  );
}

export function describeAreaSide(
  lang: Lang,
  area: number,
  side: number,
  row: number | undefined,
  x: number | undefined,
) {
  return [
    translate(
      lang,
      x === undefined ? "a11y.widthSketch" : "a11y.widthSolvedShape",
      {
        a: area,
        b: side,
      },
    ),
    ...(row === undefined
      ? []
      : [translate(lang, "a11y.widthRow", { b: row })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.widthSolved", { x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function AreaSideStep({
  a,
  b,
  state,
  lang,
}: {
  a: number;
  b: number;
  state: AreaSideState;
  lang: Lang;
}) {
  const area = state.area ?? a;
  const side = state.side ?? b;
  return (
    <div className="mkx-width-step" data-testid="width-step">
      <AreaSideRectangle
        area={area}
        side={side}
        row={state.row}
        x={state.x}
        label={describeAreaSide(lang, area, side, state.row, state.x)}
        lang={lang}
      />
      {state.x !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="width-working">
          <li className="mkx-cuboid__working">
            {`${area} ${divisionSign(lang)} ${side}`}{" "}
            <span className="mkx-cuboid__total">{`= ${state.x}`}</span>
          </li>
        </ul>
      ) : null}
    </div>
  );
}

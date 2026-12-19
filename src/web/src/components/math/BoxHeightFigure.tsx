// specs/042: the height of a box from its volume. The box is drawn as for its volume (specs/034), but with its height
// a dashed sketch labelled "?" until the last step; the help then shades the bottom layer and writes its cubes, and on
// its last step draws the box to its height, layer by layer, and names it. The volume is written above the box. The
// service supplies every number; this only draws them, and describes them in words.
import { translate, type Lang } from "../../i18n";
import { CuboidFigure } from "./CuboidFigure";
import { divisionSign } from "./MultiplicationFigures";

export interface BoxHeightState {
  volume?: number;
  length?: number;
  width?: number;
  /** The cubes in the bottom layer. */
  base?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

export function describeBoxHeight(
  lang: Lang,
  volume: number,
  length: number,
  width: number,
  base: number | undefined,
  x: number | undefined,
) {
  return [
    translate(
      lang,
      x === undefined ? "a11y.boxHeightSketch" : "a11y.boxHeightShape",
      { a: volume, b: length, c: width },
    ),
    ...(base === undefined
      ? []
      : [translate(lang, "a11y.boxHeightBase", { base })]),
    ...(x === undefined
      ? []
      : [translate(lang, "a11y.boxHeightSolved", { x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function BoxHeightStep({
  a,
  b,
  c,
  state,
  lang,
}: {
  a: number;
  b: number;
  c: number | undefined;
  state: BoxHeightState;
  lang: Lang;
}) {
  const volume = state.volume ?? a;
  const length = state.length ?? b;
  const width = state.width ?? c ?? 1;
  return (
    <div className="mkx-cuboid-step" data-testid="height-step">
      <p
        className="mkx-cuboid__working"
        aria-hidden="true"
        data-testid="height-volume"
      >
        {translate(lang, "a11y.boxHeightVolume", { a: volume })}
      </p>
      <CuboidFigure
        a={length}
        b={width}
        c={state.x ?? 1}
        unknownHeight={state.x === undefined}
        layer={state.base !== undefined}
        label={describeBoxHeight(
          lang,
          volume,
          length,
          width,
          state.base,
          state.x,
        )}
      />
      {state.base !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="height-working">
          <li className="mkx-cuboid__working">{`${length} · ${width} = ${state.base}`}</li>
          {state.x !== undefined ? (
            <li className="mkx-cuboid__working">
              {`${volume} ${divisionSign(lang)} ${state.base}`}{" "}
              <span className="mkx-cuboid__total">{`= ${state.x}`}</span>
            </li>
          ) : null}
        </ul>
      ) : null}
    </div>
  );
}

// specs/046: the whole from a part and its percent. A strip for all the pupils, 100 %, whose number is still unknown,
// with the part, `part` pupils and `percent` %, coloured from its left end; the help then cuts the strip into `bottom`
// equal parts, `top` of them coloured, and gives the pupils in one part, `each`; and on its last step all the pupils,
// `x`. The service supplies every number; this only draws them. The strip is described in words, so its colours never
// carry the meaning alone.
import { translate, type Lang } from "../../i18n";

export interface PercentWholeState {
  part?: number;
  percent?: number;
  /** The percent as a fraction in lowest terms: `top` of `bottom` equal parts. */
  top?: number;
  bottom?: number;
  /** The pupils in one part. */
  each?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const WIDTH = 300;
const SIDE = 4;
const TOP = 18;
const BAR = 30;
const HIGH = 40;
const BELOW = BAR + HIGH + 22;

/** The strip; with `label` an image with that description, without it hidden. */
export function PercentWholeStrip({
  part,
  percent,
  bottom,
  x,
  label,
  lang,
}: {
  part: number;
  percent: number;
  bottom?: number | undefined;
  x?: number | undefined;
  label?: string | undefined;
  lang: Lang;
}) {
  const right = SIDE + WIDTH;
  const split = SIDE + (WIDTH * percent) / 100;
  // The label under the coloured part starts at the strip's left end, where the part starts, so however wide it is in
  // either language it never runs out of the figure; a part past the middle gets it at the right end instead.
  const fromLeft = split <= SIDE + WIDTH / 2;
  const cuts =
    bottom === undefined
      ? []
      : Array.from({ length: bottom - 1 }, (_, i) => SIDE + (WIDTH * (i + 1)) / bottom);
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  return (
    <svg
      className="mkx-shape mkx-find-percent"
      viewBox={`0 0 ${WIDTH + 2 * SIDE} ${BELOW + 8}`}
      {...role}
      data-testid="percent-whole-strip"
      data-values={`${part} ${percent}`}
    >
      <text
        className="mkx-shape__length"
        x={(SIDE + right) / 2}
        y={TOP}
        textAnchor="middle"
        data-testid="percent-whole-all"
      >
        {x === undefined
          ? translate(lang, "a11y.percentWholeUnknown")
          : translate(lang, "a11y.percentWholeAll", { x })}
      </text>
      <rect
        className="mkx-find-percent__rest"
        x={SIDE}
        y={BAR}
        width={WIDTH}
        height={HIGH}
      />
      <rect
        className="mkx-find-percent__part"
        x={SIDE}
        y={BAR}
        width={split - SIDE}
        height={HIGH}
        data-testid="percent-whole-part"
      />
      {cuts.map((at) => (
        <line
          key={at}
          className="mkx-find-percent__cut"
          x1={at}
          y1={BAR}
          x2={at}
          y2={BAR + HIGH}
          data-testid="percent-whole-cut"
        />
      ))}
      <text
        className="mkx-shape__length"
        x={fromLeft ? SIDE : right}
        y={BELOW}
        textAnchor={fromLeft ? "start" : "end"}
        data-testid="percent-whole-count"
      >
        {translate(lang, "a11y.percentWholePart", { a: part, b: percent })}
      </text>
    </svg>
  );
}

export function describePercentWhole(
  lang: Lang,
  part: number,
  percent: number,
  top: number | undefined,
  bottom: number | undefined,
  each: number | undefined,
  x: number | undefined,
) {
  return [
    translate(lang, "a11y.percentWholeBar", { a: part, b: percent }),
    ...(top === undefined || bottom === undefined || each === undefined
      ? []
      : [translate(lang, "a11y.percentWholeParts", { p: top, q: bottom, e: each })]),
    ...(x === undefined || bottom === undefined
      ? []
      : [translate(lang, "a11y.percentWholeSolved", { q: bottom, x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function PercentWholeStep({
  a,
  b,
  state,
  lang,
}: {
  a: number;
  b: number;
  state: PercentWholeState;
  lang: Lang;
}) {
  const part = state.part ?? a;
  const percent = state.percent ?? b;
  const { top, bottom, each, x } = state;
  return (
    <div className="mkx-find-percent-step" data-testid="percent-whole-step">
      <PercentWholeStrip
        part={part}
        percent={percent}
        bottom={bottom}
        x={x}
        label={describePercentWhole(lang, part, percent, top, bottom, each, x)}
        lang={lang}
      />
      {top !== undefined && bottom !== undefined && each !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="percent-whole-working">
          <li className="mkx-cuboid__working">
            {translate(lang, "a11y.percentWholeFraction", { b: percent, p: top, q: bottom })}
          </li>
          {top > 1 ? (
            <li className="mkx-cuboid__working">
              {translate(lang, "a11y.percentWholeOne", { a: part, p: top, e: each })}
            </li>
          ) : null}
          {x !== undefined ? (
            <li className="mkx-cuboid__working">
              {`${bottom} · ${each}`}{" "}
              <span className="mkx-cuboid__total">{`= ${x}`}</span>
            </li>
          ) : null}
        </ul>
      ) : null}
    </div>
  );
}

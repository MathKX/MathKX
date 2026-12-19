// specs/038: sharing in a ratio. A strip of `first + second` equal parts, Ada's first and Ben's after them, with the
// whole amount, `whole`, over it; the help then writes each part's size, `part`, in every part, and on its last step
// Ada's share, `x`, under her parts. The service supplies every number; this only draws them. The strip is described in
// words, so its colours never carry the meaning alone.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface RatioState {
  first?: number;
  second?: number;
  whole?: number;
  /** One part, in kroner. */
  part?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const BOX = 40;
const SIDE = 4;
const TOTAL = 16;
const NAMES = 46;
const BAR = 56;
const HIGH = 40;

/** The strip; with `label` an image with that description, without it hidden. */
export function RatioStrip({
  first,
  second,
  whole,
  part,
  x,
  label,
  names,
}: {
  first: number;
  second: number;
  whole: number;
  part?: number | undefined;
  x?: number | undefined;
  label?: string | undefined;
  /** Ada's and Ben's names, as the dictionaries write them. */
  names: [string, string];
}) {
  const parts = first + second;
  const width = SIDE * 2 + parts * BOX;
  const right = SIDE + parts * BOX;
  const split = SIDE + first * BOX;
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  return (
    <svg
      className="mkx-shape mkx-ratio"
      viewBox={`0 0 ${width} ${BAR + HIGH + (x === undefined ? 8 : 40)}`}
      style={{ maxWidth: `${parts * 3}rem` }}
      {...role}
      data-testid="ratio-strip"
      data-shares={`${first} ${second} ${whole}`}
    >
      <path
        className="mkx-ratio__brace"
        d={`M ${SIDE} ${TOTAL + 12} v -6 H ${right} v 6`}
      />
      <text
        className="mkx-shape__length"
        x={width / 2}
        y={TOTAL}
        textAnchor="middle"
        data-testid="ratio-whole"
      >{`${whole} kr`}</text>
      <text
        className="mkx-ratio__name"
        x={(SIDE + split) / 2}
        y={NAMES}
        textAnchor="middle"
      >
        {names[0]}
      </text>
      <text
        className="mkx-ratio__name"
        x={(split + right) / 2}
        y={NAMES}
        textAnchor="middle"
      >
        {names[1]}
      </text>
      {Array.from({ length: parts }, (_, i) => (
        <g key={i}>
          <rect
            className={
              i < first
                ? "mkx-ratio__part mkx-ratio__part--first"
                : "mkx-ratio__part"
            }
            x={SIDE + i * BOX}
            y={BAR}
            width={BOX}
            height={HIGH}
            data-testid={i < first ? "ratio-part-first" : "ratio-part-second"}
          />
          {part === undefined ? null : (
            <text
              className={
                i < first
                  ? "mkx-shape__length mkx-ratio__value mkx-ratio__value--first"
                  : "mkx-shape__length mkx-ratio__value"
              }
              x={SIDE + i * BOX + BOX / 2}
              y={BAR + HIGH / 2}
              textAnchor="middle"
              dominantBaseline="central"
              data-testid="ratio-part-value"
            >
              {part}
            </text>
          )}
        </g>
      ))}
      <line
        className="mkx-ratio__split"
        x1={split}
        y1={BAR - 6}
        x2={split}
        y2={BAR + HIGH + 6}
      />
      {x === undefined ? null : (
        <g data-testid="ratio-share">
          <path
            className="mkx-ratio__brace"
            d={`M ${SIDE} ${BAR + HIGH + 6} v 6 H ${split} v -6`}
          />
          <text
            className="mkx-shape__length"
            x={SIDE}
            y={BAR + HIGH + 16}
            dominantBaseline="hanging"
            data-testid="ratio-x"
          >{`${x} kr`}</text>
        </g>
      )}
    </svg>
  );
}

export function describeRatio(
  lang: Lang,
  state: Required<Omit<RatioState, "part" | "x">> & RatioState,
) {
  return [
    translate(lang, "a11y.ratioBar", {
      a: state.first,
      b: state.second,
      c: state.whole,
      n: state.first + state.second,
    }),
    ...(state.part === undefined
      ? []
      : [translate(lang, "a11y.ratioPart", { p: state.part })]),
    ...(state.x === undefined
      ? []
      : [translate(lang, "a11y.ratioSolved", { x: state.x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function RatioStep({
  a,
  b,
  c,
  state,
  lang,
}: {
  a: number;
  b: number;
  c: number | undefined;
  state: RatioState;
  lang: Lang;
}) {
  const shown = {
    ...state,
    first: state.first ?? a,
    second: state.second ?? b,
    whole: state.whole ?? c ?? a + b,
  };
  const parts = shown.first + shown.second;
  return (
    <div className="mkx-ratio-step" data-testid="ratio-step">
      <RatioStrip
        first={shown.first}
        second={shown.second}
        whole={shown.whole}
        part={shown.part}
        x={shown.x}
        label={describeRatio(lang, shown)}
        names={[
          translate(lang, "a11y.ratioFirst"),
          translate(lang, "a11y.ratioSecond"),
        ]}
      />
      {shown.part !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="ratio-working">
          <li className="mkx-cuboid__working">{`${shown.whole} ${divisionSign(lang)} ${parts} = ${shown.part}`}</li>
          {shown.x !== undefined && shown.first > 1 ? (
            <li className="mkx-cuboid__working">
              {`${shown.first} · ${shown.part}`}{" "}
              <span className="mkx-cuboid__total">{`= ${shown.x} kr`}</span>
            </li>
          ) : null}
        </ul>
      ) : null}
    </div>
  );
}

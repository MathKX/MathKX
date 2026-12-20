// specs/045: finding the percent. A strip for the whole, `whole` pupils, which is 100 %, with the part, `part`
// pupils, coloured from its left end; the help then cuts the strip into `bottom` equal parts, `top` of them coloured,
// the fraction in lowest terms; and on its last step it gives the percent each part is, `each`, and the answer, `x`.
// The service supplies every number; this only draws them. The strip is described in words, so its colours never
// carry the meaning alone.
import { translate, type Lang } from "../../i18n";

export interface FindPercentState {
  part?: number;
  whole?: number;
  /** The fraction in lowest terms: `top` of `bottom` equal parts. */
  top?: number;
  bottom?: number;
  /** Only on the step that names the answer. */
  each?: number;
  x?: number;
}

const WIDTH = 300;
const SIDE = 4;
const TOP = 18;
const BAR = 30;
const HIGH = 40;
const BELOW = BAR + HIGH + 22;

/** The strip; with `label` an image with that description, without it hidden. */
export function FindPercentStrip({
  part,
  whole,
  bottom,
  x,
  label,
  lang,
}: {
  part: number;
  whole: number;
  bottom?: number | undefined;
  x?: number | undefined;
  label?: string | undefined;
  lang: Lang;
}) {
  const right = SIDE + WIDTH;
  const split = SIDE + (WIDTH * part) / whole;
  // The label under the coloured part starts at the strip's left end, where the part starts, so however wide it is
  // in either language it never runs out of the figure; a part past the middle gets it at the right end instead.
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
      data-testid="find-percent-strip"
      data-values={`${part} ${whole}`}
    >
      <text
        className="mkx-shape__length"
        x={(SIDE + right) / 2}
        y={TOP}
        textAnchor="middle"
        data-testid="find-percent-whole"
      >
        {translate(lang, "a11y.findPercentWhole", { b: whole })}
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
        data-testid="find-percent-part"
      />
      {cuts.map((at) => (
        <line
          key={at}
          className="mkx-find-percent__cut"
          x1={at}
          y1={BAR}
          x2={at}
          y2={BAR + HIGH}
          data-testid="find-percent-cut"
        />
      ))}
      <text
        className="mkx-shape__length"
        x={fromLeft ? SIDE : right}
        y={BELOW}
        textAnchor={fromLeft ? "start" : "end"}
        data-testid="find-percent-count"
      >
        {x === undefined
          ? translate(lang, "a11y.findPercentPart", { a: part })
          : translate(lang, "a11y.findPercentPartSolved", { a: part, x })}
      </text>
    </svg>
  );
}

export function describeFindPercent(
  lang: Lang,
  part: number,
  whole: number,
  top: number | undefined,
  bottom: number | undefined,
  each: number | undefined,
  x: number | undefined,
) {
  return [
    translate(lang, "a11y.findPercentBar", { a: part, b: whole }),
    ...(top === undefined || bottom === undefined
      ? []
      : [translate(lang, "a11y.findPercentParts", { p: top, q: bottom })]),
    ...(each === undefined || x === undefined
      ? []
      : [translate(lang, "a11y.findPercentSolved", { e: each, x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function FindPercentStep({
  a,
  b,
  state,
  lang,
}: {
  a: number;
  b: number;
  state: FindPercentState;
  lang: Lang;
}) {
  const part = state.part ?? a;
  const whole = state.whole ?? b;
  const { top, bottom, each, x } = state;
  return (
    <div className="mkx-find-percent-step" data-testid="find-percent-step">
      <FindPercentStrip
        part={part}
        whole={whole}
        bottom={bottom}
        x={x}
        label={describeFindPercent(lang, part, whole, top, bottom, each, x)}
        lang={lang}
      />
      {top !== undefined && bottom !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="find-percent-working">
          <li className="mkx-cuboid__working">
            {top === part ? `${part}/${whole}` : `${part}/${whole} = ${top}/${bottom}`}
          </li>
          {each !== undefined && x !== undefined ? (
            top === 1 ? (
              <li className="mkx-cuboid__working">
                {translate(lang, "a11y.findPercentHundred", { q: bottom })}{" "}
                <span className="mkx-cuboid__total">{translate(lang, "a11y.findPercentTotal", { x })}</span>
              </li>
            ) : (
              <>
                <li className="mkx-cuboid__working">{translate(lang, "a11y.findPercentEach", { q: bottom, e: each })}</li>
                <li className="mkx-cuboid__working">
                  {translate(lang, "a11y.findPercentTimes", { p: top, e: each })}{" "}
                  <span className="mkx-cuboid__total">{translate(lang, "a11y.findPercentTotal", { x })}</span>
                </li>
              </>
            )
          ) : null}
        </ul>
      ) : null}
    </div>
  );
}

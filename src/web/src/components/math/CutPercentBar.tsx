// specs/047: the percentage a price is cut by. A strip for the old price, `price` kr, 100 %, with the new price, `now`
// kr, from its left end and the cut coloured at its right end; the help then gives the cut, `cut` kr, and cuts the strip
// into `bottom` equal parts, `top` of them coloured; and on its last step the percent of one part, `each`, and the
// answer, `x`. The service supplies every number; this only draws them. The strip is described in words, so its colours
// never carry the meaning alone.
import { translate, type Lang } from "../../i18n";

export interface CutPercentState {
  price?: number;
  now?: number;
  cut?: number;
  /** The cut as a fraction of the old price in lowest terms: `top` of `bottom` equal parts. */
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
const NOW = BAR + HIGH + 20;
const CUT = NOW + 22;

/** The strip; with `label` an image with that description, without it hidden. */
export function CutPercentStrip({
  price,
  now,
  cut,
  bottom,
  x,
  label,
  lang,
}: {
  price: number;
  now: number;
  cut?: number | undefined;
  bottom?: number | undefined;
  x?: number | undefined;
  label?: string | undefined;
  lang: Lang;
}) {
  const right = SIDE + WIDTH;
  const split = SIDE + (WIDTH * now) / price;
  const cuts =
    bottom === undefined
      ? []
      : Array.from({ length: bottom - 1 }, (_, i) => SIDE + (WIDTH * (i + 1)) / bottom);
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  // The labels under the strip stand on two rows, the new price from the left end and the cut from the right end, so
  // however narrow either part is, they never meet or run out of the figure.
  return (
    <svg
      className="mkx-shape mkx-find-percent"
      viewBox={`0 0 ${WIDTH + 2 * SIDE} ${CUT + 8}`}
      {...role}
      data-testid="cut-percent-strip"
      data-values={`${price} ${now}`}
    >
      <text
        className="mkx-shape__length"
        x={(SIDE + right) / 2}
        y={TOP}
        textAnchor="middle"
        data-testid="cut-percent-old"
      >
        {translate(lang, "a11y.cutPercentOld", { a: price })}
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
        x={split}
        y={BAR}
        width={right - split}
        height={HIGH}
        data-testid="cut-percent-cut-part"
      />
      {cuts.map((at) => (
        <line
          key={at}
          className="mkx-find-percent__cut"
          x1={at}
          y1={BAR}
          x2={at}
          y2={BAR + HIGH}
          data-testid="cut-percent-line"
        />
      ))}
      <text
        className="mkx-shape__length"
        x={SIDE}
        y={NOW}
        textAnchor="start"
        data-testid="cut-percent-now"
      >
        {translate(lang, "a11y.cutPercentNow", { b: now })}
      </text>
      <text
        className="mkx-shape__length"
        x={right}
        y={CUT}
        textAnchor="end"
        data-testid="cut-percent-cut"
      >
        {cut === undefined
          ? translate(lang, "a11y.cutPercentUnknown")
          : x === undefined
            ? translate(lang, "a11y.cutPercentCut", { d: cut })
            : translate(lang, "a11y.cutPercentCutSolved", { d: cut, x })}
      </text>
    </svg>
  );
}

export function describeCutPercent(
  lang: Lang,
  price: number,
  now: number,
  cut: number | undefined,
  top: number | undefined,
  bottom: number | undefined,
  x: number | undefined,
) {
  return [
    translate(lang, "a11y.cutPercentBar", { a: price, b: now }),
    ...(cut === undefined || top === undefined || bottom === undefined
      ? []
      : [translate(lang, "a11y.cutPercentParts", { d: cut, p: top, q: bottom })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.cutPercentSolved", { x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function CutPercentStep({
  a,
  b,
  state,
  lang,
}: {
  a: number;
  b: number;
  state: CutPercentState;
  lang: Lang;
}) {
  const price = state.price ?? a;
  const now = state.now ?? b;
  const { cut, top, bottom, each, x } = state;
  return (
    <div className="mkx-find-percent-step" data-testid="cut-percent-step">
      <CutPercentStrip
        price={price}
        now={now}
        cut={cut}
        bottom={bottom}
        x={x}
        label={describeCutPercent(lang, price, now, cut, top, bottom, x)}
        lang={lang}
      />
      {cut !== undefined && top !== undefined && bottom !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="cut-percent-working">
          <li className="mkx-cuboid__working">{`${price} − ${now} = ${cut}`}</li>
          <li className="mkx-cuboid__working">
            {top === cut ? `${cut}/${price}` : `${cut}/${price} = ${top}/${bottom}`}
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

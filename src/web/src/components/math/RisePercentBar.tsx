// specs/048: the percentage a price is raised by. A strip for the new price, `now` kr, with the old price, `price` kr,
// 100 %, from its left end and the rise coloured at its right end; the help then gives the rise, `rise` kr, and cuts the
// old price into `bottom` equal parts and the rise into `top` parts of the same size; and on its last step the percent of
// one part, `each`, and the answer, `x`. The service supplies every number; this only draws them. The strip is described
// in words, so its colours never carry the meaning alone.
import { translate, type Lang } from "../../i18n";

export interface RisePercentState {
  price?: number;
  now?: number;
  rise?: number;
  /** The rise as a fraction of the old price in lowest terms: `top` of `bottom` equal parts. */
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
const RISE = NOW + 22;

/** The strip; with `label` an image with that description, without it hidden. */
export function RisePercentStrip({
  price,
  now,
  rise,
  top,
  bottom,
  x,
  label,
  lang,
}: {
  price: number;
  now: number;
  rise?: number | undefined;
  top?: number | undefined;
  bottom?: number | undefined;
  x?: number | undefined;
  label?: string | undefined;
  lang: Lang;
}) {
  const right = SIDE + WIDTH;
  // The new price is the whole strip, so the old price, which is more than half of it, runs from the left.
  const split = SIDE + (WIDTH * price) / now;
  const part = bottom === undefined ? 0 : (split - SIDE) / bottom;
  const cuts =
    bottom === undefined || top === undefined
      ? []
      : [
          ...Array.from({ length: bottom - 1 }, (_, i) => SIDE + part * (i + 1)),
          ...Array.from({ length: top - 1 }, (_, i) => split + part * (i + 1)),
        ];
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  // The labels under the strip stand on two rows, the new price from the left end and the rise from the right end, so
  // however narrow the rise is, they never meet or run out of the figure. On the last step the rise's percent stands
  // above its right end, and the old price's 100 % stands from the left end, so no label grows wide enough to run out
  // or meets another (PR 130 CI).
  return (
    <svg
      className="mkx-shape mkx-find-percent"
      viewBox={`0 0 ${WIDTH + 2 * SIDE} ${RISE + 8}`}
      {...role}
      data-testid="rise-percent-strip"
      data-values={`${price} ${now}`}
    >
      <text
        className="mkx-shape__length"
        x={SIDE}
        y={TOP}
        textAnchor="start"
        data-testid="rise-percent-old"
      >
        {translate(lang, "a11y.risePercentOld", { a: price })}
      </text>
      <rect
        className="mkx-find-percent__rest"
        x={SIDE}
        y={BAR}
        width={split - SIDE}
        height={HIGH}
      />
      <rect
        className="mkx-find-percent__part"
        x={split}
        y={BAR}
        width={right - split}
        height={HIGH}
        data-testid="rise-percent-rise-part"
      />
      {cuts.map((at) => (
        <line
          key={at}
          className="mkx-find-percent__cut"
          x1={at}
          y1={BAR}
          x2={at}
          y2={BAR + HIGH}
          data-testid="rise-percent-line"
        />
      ))}
      <text
        className="mkx-shape__length"
        x={SIDE}
        y={NOW}
        textAnchor="start"
        data-testid="rise-percent-now"
      >
        {translate(lang, "a11y.risePercentNow", { b: now })}
      </text>
      <text
        className="mkx-shape__length"
        x={right}
        y={RISE}
        textAnchor="end"
        data-testid="rise-percent-rise"
      >
        {rise === undefined
          ? translate(lang, "a11y.risePercentUnknown")
          : translate(lang, "a11y.risePercentRise", { d: rise })}
      </text>
      {x === undefined ? null : (
        <text
          className="mkx-shape__length"
          x={right}
          y={TOP}
          textAnchor="end"
          data-testid="rise-percent-share"
        >
          {translate(lang, "a11y.risePercentShare", { x })}
        </text>
      )}
    </svg>
  );
}

export function describeRisePercent(
  lang: Lang,
  price: number,
  now: number,
  rise: number | undefined,
  top: number | undefined,
  bottom: number | undefined,
  x: number | undefined,
) {
  return [
    translate(lang, "a11y.risePercentBar", { a: price, b: now }),
    ...(rise === undefined || top === undefined || bottom === undefined
      ? []
      : [translate(lang, "a11y.risePercentParts", { d: rise, p: top, q: bottom })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.risePercentSolved", { x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function RisePercentStep({
  a,
  b,
  state,
  lang,
}: {
  a: number;
  b: number;
  state: RisePercentState;
  lang: Lang;
}) {
  const price = state.price ?? a;
  const now = state.now ?? b;
  const { rise, top, bottom, each, x } = state;
  return (
    <div className="mkx-find-percent-step" data-testid="rise-percent-step">
      <RisePercentStrip
        price={price}
        now={now}
        rise={rise}
        top={top}
        bottom={bottom}
        x={x}
        label={describeRisePercent(lang, price, now, rise, top, bottom, x)}
        lang={lang}
      />
      {rise !== undefined && top !== undefined && bottom !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="rise-percent-working">
          <li className="mkx-cuboid__working">{`${now} − ${price} = ${rise}`}</li>
          <li className="mkx-cuboid__working">
            {top === rise ? `${rise}/${price}` : `${rise}/${price} = ${top}/${bottom}`}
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

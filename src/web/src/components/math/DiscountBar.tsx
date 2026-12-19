// specs/039: a price cut by a percent. A strip for the whole price, `price` kr, which is 100 %, with the part the
// percent cuts, `percent`, marked at its end; the help then gives that part in kroner, `cut`, and on its last step the
// new price, `x`, under the part that is left. The service supplies every number; this only draws them. The strip is
// described in words, so its colours never carry the meaning alone.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface DiscountState {
  price?: number;
  percent?: number;
  /** The cut, in kroner. */
  cut?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const WIDTH = 300;
const SIDE = 4;
const TOP = 18;
const BAR = 30;
const HIGH = 40;
const BELOW = BAR + HIGH + 22;
/** The new price has a row of its own, so a long cut label never runs into it. */
const LAST = BELOW + 32;

/** The strip; with `label` an image with that description, without it hidden. */
export function DiscountStrip({
  price,
  percent,
  cut,
  x,
  label,
  lang,
}: {
  price: number;
  percent: number;
  cut?: number | undefined;
  x?: number | undefined;
  label?: string | undefined;
  lang: Lang;
}) {
  const right = SIDE + WIDTH;
  const split = right - (WIDTH * percent) / 100;
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  return (
    <svg
      className="mkx-shape mkx-discount"
      viewBox={`0 0 ${WIDTH + 2 * SIDE} ${LAST + 8}`}
      {...role}
      data-testid="discount-strip"
      data-values={`${price} ${percent}`}
    >
      <text
        className="mkx-shape__length"
        x={(SIDE + right) / 2}
        y={TOP}
        textAnchor="middle"
        data-testid="discount-price"
      >{`${price} kr`}</text>
      <rect
        className="mkx-discount__kept"
        x={SIDE}
        y={BAR}
        width={split - SIDE}
        height={HIGH}
      />
      <rect
        className="mkx-discount__cut"
        x={split}
        y={BAR}
        width={right - split}
        height={HIGH}
        data-testid="discount-cut-part"
      />
      <line
        className="mkx-discount__split"
        x1={split}
        y1={BAR - 6}
        x2={split}
        y2={BAR + HIGH}
      />
      <text
        className="mkx-shape__length"
        x={right}
        y={BELOW}
        textAnchor="end"
        data-testid="discount-cut"
      >
        {cut === undefined
          ? translate(lang, "a11y.discountOff", { b: percent })
          : translate(lang, "a11y.discountOffKroner", { b: percent, d: cut })}
      </text>
      {x === undefined ? null : (
        <text
          className="mkx-shape__length"
          x={SIDE}
          y={LAST}
          data-testid="discount-x"
        >{`${x} kr`}</text>
      )}
    </svg>
  );
}

export function describeDiscount(
  lang: Lang,
  price: number,
  percent: number,
  cut: number | undefined,
  x: number | undefined,
) {
  return [
    translate(lang, "a11y.discountBar", { a: price, b: percent }),
    ...(cut === undefined
      ? []
      : [translate(lang, "a11y.discountCut", { d: cut })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.discountSolved", { x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function DiscountStep({
  a,
  b,
  state,
  lang,
}: {
  a: number;
  b: number;
  state: DiscountState;
  lang: Lang;
}) {
  const price = state.price ?? a;
  const percent = state.percent ?? b;
  return (
    <div className="mkx-discount-step" data-testid="discount-step">
      <DiscountStrip
        price={price}
        percent={percent}
        cut={state.cut}
        x={state.x}
        label={describeDiscount(lang, price, percent, state.cut, state.x)}
        lang={lang}
      />
      {state.cut !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="discount-working">
          <li className="mkx-cuboid__working">{`${price} · ${percent} ${divisionSign(lang)} 100 = ${state.cut}`}</li>
          {state.x !== undefined ? (
            <li className="mkx-cuboid__working">
              {`${price} − ${state.cut}`}{" "}
              <span className="mkx-cuboid__total">{`= ${state.x} kr`}</span>
            </li>
          ) : null}
        </ul>
      ) : null}
    </div>
  );
}

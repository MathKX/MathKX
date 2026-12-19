// specs/044: a price raised by a percent. A strip for the old price, `price` kr, which is 100 %, with a part for the
// rise, `percent`, added at its end; the help then gives that part in kroner, `rise`, and on its last step the new
// price, `x`, under the whole strip. The service supplies every number; this only draws them. The strip is described
// in words, so its colours never carry the meaning alone.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface MarkupState {
  price?: number;
  percent?: number;
  /** The rise, in kroner. */
  rise?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const WIDTH = 300;
const SIDE = 4;
const TOP = 18;
const BAR = 30;
const HIGH = 40;
const BELOW = BAR + HIGH + 22;
/** The new price has a row of its own, under a bracket for the whole strip, so it never runs into the rise. */
const BRACKET = BELOW + 20;
const LAST = BRACKET + 22;

/** The strip; with `label` an image with that description, without it hidden. */
export function MarkupStrip({
  price,
  percent,
  rise,
  x,
  label,
  lang,
}: {
  price: number;
  percent: number;
  rise?: number | undefined;
  x?: number | undefined;
  label?: string | undefined;
  lang: Lang;
}) {
  const right = SIDE + WIDTH;
  const split = SIDE + (WIDTH * 100) / (100 + percent);
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  return (
    <svg
      className="mkx-shape mkx-markup"
      viewBox={`0 0 ${WIDTH + 2 * SIDE} ${LAST + 8}`}
      {...role}
      data-testid="markup-strip"
      data-values={`${price} ${percent}`}
    >
      <text
        className="mkx-shape__length"
        x={(SIDE + split) / 2}
        y={TOP}
        textAnchor="middle"
        data-testid="markup-price"
      >{`${price} kr`}</text>
      <rect
        className="mkx-markup__old"
        x={SIDE}
        y={BAR}
        width={split - SIDE}
        height={HIGH}
      />
      <rect
        className="mkx-markup__rise"
        x={split}
        y={BAR}
        width={right - split}
        height={HIGH}
        data-testid="markup-rise-part"
      />
      <line
        className="mkx-markup__split"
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
        data-testid="markup-rise"
      >
        {rise === undefined
          ? translate(lang, "a11y.markupUp", { b: percent })
          : translate(lang, "a11y.markupUpKroner", { b: percent, r: rise })}
      </text>
      {x === undefined ? null : (
        <>
          <path
            className="mkx-markup__bracket"
            d={`M ${SIDE} ${BRACKET - 6} V ${BRACKET} H ${right} V ${BRACKET - 6}`}
          />
          <text
            className="mkx-shape__length"
            x={(SIDE + right) / 2}
            y={LAST}
            textAnchor="middle"
            data-testid="markup-x"
          >{`${x} kr`}</text>
        </>
      )}
    </svg>
  );
}

export function describeMarkup(
  lang: Lang,
  price: number,
  percent: number,
  rise: number | undefined,
  x: number | undefined,
) {
  return [
    translate(lang, "a11y.markupBar", { a: price, b: percent }),
    ...(rise === undefined
      ? []
      : [translate(lang, "a11y.markupRise", { r: rise })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.markupSolved", { x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function MarkupStep({
  a,
  b,
  state,
  lang,
}: {
  a: number;
  b: number;
  state: MarkupState;
  lang: Lang;
}) {
  const price = state.price ?? a;
  const percent = state.percent ?? b;
  return (
    <div className="mkx-markup-step" data-testid="markup-step">
      <MarkupStrip
        price={price}
        percent={percent}
        rise={state.rise}
        x={state.x}
        label={describeMarkup(lang, price, percent, state.rise, state.x)}
        lang={lang}
      />
      {state.rise !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="markup-working">
          <li className="mkx-cuboid__working">{`${price} · ${percent} ${divisionSign(lang)} 100 = ${state.rise}`}</li>
          {state.x !== undefined ? (
            <li className="mkx-cuboid__working">
              {`${price} + ${state.rise}`}{" "}
              <span className="mkx-cuboid__total">{`= ${state.x} kr`}</span>
            </li>
          ) : null}
        </ul>
      ) : null}
    </div>
  );
}

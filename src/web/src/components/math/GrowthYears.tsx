// specs/091: an amount after several years of growth. A bar for the amount now and one for each year worked out so far, on the same
// scale, with a dashed line at the end of the first, so that what has come or gone can be seen; under them, each year's
// multiplication. The last step adds the last year, `x`. The service supplies every number; this only draws them. Each bar has its
// amount over it, and the picture is described with the same words, so no length or colour carries the meaning alone.
import { localDecimal, translate, type Lang } from "../../i18n";
import { decimalText, kronerText } from "./Decimals";

export interface GrowthYearsState {
  /** The growth factor of a year, "1.05". */
  factor?: string;
  /** The amount now, and after each year worked out so far. */
  amounts?: number[];
  /** Only on the step that names the answer. */
  x?: number;
}

/** How long the bar for the amount now is: one that grows by 20 % three times still fits. */
const NOW = { grows: 168, falls: 292 };
const SIDE = 2;
const HIGH = 24;
const LABEL = 18;
const ROW = LABEL + 6 + HIGH + 10;

/** One step of the working; before the first step, the amount now. */
export function GrowthYearsStep({ a, b, state, lang }: { a: number; b: number; c: number; state: GrowthYearsState | undefined; lang: Lang }) {
  const { factor = decimalText(100 + b), amounts = [a], x } = state ?? {};
  const first = amounts[0] ?? a;
  const start = b < 0 ? NOW.falls : NOW.grows;
  const labels = amounts.map((v, i) => translate(lang, i === 0 ? "a11y.regrowNow" : i === 1 ? "a11y.regrowAfterOne" : "a11y.regrowAfter", { v: kronerText(v), n: i }));
  return (
    <div className="mkx-distance-step" data-testid="growth-years-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 300 ${amounts.length * ROW}`} role="img" aria-label={`${translate(lang, "a11y.regrowBars")} ${labels.map((l) => `${l}.`).join(" ")}`} data-testid="growth-years-figure">
        {amounts.map((amount, i) => (
          <g key={labels[i]}>
            <text className="mkx-distance__km" x={SIDE} y={i * ROW + LABEL} data-testid="growth-years-label">
              {labels[i]}
            </text>
            <rect className={i === 0 ? "mkx-travel__road" : "mkx-distance__part"} x={SIDE} y={i * ROW + LABEL + 6} width={(start * amount) / first} height={HIGH} data-testid="growth-years-bar" />
            {i === 0 ? null : <line className="mkx-distance__tick" strokeDasharray="4 3" x1={SIDE + start} x2={SIDE + start} y1={i * ROW + LABEL + 2} y2={i * ROW + LABEL + HIGH + 10} />}
          </g>
        ))}
      </svg>
      {state?.factor === undefined ? null : (
        <ul className="mkx-cuboid__lines">
          <li className="mkx-cuboid__working" data-testid="growth-years-factor">
            {translate(lang, "a11y.regrowFactor", { f: factor })}
          </li>
          {amounts.slice(1).map((amount, i) => (
            <li key={amount} className="mkx-cuboid__working" data-testid={x !== undefined && i === amounts.length - 2 ? "growth-years-solved" : "growth-years-year"}>
              {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
              <span className="mkx-cuboid__total">{`${kronerText(amounts[i] ?? 0)} · ${localDecimal(lang, factor)}`}</span> <span className="mkx-cuboid__total">{`= ${kronerText(amount)}`}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

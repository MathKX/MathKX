// specs/090: the growth factor of a change in percent. A bar for the old price, which is 100 %, and from the second step one under it
// for the new price, `after` percent, on the same scale. On the last step the working divides by 100, which gives the factor, `x`.
// The service supplies every number; this only draws them. The bars are described in words, and each has its percent over it, so
// their lengths and colours never carry the meaning alone.
import { localDecimal, translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface GrowthState {
  a?: number;
  /** 1 up, 2 down. */
  b?: number;
  /** The new price in percent of the old one. */
  after?: number;
  /** Only on the step that names the answer: the factor as a decimal, "1.25". */
  x?: string;
}

/** The scale, in units of the drawing for each percent: a price that has almost doubled fits. */
const PER = 1.5;
const SIDE = 2;
const HIGH = 30;
const LABEL = 18;
const ROW = LABEL + 8 + HIGH + 12;

const percent = (lang: Lang, n: number) => (lang === "nb" ? `${n}\u00a0%` : `${n}%`);

/** One step of the working; before the first step, the old price. */
export function GrowthStep({ a: askedA, b: askedB, state, lang }: { a: number; b: number; state: GrowthState | undefined; lang: Lang }) {
  const { a = askedA, b = askedB, after, x } = state ?? {};
  const bars = [
    { key: "old", label: translate(lang, "a11y.growthOld"), length: 100, part: false },
    ...(after === undefined ? [] : [{ key: "new", label: translate(lang, "a11y.growthNew", { n: after }), length: after, part: true }]),
  ];
  const label = [translate(lang, "a11y.growthBefore"), ...(after === undefined ? [] : [translate(lang, b === 2 ? "a11y.growthShorter" : "a11y.growthLonger", { n: after })])].join(" ");
  const lines = [
    ...(after === undefined ? [] : [[`${percent(lang, 100)} ${b === 2 ? "−" : "+"} ${percent(lang, a)}`, percent(lang, after)]]),
    ...(after === undefined || x === undefined ? [] : [[`${after} ${divisionSign(lang)} 100`, localDecimal(lang, x)]]),
  ];
  return (
    <div className="mkx-distance-step" data-testid="growth-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${199 * PER + 2 * SIDE} ${bars.length * ROW}`} role="img" aria-label={label} data-testid="growth-figure">
        {bars.map((bar, i) => (
          <g key={bar.key}>
            <text className="mkx-distance__km" x={SIDE} y={i * ROW + LABEL} data-testid="growth-label">
              {bar.label}
            </text>
            <rect className={bar.part ? "mkx-distance__part" : "mkx-travel__road"} x={SIDE} y={i * ROW + LABEL + 8} width={bar.length * PER} height={HIGH} data-testid="growth-bar" />
          </g>
        ))}
      </svg>
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines">
          {lines.map(([question, result], i) => (
            <li key={question} className="mkx-cuboid__working" data-testid={i === 1 ? "growth-solved" : "growth-sum"}>
              {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
              <span className="mkx-cuboid__total">{question}</span> <span className="mkx-cuboid__total">{`= ${result}`}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

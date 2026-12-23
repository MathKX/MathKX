// specs/083: the interest on an amount. The bar is the years, or one year cut into equal parts with some of them marked for the
// months. The help finds a year's interest, `year`, and on its last step the interest for the whole time, `x`. The service supplies
// every number; this only draws them. The parts not taken are plain as well as of another colour, and the bar is described in
// words, so its colour never carries the meaning alone.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface InterestState {
  amount?: number;
  rate?: number;
  /** Whole years; or the months, with the equal parts of a year and how many of them the months are. */
  years?: number;
  months?: number;
  parts?: number;
  taken?: number;
  /** A year's interest, from the step that finds it. */
  year?: number;
  /** The interest of one part of the year, when several are taken. */
  each?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const WIDTH = 300;
const SIDE = 8;
const BAR = 30;
const HIGH = 46;
const BRACKET = 8;

/** The question's own numbers, before the first step; the parts of the year come with the help. */
const asked = (a: number, b: number, c: number): InterestState => ({ amount: a, rate: b, ...(c >= 12 ? { years: c / 12 } : { months: c, parts: 12, taken: c }) });

/** One step of the working. */
export function InterestStep({ a, b, c, state, lang }: { a: number; b: number; c: number; state: InterestState | undefined; lang: Lang }) {
  const { amount = a, rate = b, years, months = 0, parts = 1, taken = 0, year, each, x } = state?.amount === undefined ? asked(a, b, c) : state;
  const cells = years ?? parts;
  const wide = WIDTH / cells;
  const marked = years ?? taken;
  const label = [
    translate(lang, "a11y.interestAmount", { a: amount, b: rate }),
    years === undefined ? translate(lang, "a11y.interestMonths", { q: parts, p: taken, n: months }) : translate(lang, "a11y.interestYears", { n: years }),
    year === undefined ? translate(lang, "a11y.interestYearFind") : translate(lang, "a11y.interestYear", { y: year }),
    ...(each === undefined ? [] : [translate(lang, "a11y.interestEach", { v: each })]),
    x === undefined ? translate(lang, "a11y.interestFind") : translate(lang, "a11y.interestSolved", { x }),
  ].join(" ");
  const inCell = years === undefined ? each : (year ?? "?");
  const last = years !== undefined ? `${years} · ${year}` : `${year} ${divisionSign(lang)} ${parts}${taken > 1 ? ` · ${taken}` : ""}`;
  const lines: [string, string][] = [
    ...(year === undefined ? [] : [[`${amount} ${divisionSign(lang)} 100 · ${rate}`, `${year}`] as [string, string]]),
    ...(x === undefined ? [] : [[last, `${x}`] as [string, string]]),
  ];
  const under = BAR + HIGH + BRACKET;
  return (
    <div className="mkx-distance-step" data-testid="interest-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${WIDTH + 2 * SIDE} ${years === undefined ? under + 31 : BAR + HIGH + 6}`} role="img" aria-label={label} data-testid="interest-figure">
        <text className="mkx-shape__length" x={SIDE + WIDTH / 2} y={18} textAnchor="middle" data-testid="interest-above">
          {years === undefined ? translate(lang, "a11y.interestOneYear", { v: year ?? "?" }) : translate(lang, "a11y.interestInYears", { n: years, v: x ?? "?" })}
        </text>
        {Array.from({ length: cells }, (_, i) => (
          <g key={i}>
            <rect className={i < marked ? "mkx-distance__part" : "mkx-travel__road"} x={SIDE + i * wide} y={BAR} width={wide} height={HIGH} data-testid={i < marked ? "interest-marked" : "interest-rest"} />
            {i >= marked || inCell === undefined ? null : (
              <text className="mkx-distance__km" x={SIDE + (i + 0.5) * wide} y={BAR + 20} textAnchor="middle" data-testid="interest-each">
                <tspan x={SIDE + (i + 0.5) * wide}>{inCell}</tspan>
                <tspan x={SIDE + (i + 0.5) * wide} dy={18}>{"kr"}</tspan>
              </text>
            )}
          </g>
        ))}
        {years !== undefined ? null : (
          <>
            <path className="mkx-distance__bracket" d={`M ${SIDE} ${under - 4} v ${BRACKET} h ${taken * wide} v ${-BRACKET}`} />
            <text className="mkx-shape__length" x={SIDE} y={under + 25} data-testid="interest-under">
              {translate(lang, "a11y.interestInMonths", { n: months, v: x ?? "?" })}
            </text>
          </>
        )}
      </svg>
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines" data-testid="interest-working">
          {lines.map(([question, result], i) => (
            <li key={question} className="mkx-cuboid__working" data-testid={x !== undefined && i === lines.length - 1 ? "interest-solved" : undefined}>
              {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
              <span className="mkx-cuboid__total">{question}</span> <span className="mkx-cuboid__total">{`= ${result}`}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

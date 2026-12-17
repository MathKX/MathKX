// The figures for a part of a number, and percent (specs/017 FR-006): a grid of 100 squares, and a bar that stands for a
// number, for 100 %, or for both. The service supplies every number; these only draw them. A bar has the percentages above
// it and the numbers below, each over or under a line as long as what it names, so the two are never mixed up. A figure
// writes a value only when it gets one, on the step that names it.
import { translate, type Lang } from "../../i18n";

const range = (n: number) => Array.from({ length: n }, (_, i) => i);

/** A percentage as the language writes it: 25 % in Norwegian, 25% in English. */
export const percent = (lang: Lang, n: number | string) => `${n}${translate(lang, "practice.percentSign")}`;

const divisor = (m: number, n: number): number => (n === 0 ? m : divisor(n, m % n));
/** One part of a % of a number, in percent: 25 for 75 % (PercentParts.Of in the service). */
export const onePartPercent = (a: number) => (a > 0 ? divisor(a, 100) : 0);

const SQUARE = 24;
const ROW = 10;

/** How a grid looks: the full rows, and the squares in the row after them. Said instead of the number, which is the answer. */
export const gridLayout = (coloured: number) => ({ rows: Math.floor(coloured / ROW), over: coloured % ROW });

/** A grid of 100 squares, coloured row by row from the top. `mark` puts a dot after each full row, to count them. */
export function HundredGrid({ coloured, mark = "none", label }: { coloured: number; mark?: "rows" | "none"; label?: string | undefined }) {
  const side = ROW * SQUARE;
  return (
    <svg className="mkx-grid" viewBox={`-2 -2 ${side + 26} ${side + 4}`} {...(label === undefined ? { "aria-hidden": true } : { role: "img", "aria-label": label })} data-testid="hundred-grid" data-coloured={coloured}>
      {range(ROW * ROW).map((i) => (
        <rect
          key={i}
          className={`mkx-grid__square mkx-fraction__part--${i < coloured ? "coloured" : "plain"}`}
          x={(i % ROW) * SQUARE}
          y={Math.floor(i / ROW) * SQUARE}
          width={SQUARE}
          height={SQUARE}
        />
      ))}
      <rect className="mkx-grid__edge" x={0} y={0} width={side} height={side} />
      {mark === "rows" ? range(gridLayout(coloured).rows).map((row) => <circle key={row} className="mkx-fraction__mark" cx={side + 13} cy={(row + 0.5) * SQUARE} r={5} data-testid="grid-mark" />) : null}
    </svg>
  );
}

const WIDTH = 480;
const HEIGHT = 60;
const SPAN = 36;

/** A line as long as what it names, with its value: above the bar when `up`, otherwise below it. */
function Span({ y, to, text, up, part }: { y: number; to: number; text: string; up: boolean; part: "whole" | "coloured" }) {
  const tick = up ? 7 : -7;
  return (
    <g className={`mkx-span mkx-span--${part}`} data-testid={`span-${part}-${up ? "percent" : "number"}`}>
      <path d={`M 1 ${y + tick} V ${y} H ${to - 1} V ${y + tick}`} />
      <text x={to / 2} y={up ? y - 6 : y + 23} textAnchor="middle">
        {text}
      </text>
    </g>
  );
}

export interface ShareBarProps {
  parts: number;
  coloured: number;
  /** Whether the whole bar is 100 %. */
  hundred?: boolean;
  /** The number the whole bar stands for. */
  whole?: number | undefined;
  /** What one part is, in percent and as a number, once it may be named. */
  partPercent?: number | undefined;
  partValue?: number | undefined;
  /** What the coloured parts are, in percent and as a number, once it may be named. */
  colouredPercent?: number | undefined;
  colouredValue?: number | undefined;
  /** Keeps room for what the coloured parts are when nothing names it, so that controls below the bar stay in place. */
  reserve?: boolean;
  lang: Lang;
  label: string;
}

export function ShareBar({ parts, coloured, hundred = false, whole, partPercent, partValue, colouredPercent, colouredValue, reserve = false, lang, label }: ShareBarProps) {
  const width = WIDTH / parts;
  const shown = coloured * width;
  // One row per value, so that none can cover another, however close their ends are.
  const top = (hundred ? SPAN : 0) + (colouredPercent !== undefined || reserve ? SPAN : 0);
  const wholeRow = colouredValue !== undefined || reserve ? 1 : 0;
  const rows = wholeRow + (whole !== undefined ? 1 : 0);
  const inside = [...(partPercent !== undefined ? [percent(lang, partPercent)] : []), ...(partValue !== undefined ? [`${partValue}`] : [])];
  return (
    <svg className="mkx-fraction mkx-share" viewBox={`-2 ${-top - 2} ${WIDTH + 4} ${top + HEIGHT + rows * SPAN + 4}`} role="img" aria-label={label} data-testid="share-bar" data-parts={parts} data-coloured={coloured}>
      {hundred ? <Span y={-8 - (top - SPAN)} to={WIDTH} text={percent(lang, 100)} up part="whole" /> : null}
      {colouredPercent !== undefined ? <Span y={-8} to={shown} text={percent(lang, colouredPercent)} up part="coloured" /> : null}
      {range(parts).map((i) => (
        <g key={i} data-testid="share-part" data-state={i < coloured ? "coloured" : "plain"}>
          <rect className={`mkx-fraction__part mkx-fraction__part--${i < coloured ? "coloured" : "plain"}`} x={i * width} y={0} width={width} height={HEIGHT} />
          {inside.map((text, line) => (
            <text
              key={line}
              className={`mkx-share__value mkx-share__value--${i < coloured ? "coloured" : "plain"}${parts > 6 ? " mkx-share__value--small" : ""}`}
              x={(i + 0.5) * width}
              y={HEIGHT / 2 + 7 + (line - (inside.length - 1) / 2) * 24}
              textAnchor="middle"
            >
              {text}
            </text>
          ))}
        </g>
      ))}
      {colouredValue !== undefined ? <Span y={HEIGHT + 8} to={shown} text={`${colouredValue}`} up={false} part="coloured" /> : null}
      {whole !== undefined ? <Span y={HEIGHT + 8 + wholeRow * SPAN} to={WIDTH} text={`${whole}`} up={false} part="whole" /> : null}
    </svg>
  );
}

/** A help, explanation, or lesson step on one of these figures, as the service delivers it. */
export interface ShareState {
  parts?: number;
  coloured?: number;
  whole?: number;
  /** One part as a number, and in percent. */
  each?: number;
  percent?: number;
  mark?: "rows" | "none";
  /** Only on the step that names the answer. */
  x?: number;
}

const REPRESENTATIONS: ReadonlySet<string> = new Set(["part-bar", "percent-bar", "hundred-grid"]);
export const isShareFigure = (representation: string | undefined) => representation !== undefined && REPRESENTATIONS.has(representation);

export const describeGrid = (lang: Lang, coloured: number) => translate(lang, "a11y.grid", gridLayout(coloured));

/** The bar in words: what it stands for, its parts, and then only the values drawn on it. */
export function describeShareBar(lang: Lang, { parts, coloured, hundred, whole, partPercent, partValue, colouredPercent, colouredValue }: Omit<ShareBarProps, "lang" | "label" | "reserve">): string {
  const key = hundred ? (whole === undefined ? "a11y.barHundred" : "a11y.barBoth") : "a11y.barNumber";
  return [
    translate(lang, key, { whole: whole ?? "" }),
    ...(parts > 1 ? [translate(lang, "a11y.barParts", { parts, coloured })] : []),
    ...(partPercent !== undefined ? [translate(lang, "a11y.barPart", { n: percent(lang, partPercent) })] : []),
    ...(partValue !== undefined ? [translate(lang, "a11y.barPart", { n: partValue })] : []),
    ...(colouredPercent !== undefined ? [translate(lang, "a11y.barColoured", { n: percent(lang, colouredPercent) })] : []),
    ...(colouredValue !== undefined ? [translate(lang, "a11y.barColoured", { n: colouredValue })] : []),
  ].join(" ");
}

/** One step of any of these representations. Before the first step it shows the question's own figure, or the whole bar. */
export function ShareStep({ representation, a, b, c, state, lang }: { representation: string; a: number; b: number; c?: number | undefined; state: ShareState; lang: Lang }) {
  const { x } = state;
  if (representation === "hundred-grid") {
    const coloured = state.coloured ?? a;
    const label = [describeGrid(lang, coloured), ...(x === undefined ? [] : [translate(lang, "a11y.barColoured", { n: percent(lang, x) })])].join(" ");
    return (
      <div className="mkx-fraction-step" data-testid="share-step">
        <HundredGrid coloured={coloured} mark={state.mark ?? "none"} label={label} />
      </div>
    );
  }

  // A bar with a whole is a number's; with a percentage of it, the question's own percentage is named above the colour.
  const ofNumber = representation === "part-bar";
  const started = state.parts !== undefined;
  const whole = state.whole ?? (ofNumber ? c : undefined);
  const percentOf = !ofNumber && whole !== undefined;
  const bar = {
    parts: started ? state.parts! : ofNumber ? b : 1,
    coloured: started ? state.coloured ?? 0 : ofNumber ? a : 0,
    hundred: !ofNumber,
    whole,
    partPercent: state.percent,
    partValue: state.each,
    colouredPercent: percentOf ? (state.percent === undefined ? undefined : a) : ofNumber ? undefined : x,
    colouredValue: ofNumber || percentOf ? x : undefined,
  };
  return (
    <div className="mkx-fraction-step" data-testid="share-step">
      <ShareBar {...bar} lang={lang} label={describeShareBar(lang, bar)} />
    </div>
  );
}

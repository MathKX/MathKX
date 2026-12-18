// The fraction figures (specs/016 FR-005): a bar with equal parts and a number line from 0 to 1. The service supplies
// every number; these only draw them. Coloured parts are filled, added ones have a plus, and removed ones a cross, so no
// state depends on colour. A figure writes a fraction only when it gets one, on the step that names the answer.
import { translate, type Lang } from "../../i18n";
import { StackedValue, fractionWords } from "./Fraction";

const WIDTH = 480;
const EDGE = 14;
const HEIGHT = 56;

const range = (n: number) => Array.from({ length: n }, (_, i) => i);

export interface FractionBarProps {
  parts: number;
  coloured: number;
  added?: number;
  /** Crossed out, from the last coloured part backwards. */
  removed?: number;
  /** The parts to count, each with a dot under it. */
  mark?: "all" | "coloured" | "none";
  /** None when the text beside the figure describes it. */
  label?: string | undefined;
}

export function FractionBar({ parts, coloured, added = 0, removed = 0, mark = "none", label }: FractionBarProps) {
  const width = WIDTH / parts;
  const marked = mark === "all" ? parts : mark === "coloured" ? coloured : 0;
  const stateOf = (i: number) => (i < coloured - removed ? "coloured" : i < coloured ? "removed" : i < coloured + added ? "added" : "plain");
  return (
    <svg
      className="mkx-fraction"
      viewBox={`-2 -2 ${WIDTH + 4} ${HEIGHT + (marked > 0 ? 24 : 4)}`}
      {...(label === undefined ? { "aria-hidden": true } : { role: "img", "aria-label": label })}
      data-testid="fraction-bar"
      data-parts={parts}
    >
      {range(parts).map((i) => {
        const state = stateOf(i);
        const x = i * width;
        const [cx, cy] = [x + width / 2, HEIGHT / 2];
        return (
          <g key={i} data-testid="fraction-part" data-state={state}>
            <rect className={`mkx-fraction__part mkx-fraction__part--${state}`} x={x} y={0} width={width} height={HEIGHT} />
            {state === "added" ? <path className="mkx-fraction__sign" d={`M ${cx - 8} ${cy} h 16 M ${cx} ${cy - 8} v 16`} /> : null}
            {state === "removed" ? (
              <path className="mkx-fraction__sign" d={`M ${x + 6} 6 L ${x + width - 6} ${HEIGHT - 6} M ${x + width - 6} 6 L ${x + 6} ${HEIGHT - 6}`} />
            ) : null}
            {i < marked ? <circle className="mkx-fraction__mark" cx={cx} cy={HEIGHT + 13} r={5} data-testid="fraction-mark" /> : null}
          </g>
        );
      })}
    </svg>
  );
}

export interface FractionLineProps {
  parts: number;
  point: number;
  /** The spaces to count, each with a hop over it. */
  mark?: "all" | "toPoint" | "none";
  /** The fraction at the point, once it may be named. */
  x?: string | undefined;
  label?: string | undefined;
}

const AXIS = 92;

export function FractionLine({ parts, point, mark = "none", x, label }: FractionLineProps) {
  const at = (i: number) => EDGE + (i * (WIDTH - 2 * EDGE)) / parts;
  const hops = mark === "all" ? parts : mark === "toPoint" ? point : 0;
  const top = x !== undefined ? 0 : 44;
  const [above = "", below] = x?.split("/") ?? [];
  return (
    <svg
      className="mkx-line"
      viewBox={`0 ${top} ${WIDTH} ${AXIS + 36 - top}`}
      {...(label === undefined ? { "aria-hidden": true } : { role: "img", "aria-label": label })}
      data-testid="fraction-line"
      data-parts={parts}
      data-point={point}
    >
      <line className="mkx-line__axis" x1={at(0)} x2={at(parts)} y1={AXIS} y2={AXIS} />
      {range(parts + 1).map((i) => (
        <line key={i} className="mkx-line__tick" x1={at(i)} x2={at(i)} y1={AXIS - 9} y2={AXIS + 9} />
      ))}
      {[0, 1].map((n) => (
        <text key={n} className="mkx-line__number" x={at(n * parts)} y={AXIS + 32} textAnchor="middle">
          {n}
        </text>
      ))}
      {range(hops).map((i) => (
        <path
          key={i}
          className="mkx-line__hop"
          d={`M ${at(i)} ${AXIS - 12} Q ${(at(i) + at(i + 1)) / 2} ${AXIS - 42} ${at(i + 1)} ${AXIS - 12}`}
          data-testid="fraction-hop"
        />
      ))}
      <circle className="mkx-line__start" cx={at(point)} cy={AXIS} r={8} />
      {x !== undefined ? (
        <g className="mkx-fraction__name" data-testid="fraction-name">
          <text x={at(point)} y={below === undefined ? 34 : 20} textAnchor="middle">
            {above}
          </text>
          {below === undefined ? null : (
            <>
              <line x1={at(point) - 12} x2={at(point) + 12} y1={27} y2={27} />
              <text x={at(point)} y={49} textAnchor="middle">
                {below}
              </text>
            </>
          )}
        </g>
      ) : null}
    </svg>
  );
}

/** A help, explanation, or lesson step on a fraction figure, as the service delivers it. */
export interface FractionState {
  parts?: number;
  coloured?: number;
  point?: number;
  mark?: "all" | "coloured" | "toPoint" | "none";
  cut?: number;
  join?: number;
  added?: number;
  removed?: number;
  /** Only on the step that names the answer. */
  x?: string;
}

const shownWords = (lang: Lang, x: string) => {
  const [top = "", bottom] = x.split("/");
  return bottom === undefined ? top : fractionWords(lang, top, bottom);
};

const named = (lang: Lang, x: string | undefined) => (x === undefined ? [] : [translate(lang, "a11y.fractionNamed", { x: shownWords(lang, x) })]);

export const describeBar = (lang: Lang, parts: number, coloured: number) => translate(lang, "a11y.fractionBar", { parts, coloured });
export const describeFractionLine = (lang: Lang, parts: number, point: number) => translate(lang, "a11y.fractionLine", { parts, point });

/**
 * One step of any fraction representation. Before the first step it shows the question's own figure. Its label says what
 * was done to the parts and never counts the result before the step that names it.
 */
export function FractionStep({
  representation,
  a,
  b,
  c,
  state,
  lang,
}: {
  representation: string;
  a: number;
  b: number;
  c?: number | undefined;
  state: FractionState;
  lang: Lang;
}) {
  const { x } = state;
  if (representation === "fraction-line") {
    const [parts, point] = [state.parts ?? b, state.point ?? a];
    return (
      <div className="mkx-fraction-step" data-testid="fraction-step">
        <FractionLine
          parts={parts}
          point={point}
          mark={state.mark === "coloured" ? "none" : (state.mark ?? "none")}
          x={x}
          label={[describeFractionLine(lang, parts, point), ...named(lang, x)].join(" ")}
        />
      </div>
    );
  }
  const together = representation === "fraction-parts";
  const parts = state.parts ?? (together ? (c ?? b) : b);
  const coloured = state.coloured ?? a;
  const { cut = 1, join = 1, added = 0, removed = 0 } = state;
  const label = [
    describeBar(lang, parts, coloured),
    ...(added > 0 ? [translate(lang, "a11y.fractionAdded", { n: added })] : []),
    ...(removed > 0 ? [translate(lang, "a11y.fractionRemoved", { n: removed })] : []),
  ].join(" ");
  const changed = cut > 1 || join > 1;
  return (
    <div className="mkx-fraction-step" data-testid="fraction-step">
      <FractionBar
        parts={parts}
        coloured={coloured}
        added={added}
        removed={removed}
        mark={state.mark === "toPoint" ? "none" : (state.mark ?? "none")}
        label={changed ? label : [label, ...named(lang, x)].join(" ")}
      />
      {/* The same length under it, so the eye can see that as much is coloured. */}
      {changed ? (
        <FractionBar
          parts={(parts * cut) / join}
          coloured={(coloured * cut) / join}
          label={[translate(lang, cut > 1 ? "a11y.fractionCut" : "a11y.fractionJoined", { n: cut > 1 ? cut : join }), ...named(lang, x)].join(" ")}
        />
      ) : null}
      {x !== undefined ? (
        <p className="mkx-fraction-step__name" data-testid="fraction-name">
          <StackedValue value={x} />
        </p>
      ) : null}
    </div>
  );
}

export interface CommonPartsState {
  firstParts?: number;
  firstColoured?: number;
  secondParts?: number;
  secondColoured?: number;
  firstCut?: number;
  secondCut?: number;
  parts?: number;
  coloured?: number;
  added?: number;
  removed?: number;
  x?: string;
}

/**
 * a/b ± c/d (specs/022 FR-003): two bars, one for each fraction, then both cut into the same number of parts, then one
 * bar with the second fraction's parts added or crossed out. Before the first step it shows the two fractions as they
 * are asked. Each bar's label counts its own parts; only the last step names the result.
 */
export function CommonPartsStep({ a, b, c, d, state, lang }: { a: number; b: number; c: number; d: number; state: CommonPartsState; lang: Lang }) {
  const { x } = state;
  if (state.parts !== undefined) {
    const { parts, coloured = 0, added = 0, removed = 0 } = state;
    const label = [
      describeBar(lang, parts, coloured),
      ...(added > 0 ? [translate(lang, "a11y.fractionAdded", { n: added })] : []),
      ...(removed > 0 ? [translate(lang, "a11y.fractionRemoved", { n: removed })] : []),
      ...named(lang, x),
    ].join(" ");
    return (
      <div className="mkx-fraction-step" data-testid="fraction-step">
        <FractionBar parts={parts} coloured={coloured} added={added} removed={removed} label={label} />
        {x !== undefined ? (
          <p className="mkx-fraction-step__name" data-testid="fraction-name">
            <StackedValue value={x} />
          </p>
        ) : null}
      </div>
    );
  }
  const bars = [
    { parts: state.firstParts ?? b, coloured: state.firstColoured ?? a, cut: state.firstCut ?? 1 },
    { parts: state.secondParts ?? d, coloured: state.secondColoured ?? c, cut: state.secondCut ?? 1 },
  ];
  return (
    <div className="mkx-fraction-step" data-testid="common-parts">
      {bars.map((bar, i) => (
        <FractionBar
          key={i}
          parts={bar.parts}
          coloured={bar.coloured}
          label={[describeBar(lang, bar.parts, bar.coloured), ...(bar.cut > 1 ? [translate(lang, "a11y.fractionEachCut", { n: bar.cut })] : [])].join(" ")}
        />
      ))}
    </div>
  );
}

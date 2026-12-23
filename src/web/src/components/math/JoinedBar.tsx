// specs/072: a fraction in lowest terms, on a bar that is 1: `coloured` of its `parts` are the fraction. The help then gathers the
// parts in groups of `group`, the greatest common factor, and on its last step draws a bar of the same length under it, whose
// parts are the groups, `top` of `bottom`, with the answer, `x`. The service supplies every number; this only draws them. The
// figure is described in words, and the coloured parts have an edge, so its colour never carries the meaning alone.
import { translate, type Lang } from "../../i18n";
import { FractionText, fractionWords } from "./Fraction";

export interface JoinedBarState {
  coloured?: number;
  parts?: number;
  fraction?: string;
  /** Once the parts are gathered, how many there are in each group. */
  group?: number;
  /** Only on the step that names the answer. */
  top?: number;
  bottom?: number;
  x?: string;
}

const WIDE = 280;
const HIGH = 34;
const GAP = 14;
const EDGE = 3;
/** Beside the bars, for their fractions. */
const ROOM = 72;

function Bar({ coloured, parts, group, fraction, y }: { coloured: number; parts: number; group?: number | undefined; fraction: string; y: number }) {
  const unit = WIDE / parts;
  const cuts = (every: number) => Array.from({ length: Math.ceil(parts / every) - 1 }, (_, i) => `M ${(i + 1) * every * unit} 0 V ${HIGH}`).join(" ");
  return (
    <g transform={`translate(0 ${y})`} data-testid="joined-bar-row" data-values={`${coloured}/${parts}`}>
      <rect className="mkx-tenths__part mkx-tenths__part--plain" x={0} y={0} width={WIDE} height={HIGH} />
      <rect className="mkx-tenths__part mkx-tenths__part--coloured" x={0} y={0} width={coloured * unit} height={HIGH} />
      <path className="mkx-tenths__cell mkx-mixed__cell" d={cuts(1)} />
      {group === undefined ? null : <path className="mkx-joined__group" data-testid="joined-groups" d={cuts(group)} />}
      <rect className="mkx-tenths__edge" x={0} y={0} width={WIDE} height={HIGH} />
      <text className="mkx-quotient__count" x={WIDE + ROOM - 4} y={HIGH - 11} textAnchor="end">
        {fraction}
      </text>
    </g>
  );
}

/** One step of the working; before the first step, the fraction on its bar. */
export function JoinedBarStep({ a, b, state, lang }: { a: number; b: number; state: JoinedBarState | undefined; lang: Lang }) {
  const { coloured = a, parts = b, fraction = `${a}/${b}`, group, top, bottom, x } = state ?? {};
  const joined = top === undefined || bottom === undefined || x === undefined ? undefined : { top, bottom, x };
  const label = [
    translate(lang, "a11y.joinedBar", { b: parts, a: coloured, f: fractionWords(lang, coloured, parts) }),
    ...(group === undefined ? [] : [translate(lang, "a11y.joinedBarGroups", { g: group })]),
    ...(joined === undefined ? [] : [translate(lang, "a11y.joinedBarSolved", { q: joined.bottom, p: joined.top, x: fractionWords(lang, joined.top, joined.bottom) })]),
  ].join(" ");
  const high = joined === undefined ? HIGH : 2 * HIGH + GAP;
  return (
    <div className="mkx-product-step" data-testid="joined-bar-step">
      <svg className="mkx-shape mkx-quotient" viewBox={`${-EDGE} ${-EDGE} ${WIDE + ROOM + 2 * EDGE} ${high + 2 * EDGE}`} role="img" aria-label={label} data-testid="joined-bar" data-values={`${fraction} ${group ?? 0}`}>
        <Bar coloured={coloured} parts={parts} group={group} fraction={fraction} y={0} />
        {joined === undefined ? null : <Bar coloured={joined.top} parts={joined.bottom} fraction={joined.x} y={HIGH + GAP} />}
      </svg>
      {joined === undefined ? null : (
        <p className="mkx-cuboid__working mkx-tenths__working" data-testid="joined-solved">
          <span className="mkx-cuboid__total">
            <FractionText text={`${fraction} = ${joined.x}`} lang={lang} />
          </span>
        </p>
      )}
    </div>
  );
}

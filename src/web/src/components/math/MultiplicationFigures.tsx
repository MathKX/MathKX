// The figures for multiplication and division (specs/020 FR-006): equal groups of counters, and rows of squares on a grid
// for a product or a division. The service supplies every number, also the running totals the last step writes; these
// only draw them. A group or a row is told apart by its number or total as well as by colour, and a screen reader can
// count the groups and the rows a step asks the learner to count, one list item each.
import type { QuestionForm } from "../../api/types";
import { translate, type Lang } from "../../i18n";
import { GridRectangle, describeGridRectangle, type RectangleMark } from "./ShapeFigures";

const range = (n: number) => Array.from({ length: n }, (_, i) => i);

export type GroupsMark = "none" | "groups";

/** The words for one group: its size, and once the step counts the groups, its number and the total so far. */
function groupWords(lang: Lang, n: number, size: number, mark: GroupsMark, total: number | undefined) {
  if (mark === "none") return translate(lang, "a11y.equalGroup", { size });
  return total === undefined ? translate(lang, "a11y.equalGroupNumbered", { n, size }) : translate(lang, "a11y.equalGroupTotal", { n, size, total });
}

/** `groups` equal groups of `size` counters. "groups" numbers each group, or writes the running total under it when `totals` are given. */
export function EqualGroups({
  groups,
  size,
  mark = "none",
  totals,
  lang,
}: {
  groups: number;
  size: number;
  mark?: GroupsMark;
  totals?: number[] | undefined;
  lang: Lang;
}) {
  const columns = size <= 4 ? 2 : 3;
  return (
    <ul className="mkx-equal-groups" data-testid="equal-groups" data-groups={groups} data-size={size} data-mark={mark}>
      {range(groups).map((g) => (
        <li key={g} className="mkx-equal-groups__group" data-testid="equal-group">
          <span className="mkx-visually-hidden">{groupWords(lang, g + 1, size, mark, totals?.[g])}</span>
          <span className="mkx-counter-group" aria-hidden="true" style={{ gridTemplateColumns: `repeat(${columns}, 1.75rem)` }}>
            {range(size).map((i) => (
              <span key={i} className="mkx-counter" />
            ))}
          </span>
          {mark === "groups" ? (
            <span className="mkx-equal-groups__tag" aria-hidden="true" data-testid="group-tag">
              {totals?.[g] ?? g + 1}
            </span>
          ) : null}
        </li>
      ))}
    </ul>
  );
}

/** The question for equal groups: the groups alone, which the learner counts. */
export function GroupsQuestion({ a, b, lang }: { a: number; b: number; lang: Lang }) {
  return <EqualGroups groups={a} size={b} lang={lang} />;
}

/** The words for an array of rows: what the grid shows, and the running totals once the last step writes them. */
export function describeArray(lang: Lang, rows: number, columns: number, mark: RectangleMark, totals: number[] | undefined) {
  return [
    describeGridRectangle(lang, columns, rows, mark),
    ...(totals === undefined ? [] : [translate(lang, "a11y.rowTotals", { totals: totals.join(", ") })]),
  ].join(" ");
}

/**
 * A division's grid before its last step: the squares and the row size, but not the number of rows, which is the answer
 * (PR 101 review). The rows stay countable in the list after the figure.
 */
export function describeDivision(lang: Lang, rows: number, columns: number, mark: RectangleMark) {
  return translate(lang, mark === "rows" ? "a11y.divisionRows" : "a11y.divisionGrid", { squares: rows * columns, width: columns });
}

export interface MultiplicationState {
  groups?: number;
  size?: number;
  width?: number;
  height?: number;
  mark?: string;
  totals?: number[];
  x?: number;
}

const FIGURES = new Set(["equal-groups", "times-array", "division-array"]);

export const isMultiplicationFigure = (representation: string) => FIGURES.has(representation);

/** The question itself, as the prompt writes it: `a · b` or `a : b` (`a ÷ b` in English). */
function Question({ form, a, b, lang }: { form: QuestionForm | string; a: number; b: number; lang: Lang }) {
  return (
    <math display="block" className="mkx-factors" data-testid="times-question">
      <mrow>
        <mn>{a}</mn>
        <mo>{form === "quotient" ? divisionSign(lang) : "·"}</mo>
        <mn>{b}</mn>
      </mrow>
    </math>
  );
}

/** Norwegian writes a division with a colon, English with ÷ (content/AUTHORING.md). */
export const divisionSign = (lang: Lang) => (lang === "nb" ? ":" : "÷");

/** One step of any of these representations. Before the first step it shows the question itself. */
export function MultiplicationStep({
  representation,
  form,
  a,
  b,
  state,
  lang,
}: {
  representation: string;
  form: QuestionForm | string;
  a: number;
  b: number;
  state: MultiplicationState;
  lang: Lang;
}) {
  let figure;
  if (Object.keys(state).length === 0) {
    // Before the first step: the question itself, which the steps then work out, as for a power (PR 100 review).
    figure = form === "groups-of" ? <GroupsQuestion a={a} b={b} lang={lang} /> : <Question form={form} a={a} b={b} lang={lang} />;
  } else if (representation === "equal-groups") {
    figure = <EqualGroups groups={state.groups ?? a} size={state.size ?? b} mark={(state.mark ?? "none") as GroupsMark} totals={state.totals} lang={lang} />;
  } else {
    const [columns, rows] = [state.width ?? b, state.height ?? a];
    const mark = (state.mark ?? "none") as RectangleMark;
    figure = (
      <>
        <GridRectangle
          width={columns}
          height={rows}
          mark={mark}
          totals={state.totals}
          label={
            representation === "division-array" && state.totals === undefined
              ? describeDivision(lang, rows, columns, mark)
              : describeArray(lang, rows, columns, mark, state.totals)
          }
        />
        {mark === "rows" ? (
          // The step asks the learner to count the rows; a screen reader counts these, one for each dot, as for a square root.
          <ol className="mkx-visually-hidden" data-testid="row-list">
            {range(rows).map((i) => (
              <li key={i}>{translate(lang, "a11y.squareRow", { n: i + 1 })}</li>
            ))}
          </ol>
        ) : null}
      </>
    );
  }
  return (
    <div className="mkx-fraction-step" data-testid="multiplication-step">
      {figure}
    </div>
  );
}

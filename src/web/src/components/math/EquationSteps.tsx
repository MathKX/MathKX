// specs/023: the working of an equation with negative numbers. Each line is an equation the service gives as [a, c, b] for
// ax + c = b, and beside each line but the last stands what is done to both sides to reach the next. The app only writes
// them; the line with x alone comes on the last step.
import { translate, type Lang } from "../../i18n";
import { Signed, UNKNOWN, spokenNumber } from "./MathExpr";
import { divisionSign } from "./MultiplicationFigures";

export interface InverseStepsState {
  rows?: number[][];
  ops?: string[];
  by?: number[];
  x?: number;
}

/** ax + c = b as mathematics writes it: x for 1x, −x for −1x, x − 4 for x + (−4), and no + 0. */
export function equationText(a: number, c: number, b: number) {
  const term = a === 1 ? UNKNOWN : a === -1 ? `−${UNKNOWN}` : `${signed(a)}${UNKNOWN}`;
  const addend = c === 0 ? "" : c > 0 ? ` + ${c}` : ` − ${-c}`;
  return `${term}${addend} = ${signed(b)}`;
}

const signed = (n: number) => (n < 0 ? `−${-n}` : `${n}`);

/** The same equation in words, for a screen reader: "2 x minus 5 er lik minus 11". */
export function spokenEquation(lang: Lang, a: number, c: number, b: number) {
  const term = a === 1 ? UNKNOWN : `${spokenNumber(lang, a)} ${UNKNOWN}`;
  const addend = c === 0 ? "" : ` ${translate(lang, c > 0 ? "practice.spokenPlusN" : "practice.spokenMinusN", { n: Math.abs(c) })}`;
  return translate(lang, "practice.spokenIsEqual", { left: `${term}${addend}`, right: spokenNumber(lang, b) });
}

/** ax + c = b in MathML, for the eye. */
export function EquationRow({ a, c, b }: { a: number; c: number; b: number }) {
  return (
    <mrow>
      {a === 1 ? (
        <mi>{UNKNOWN}</mi>
      ) : a === -1 ? (
        // A row of its own, so the minus is set as a sign, as Signed does.
        <mrow>
          <mo>−</mo>
          <mi>{UNKNOWN}</mi>
        </mrow>
      ) : (
        <>
          <Signed n={a} />
          <mi>{UNKNOWN}</mi>
        </>
      )}
      {c === 0 ? null : (
        <>
          <mo>{c > 0 ? "+" : "−"}</mo>
          <mn>{Math.abs(c)}</mn>
        </>
      )}
      <mo>=</mo>
      <Signed n={b} />
    </mrow>
  );
}

/** What is done to both sides, written after a line: "| + 5", "| − 5", or "| : (−3)". */
function written(lang: Lang, op: string, n: number) {
  if (op === "divide") return `| ${divisionSign(lang)} ${n < 0 ? `(−${-n})` : n}`;
  return `| ${op === "add" ? "+" : "−"} ${n}`;
}

function spoken(lang: Lang, op: string, n: number) {
  const key = op === "divide" ? "a11y.equationDivide" : op === "add" ? "a11y.equationAdd" : "a11y.equationSubtract";
  return translate(lang, key, { n: spokenNumber(lang, n) });
}

export function InverseStepsStep({ a, b, c, state, lang }: { a: number; b: number; c: number; state: InverseStepsState; lang: Lang }) {
  // Before the first step, the equation as it is asked.
  const rows = state.rows ?? [[a, c, b]];
  const ops = state.ops ?? [];
  const by = state.by ?? [];
  return (
    <ol className="mkx-equation-steps" aria-label={translate(lang, "a11y.equationSteps")} data-testid="equation-steps">
      {rows.map(([rowA = 1, rowC = 0, rowB = 0], index) => {
        const op = ops[index];
        const n = by[index] ?? 0;
        return (
          <li key={index} className="mkx-equation-steps__line" data-testid="equation-line" data-equation={equationText(rowA, rowC, rowB)}>
            <span aria-hidden="true" data-testid="written">
              <math display="inline">
                <EquationRow a={rowA} c={rowC} b={rowB} />
              </math>
              {op === undefined ? null : <span className="mkx-equation-steps__op">{written(lang, op, n)}</span>}
            </span>
            <span className="mkx-visually-hidden">
              {spokenEquation(lang, rowA, rowC, rowB)}
              {op === undefined ? "" : `. ${spoken(lang, op, n)}`}
            </span>
          </li>
        );
      })}
    </ol>
  );
}

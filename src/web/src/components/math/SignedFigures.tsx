// The figures for multiplying and dividing negative numbers (specs/021 FR-003): a list of products that counts one factor
// down past 0, and a table of the signs of a product. The service supplies every row, every product, and the sign the
// answer must have; these only draw them. Every written product also has a spoken one in words ("minus 4"), since a
// speech engine may skip a minus sign, and a marked cell is told apart by a word and a symbol as well as by its border.
import type { QuestionForm } from "../../api/types";
import { formatNumber, translate, type Lang } from "../../i18n";
import { Signed, spokenNumber, spokenQuestion } from "./MathExpr";
import { divisionSign } from "./MultiplicationFigures";

export interface SignedState {
  rows?: number[][];
  mark?: string;
  answer?: "positive" | "negative";
  divisor?: "positive" | "negative";
  x?: number;
}

const FIGURES = new Set(["sign-pattern", "sign-rule"]);

export const isSignedFigure = (representation: string) => FIGURES.has(representation);

/** A number as the lessons write it: a minus sign, and brackets around a negative number after an operator. */
const written = (n: number, bracketed = false) => (bracketed && n < 0 ? `(${formatNumber(n)})` : formatNumber(n));

/** A product in text, with × so a screen reader says "times" (as the feedback does). */
const times = (first: number, second: number) => `${written(first)} × ${written(second, true)}`;

/** A product as it is written, for the eye, and in words, for a screen reader; "?" until its result is given. */
function Product({ lang, first, second, result }: { lang: Lang; first: number; second: number; result?: number | undefined }) {
  const said = { a: spokenNumber(lang, first), b: spokenNumber(lang, second) };
  return (
    <>
      <span aria-hidden="true" data-testid="written">
        {times(first, second)} = {result === undefined ? "?" : formatNumber(result)}
      </span>
      <span className="mkx-visually-hidden">
        {result === undefined ? translate(lang, "a11y.signedUnknown", said) : translate(lang, "a11y.signedProduct", { ...said, x: spokenNumber(lang, result) })}
      </span>
    </>
  );
}

/** The visible text of a row or line, without its words for a screen reader. */
export const writtenText = (element: Element | null | undefined) => element?.querySelector('[data-testid="written"]')?.textContent ?? element?.textContent;

/** `a · b` or `a : b` with its negative numbers, and "?" for the answer: the question itself, before the first step. */
export function SignedQuestion({ form, a, b, lang }: { form: QuestionForm; a: number; b: number; lang: Lang }) {
  return (
    <>
      <p className="mkx-visually-hidden">{spokenQuestion(lang, form, a, b)}</p>
      <math display="block" data-testid="signed-question" aria-hidden="true">
        <mrow>
          <Signed n={a} />
          <mo>{form === "signed-quotient" ? divisionSign(lang) : "·"}</mo>
          <Signed n={b} bracketed />
          <mo>=</mo>
          <mi>?</mi>
        </mrow>
      </math>
    </>
  );
}

/** The list of products, one row a line, and the asked product last: with its answer on the last step, else with "?". */
export function SignPattern({ a, b, rows, x, lang }: { a: number; b: number; rows: number[][]; x?: number | undefined; lang: Lang }) {
  const shown = x === undefined ? rows : rows.slice(0, -1);
  return (
    <ol className="mkx-sign-pattern" data-testid="sign-pattern" aria-label={translate(lang, "a11y.signPattern")}>
      {shown.map(([first = 0, second = 0, product = 0]) => (
        <li key={`${first},${second}`} className="mkx-sign-pattern__row" data-testid="pattern-row">
          <Product lang={lang} first={first} second={second} result={product} />
        </li>
      ))}
      <li className="mkx-sign-pattern__row mkx-sign-pattern__row--asked" data-testid="pattern-asked">
        <Product lang={lang} first={a} second={b} result={x} />
      </li>
    </ol>
  );
}

type Sign = "positive" | "negative";
const SIGNS: Sign[] = ["positive", "negative"];
const product = (first: Sign, second: Sign): Sign => (first === second ? "positive" : "negative");

/** The table of signs: the sign of the first factor down the side, of the second along the top, and of the product in the cells. */
export function SignRule({
  a,
  b,
  answer,
  divisor,
  x,
  lang,
}: {
  a: number;
  b: number;
  answer?: Sign | undefined;
  divisor?: Sign | undefined;
  x?: number | undefined;
  lang: Lang;
}) {
  const word = (sign: Sign) => translate(lang, `a11y.sign.${sign}`);
  const symbol = (sign: Sign) => (sign === "positive" ? "+" : "−");
  return (
    <div className="mkx-sign-rule">
      <table className="mkx-sign-rule__table" data-testid="sign-rule">
        <caption>{translate(lang, "a11y.signRule")}</caption>
        <thead>
          <tr>
            <td />
            {SIGNS.map((second) => (
              <th key={second} scope="col">
                {word(second)}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {SIGNS.map((first) => (
            <tr key={first}>
              <th
                scope="row"
                className={first === answer ? "mkx-sign-rule__cell--marked" : undefined}
                data-testid={first === answer ? "sign-answer" : undefined}
              >
                {word(first)}
                {first === answer ? <span className="mkx-sign-rule__marker"> ◆ {translate(lang, "a11y.signAnswer")}</span> : null}
              </th>
              {SIGNS.map((second) => {
                const marked = first === answer && second === divisor;
                return (
                  <td
                    key={second}
                    className={marked ? "mkx-sign-rule__cell mkx-sign-rule__cell--marked" : "mkx-sign-rule__cell"}
                    data-testid={marked ? "sign-marked" : undefined}
                  >
                    <span aria-hidden="true">{symbol(product(first, second))} </span>
                    {word(product(first, second))}
                    {marked ? <span className="mkx-sign-rule__marker"> ◆ {translate(lang, "a11y.signMarked", { a: formatNumber(a) })}</span> : null}
                  </td>
                );
              })}
            </tr>
          ))}
        </tbody>
      </table>
      <p className="mkx-sign-rule__equation" data-testid="sign-equation">
        <span aria-hidden="true" data-testid="written">
          {x === undefined ? "?" : written(x)} × {written(b, true)} = {written(a)}
        </span>
        <span className="mkx-visually-hidden">
          {x === undefined
            ? translate(lang, "a11y.signedFactor", { b: spokenNumber(lang, b), a: spokenNumber(lang, a) })
            : translate(lang, "a11y.signedProduct", { a: spokenNumber(lang, x), b: spokenNumber(lang, b), x: spokenNumber(lang, a) })}
        </span>
      </p>
    </div>
  );
}

/** One step of either representation. Before the first step it shows the question itself. */
export function SignedStep({
  representation,
  form,
  a,
  b,
  state,
  lang,
}: {
  representation: string;
  form: QuestionForm;
  a: number;
  b: number;
  state: SignedState;
  lang: Lang;
}) {
  if (Object.keys(state).length === 0) return <SignedQuestion form={form} a={a} b={b} lang={lang} />;
  if (representation === "sign-pattern") return <SignPattern a={a} b={b} rows={state.rows ?? []} x={state.x} lang={lang} />;
  return (
    <SignRule
      a={a}
      b={b}
      answer={state.mark === "cell" ? state.answer : undefined}
      divisor={state.mark === "cell" ? state.divisor : undefined}
      x={state.x}
      lang={lang}
    />
  );
}

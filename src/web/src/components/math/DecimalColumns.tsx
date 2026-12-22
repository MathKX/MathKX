// specs/061, specs/062: a decimal plus or minus a decimal. The digits of both stand in columns for ones, tenths, and hundredths, the decimal mark
// under the decimal mark; then a 0 fills the place where one number has no digit; and on its last step the help gives the
// sum of every column, with what is carried into it, or the difference, with the digits after an exchange. The service supplies every digit; this only writes them. It is a
// table, so a screen reader reads each digit with its column, and what is carried or exchanged has a named row of its own.
import { Fragment } from "react";
import { localDecimal, translate, type Lang } from "../../i18n";
import { shownDecimal } from "./Decimals";
import { writtenQuestion } from "./MathExpr";

export interface DecimalColumnsState {
  /** The digits of the ones, the tenths, and the hundredths; null where the number has none. */
  first?: (number | null)[];
  second?: (number | null)[];
  /** Only on the step that names the answer. */
  carried?: number[];
  sum?: (number | null)[];
  /** For a difference, on that step too: the first number's digits after the exchanges, null where a digit stays. */
  exchanged?: (number | null)[];
  difference?: (number | null)[];
  x?: string;
  /** The answer without needless zeros, when that differs. */
  shorter?: string;
}

const COLUMNS = ["practice.placeOnes", "practice.placeTenths", "practice.placeHundredths"] as const;

/** One step of the working; before the first step, the question it answers. */
export function DecimalColumnsStep({ form, a, b, state, lang }: { form: "decimal-sum" | "decimal-difference"; a: number; b: number; state: DecimalColumnsState; lang: Lang }) {
  const { first, second, carried, sum, exchanged, difference, x, shorter } = state;
  const question = writtenQuestion(lang, form, a, b);
  const minus = form === "decimal-difference";
  if (!first || !second)
    return (
      <p className="mkx-place__question" data-testid="decimal-question">
        {question}
      </p>
    );
  const mark = lang === "nb" ? "," : ".";
  // A digit that was exchanged is struck out, for the eye; the row above it says what it became.
  const row = (id: string, sign: string, name: string, digits: (number | null)[], replaced?: (number | null)[]) => (
    <tr data-testid={`decimal-${id}`}>
      <th scope="row" className="mkx-decimal__sign">
        <span aria-hidden="true">{sign}</span>
        <span className="mkx-visually-hidden">{name}</span>
      </th>
      {digits.map((digit, i) => (
        <td key={i}>
          {typeof replaced?.[i] === "number" ? <span className="mkx-decimal__struck">{digit}</span> : digit}
          {i === 0 ? <span className="mkx-decimal__mark">{mark}</span> : null}
        </td>
      ))}
    </tr>
  );
  return (
    <div className="mkx-decimal-step" data-testid="decimal-step">
      <table className="mkx-place mkx-decimal" data-testid="decimal-columns">
        <caption className="mkx-visually-hidden">{translate(lang, "a11y.decimalColumns", { question })}</caption>
        <thead>
          <tr>
            <td className="mkx-decimal__sign" />
            {first.map((_, i) => (
              <th key={i} scope="col">
                {translate(lang, COLUMNS[i] ?? COLUMNS[0])}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {carried?.some((n) => n > 0) ? (
            <tr className="mkx-decimal__carried" data-testid="decimal-carried">
              <th scope="row" className="mkx-decimal__sign">
                <span className="mkx-visually-hidden">{translate(lang, "a11y.decimalCarried")}</span>
              </th>
              {carried.map((n, i) => (
                <td key={i}>{n > 0 ? n : null}</td>
              ))}
            </tr>
          ) : null}
          {exchanged ? (
            <tr className="mkx-decimal__carried" data-testid="decimal-exchanged">
              <th scope="row" className="mkx-decimal__sign">
                <span className="mkx-visually-hidden">{translate(lang, "a11y.decimalExchanged")}</span>
              </th>
              {exchanged.map((n, i) => (
                <td key={i}>{n}</td>
              ))}
            </tr>
          ) : null}
          {row("first", "", shownDecimal(lang, a), first, exchanged)}
          {row("second", minus ? "−" : "+", translate(lang, minus ? "a11y.decimalMinus" : "a11y.decimalPlus", { b: shownDecimal(lang, b) }), second)}
          {sum ? row("sum", "=", translate(lang, "a11y.decimalSum"), sum) : null}
          {difference ? row("difference", "=", translate(lang, "a11y.decimalDifference"), difference) : null}
        </tbody>
      </table>
      {x === undefined ? null : (
        <p className="mkx-cuboid__working" data-testid="decimal-solved">
          {/* On a narrow screen the working breaks before an equals sign, and nowhere else. */}
          {[question, `= ${localDecimal(lang, x)}`, ...(shorter === undefined ? [] : [`= ${localDecimal(lang, shorter)}`])].map((part, i) => (
            <Fragment key={i}>
              {i === 0 ? null : " "}
              <span className="mkx-cuboid__total">{part}</span>
            </Fragment>
          ))}
        </p>
      )}
    </div>
  );
}

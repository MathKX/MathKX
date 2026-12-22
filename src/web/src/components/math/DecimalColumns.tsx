// specs/061: a decimal plus a decimal. The digits of both stand in columns for ones, tenths, and hundredths, the decimal mark
// under the decimal mark; then a 0 fills the place where one number has no digit; and on its last step the help gives the
// sum of every column, with what is carried into it. The service supplies every digit; this only writes them. It is a
// table, so a screen reader reads each digit with its column, and what is carried has a row with a name of its own.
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
  x?: string;
  /** The answer without needless zeros, when that differs. */
  shorter?: string;
}

const COLUMNS = ["practice.placeOnes", "practice.placeTenths", "practice.placeHundredths"] as const;

/** One step of the working; before the first step, the question it answers. */
export function DecimalColumnsStep({ a, b, state, lang }: { a: number; b: number; state: DecimalColumnsState; lang: Lang }) {
  const { first, second, carried, sum, x, shorter } = state;
  const question = writtenQuestion(lang, "decimal-sum", a, b);
  if (!first || !second)
    return (
      <p className="mkx-place__question" data-testid="decimal-question">
        {question}
      </p>
    );
  const mark = lang === "nb" ? "," : ".";
  const row = (id: string, sign: string, name: string, digits: (number | null)[]) => (
    <tr data-testid={`decimal-${id}`}>
      <th scope="row" className="mkx-decimal__sign">
        <span aria-hidden="true">{sign}</span>
        <span className="mkx-visually-hidden">{name}</span>
      </th>
      {digits.map((digit, i) => (
        <td key={i}>
          {digit}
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
          {row("first", "", shownDecimal(lang, a), first)}
          {row("second", "+", translate(lang, "a11y.decimalPlus", { b: shownDecimal(lang, b) }), second)}
          {sum ? row("sum", "=", translate(lang, "a11y.decimalSum"), sum) : null}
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

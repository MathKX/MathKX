// specs/067, specs/068: a number times or divided by 10 or 100 in a place value table. The digits of `a` stand on their places; then the help says how
// many places each one `moves`; and on its last step it gives the digits after the move and the answer, `x`. The service
// supplies every digit; this only writes them. It is a table, so a screen reader reads each digit with its place, and the
// arrows have a name in words.
import { Fragment } from "react";
import { localDecimal, translate, type Lang } from "../../i18n";
import { shownDecimal } from "./Decimals";
import { writtenQuestion } from "./MathExpr";

export interface PlaceShiftState {
  /** The highest place in the table: 0 for ones, 1 for tens, and 2 for hundreds. */
  top?: number;
  /** The digits of a, from that place on; null where it has none. */
  first?: (number | null)[];
  /** How many places each digit moves, once that is asked. */
  moves?: number;
  /** Only on the step that names the answer. */
  second?: (number | null)[];
  x?: string;
}

const COLUMNS = ["practice.placeHundreds", "practice.placeTens", "practice.placeOnes", "practice.placeTenths", "practice.placeHundredths"] as const;

/** How each question moves the digits: the arrow, and its name for one place and for two. */
const WAYS = {
  "decimal-shift": ["←", "a11y.placeShiftOne", "a11y.placeShiftTwo"],
  "place-quotient": ["→", "a11y.placeShiftRightOne", "a11y.placeShiftRightTwo"],
} as const;

/** One step of the working; before the first step, the question it answers. */
export function PlaceShiftStep({ form, a, b, state, lang }: { form: keyof typeof WAYS; a: number; b: number; state: PlaceShiftState | undefined; lang: Lang }) {
  const { top, first, moves, second, x } = state ?? {};
  const question = writtenQuestion(lang, form, a, b);
  const [arrow, one, two] = WAYS[form];
  if (top === undefined || !first)
    return (
      <p className="mkx-place__question" data-testid="shift-question">
        {question}
      </p>
    );
  const mark = lang === "nb" ? "," : ".";
  // The zeros before the first digit of 0.07 are not moved; they only show where its places are.
  const leading = first.findIndex((digit) => digit !== null && digit > 0);
  const row = (id: string, sign: string, name: string, digits: (number | null)[]) => (
    <tr data-testid={`shift-${id}`}>
      <th scope="row" className="mkx-decimal__sign">
        <span aria-hidden="true">{sign}</span>
        <span className="mkx-visually-hidden">{name}</span>
      </th>
      {digits.map((digit, i) => (
        <td key={i}>
          {digit}
          {/* The mark stands after the ones, when the number has decimals. */}
          {i === top && typeof digits[i + 1] === "number" ? <span className="mkx-decimal__mark">{mark}</span> : null}
        </td>
      ))}
    </tr>
  );
  return (
    <div className="mkx-decimal-step" data-testid="place-shift-step">
      <table className={`mkx-place mkx-decimal mkx-shift${first.length > 3 ? " mkx-shift--wide" : ""}`} data-testid="place-shift">
        <caption className="mkx-visually-hidden">{translate(lang, "a11y.placeShift", { question })}</caption>
        <thead>
          <tr>
            <td className="mkx-decimal__sign" />
            {first.map((_, i) => (
              <th key={i} scope="col">
                {translate(lang, COLUMNS[i + 2 - top] ?? "practice.placeOnes")}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {row("first", "", shownDecimal(lang, a), first)}
          {moves === undefined ? null : (
            <tr className="mkx-decimal__carried" data-testid="shift-moves">
              <th scope="row" className="mkx-decimal__sign">
                <span className="mkx-visually-hidden">{translate(lang, moves === 1 ? one : two)}</span>
              </th>
              {first.map((digit, i) => (
                <td key={i}>{digit !== null && i >= leading ? <span aria-hidden="true">{arrow.repeat(moves)}</span> : null}</td>
              ))}
            </tr>
          )}
          {second ? row("second", "=", translate(lang, "a11y.placeShiftAnswer"), second) : null}
        </tbody>
      </table>
      {x === undefined ? null : (
        <p className="mkx-cuboid__working" data-testid="shift-solved">
          {/* On a narrow screen the working breaks before an equals sign, and nowhere else. */}
          {[question, `= ${localDecimal(lang, x)}`].map((part, i) => (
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

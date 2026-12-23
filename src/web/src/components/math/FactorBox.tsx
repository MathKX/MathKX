// specs/089: a number outside brackets. The box of spec 088 the other way round: the two terms are in its cells, and the number at
// the side is missing. Under it are the factors of both numbers, as for common factors (specs/025). On the last step the greatest one
// in both lists, `x`, is at the side, and what is left of each term, `first` and `last`, is over it. The service supplies every
// number; this only draws them.
import { translate, type Lang } from "../../i18n";
import { BracketGrid, term } from "./BracketBox";
import { CommonListsStep, type CommonListsState } from "./CommonLists";
import { bracketsText, spokenBrackets, spokenNumber, spokenTerms, spokenX, termsText, xText } from "./MathExpr";

export interface FactorBoxState extends CommonListsState {
  a?: number;
  /** Negative when it is subtracted. */
  b?: number;
  /** What is left before x in the brackets, on the last step. */
  first?: number;
  /** What is left without x, negative when it is subtracted, on the last step. */
  last?: number;
}

/** One step of the working; before the first step, the question's own terms. */
export function FactorBoxStep({ a: askedA, b: askedB, state, lang }: { a: number; b: number; state: FactorBoxState | undefined; lang: Lang }) {
  const { a = askedA, b = askedB, first, last, x } = state ?? {};
  const solved = x === undefined || first === undefined || last === undefined ? undefined : { x, first, last };
  const label = solved
    ? [
        translate(lang, "a11y.bracketBox", { a: spokenNumber(lang, solved.x), t: spokenX(lang, solved.first), c: spokenNumber(lang, solved.last) }),
        translate(lang, "a11y.bracketCell", { t: spokenX(lang, solved.first), n: spokenX(lang, a) }),
        translate(lang, "a11y.bracketCell", { t: spokenNumber(lang, solved.last), n: spokenNumber(lang, b) }),
      ].join(" ")
    : translate(lang, "a11y.factorBox", { t: spokenX(lang, a), n: spokenNumber(lang, b) });
  const columns = [
    { key: "first", over: solved && xText(solved.first), cell: xText(a), fresh: false },
    { key: "last", over: solved && term(solved.last), cell: term(b), fresh: false },
  ];
  return (
    <div className="mkx-distance-step" data-testid="factor-box-step">
      <BracketGrid side={solved ? String(solved.x) : "?"} columns={columns} label={label} />
      {state?.lists ? <CommonListsStep form="common-factor" a={a} b={Math.abs(b)} state={state} lang={lang} /> : null}
      {solved ? (
        <ul className="mkx-cuboid__lines">
          <li className="mkx-cuboid__working" data-testid="factor-box-solved">
            {/* The brackets and minus signs are also said in words, and on a narrow screen the working breaks before the equals sign only. */}
            <span aria-hidden="true">
              <span className="mkx-cuboid__total">{termsText(a, b)}</span> <span className="mkx-cuboid__total">{`= ${bracketsText(solved.x, solved.first, solved.last)}`}</span>
            </span>
            <span className="mkx-visually-hidden">{translate(lang, "a11y.factorSolved", { e: spokenTerms(lang, a, b), b: spokenBrackets(lang, solved.x, solved.first, solved.last) })}</span>
          </li>
        </ul>
      ) : null}
    </div>
  );
}

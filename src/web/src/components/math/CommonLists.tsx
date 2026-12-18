// specs/025: common factors and multiples. The working is two lists: the factors of a and of b, or their multiples up to
// a · b, which the service gives as `lists`, with the numbers they belong to as `of`. On the last step it gives the numbers
// in both lists, `common`, and the answer `x`: the greatest or the least of them. The app only writes them.
import { useId } from "react";
import { translate, type Lang } from "../../i18n";

export type CommonForm = "common-factor" | "common-multiple";

export interface CommonListsState {
  of?: number[];
  lists?: number[][];
  common?: number[];
  x?: number;
}

export const isCommonForm = (form: string | undefined): form is CommonForm => form === "common-factor" || form === "common-multiple";

/** The question in words, as My work and the self-check write it: "Største felles faktor av 12 og 18". */
export const commonText = (lang: Lang, form: CommonForm, a: number, b: number) =>
  translate(lang, form === "common-factor" ? "record.commonFactor" : "record.commonMultiple", { a, b });

/** The lists, one under the other; before the first step, the question they answer. */
export function CommonListsStep({ form, a, b, state, lang }: { form: CommonForm; a: number; b: number; state: CommonListsState; lang: Lang }) {
  const id = useId(); // the same lists may be on the page twice: in the help and in an explanation
  const lists = state.lists ?? [];
  if (lists.length === 0) {
    return (
      <p className="mkx-common-lists__question" data-testid="common-question">
        {commonText(lang, form, a, b)}
      </p>
    );
  }
  const common = new Set(state.common ?? []);
  const label = form === "common-factor" ? "practice.factorsOf" : "practice.multiplesOf";
  const answer = form === "common-factor" ? "practice.greatestInBoth" : "practice.leastInBoth";
  return (
    <div className="mkx-common-lists" data-testid="common-lists">
      {lists.map((list, i) => {
        const n = state.of?.[i] ?? (i === 0 ? a : b);
        return (
          <div key={n} className="mkx-common-lists__row" data-testid="common-list" data-of={n}>
            <p className="mkx-common-lists__label" id={`${id}-${i}`}>
              {translate(lang, label, { n })}
            </p>
            <ul className="mkx-common-lists__numbers" aria-labelledby={`${id}-${i}`}>
              {list.map((m) => {
                const both = common.has(m);
                const isAnswer = state.x === m;
                return (
                  <li
                    key={m}
                    className={
                      isAnswer
                        ? "mkx-common-lists__number mkx-common-lists__answer"
                        : both
                          ? "mkx-common-lists__number mkx-common-lists__common"
                          : "mkx-common-lists__number"
                    }
                    data-testid={isAnswer ? "common-answer" : both ? "common-both" : "common-number"}
                  >
                    {m}
                    {both ? <span className="mkx-visually-hidden">, {translate(lang, isAnswer ? answer : "practice.inBoth")}</span> : null}
                  </li>
                );
              })}
            </ul>
          </div>
        );
      })}
    </div>
  );
}

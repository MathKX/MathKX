// specs/024: the order of operations, a + b · c, a − b · c, and (a + b) · c. The working is one line a step: the question,
// then the question with the part worked first replaced by its value, which the service gives as `first`, then the
// answer `x`, on the last step only. The part worked first is marked on the question's line. The app only writes them.
import { translate, type Lang } from "../../i18n";

export type OrderForm = "plus-times" | "minus-times" | "brackets-times";

export interface OrderStepsState {
  first?: number;
  x?: number;
}

export const isOrderForm = (form: string | undefined): form is OrderForm => form === "plus-times" || form === "minus-times" || form === "brackets-times";

/** The question as mathematics writes it: "3 + 4 · 2", "20 − 4 · 3", or "(3 + 4) · 2". */
export function orderText(form: OrderForm, a: number, b: number, c: number) {
  if (form === "brackets-times") return `(${a} + ${b}) · ${c}`;
  return `${a} ${form === "minus-times" ? "−" : "+"} ${b} · ${c}`;
}

/** The line after the first step: "3 + 8", "20 − 12", or "7 · 2". */
const halfwayText = (form: OrderForm, a: number, c: number, first: number) =>
  form === "brackets-times" ? `${first} · ${c}` : `${a} ${form === "minus-times" ? "−" : "+"} ${first}`;

/** The question in words, for a screen reader, with the brackets said: "3 pluss 4 ganger 2". */
export function spokenOrder(lang: Lang, form: OrderForm, a: number, b: number, c: number) {
  const key = form === "plus-times" ? "practice.spokenPlusTimes" : form === "minus-times" ? "practice.spokenMinusTimes" : "practice.spokenBracketsTimes";
  return translate(lang, key, { a, b, c });
}

function spokenHalfway(lang: Lang, form: OrderForm, a: number, c: number, first: number) {
  if (form === "brackets-times") return translate(lang, "practice.spokenTimesOnly", { a: first, b: c });
  return translate(lang, form === "minus-times" ? "practice.spokenMinusOnly" : "practice.spokenPlusOnly", { a, b: first });
}

/** The question in MathML, the part worked first marked when `mark` is set. */
export function OrderRow({ form, a, b, c, mark = false }: { form: OrderForm; a: number; b: number; c: number; mark?: boolean }) {
  const marked = mark ? "mkx-order-steps__first" : undefined;
  if (form === "brackets-times") {
    return (
      <mrow>
        <mrow className={marked} data-testid={mark ? "order-first" : undefined}>
          <mo>(</mo>
          <mn>{a}</mn>
          <mo>+</mo>
          <mn>{b}</mn>
          <mo>)</mo>
        </mrow>
        <mo>·</mo>
        <mn>{c}</mn>
      </mrow>
    );
  }
  return (
    <mrow>
      <mn>{a}</mn>
      <mo>{form === "minus-times" ? "−" : "+"}</mo>
      <mrow className={marked} data-testid={mark ? "order-first" : undefined}>
        <mn>{b}</mn>
        <mo>·</mo>
        <mn>{c}</mn>
      </mrow>
    </mrow>
  );
}

function Line({ spoken, math, value }: { spoken: string; math: React.ReactNode; value: string }) {
  return (
    <li className="mkx-equation-steps__line" data-testid="order-line" data-line={value}>
      <span aria-hidden="true" data-testid="written">
        <math display="inline">{math}</math>
      </span>
      <span className="mkx-visually-hidden">{spoken}</span>
    </li>
  );
}

export function OrderStepsStep({ form, a, b, c, state, lang }: { form: OrderForm; a: number; b: number; c: number; state: OrderStepsState; lang: Lang }) {
  const { first, x } = state;
  const isEqual = (text: string) => translate(lang, "practice.spokenEqualsValue", { value: text });
  return (
    <ol className="mkx-equation-steps" aria-label={translate(lang, "a11y.orderSteps")} data-testid="order-steps">
      <Line
        value={orderText(form, a, b, c)}
        spoken={spokenOrder(lang, form, a, b, c)}
        math={<OrderRow form={form} a={a} b={b} c={c} mark={first !== undefined} />}
      />
      {first === undefined ? null : (
        <Line
          value={`= ${halfwayText(form, a, c, first)}`}
          spoken={isEqual(spokenHalfway(lang, form, a, c, first))}
          math={
            <mrow>
              <mo>=</mo>
              {form === "brackets-times" ? (
                <>
                  <mn>{first}</mn>
                  <mo>·</mo>
                  <mn>{c}</mn>
                </>
              ) : (
                <>
                  <mn>{a}</mn>
                  <mo>{form === "minus-times" ? "−" : "+"}</mo>
                  <mn>{first}</mn>
                </>
              )}
            </mrow>
          }
        />
      )}
      {x === undefined ? null : (
        <Line
          value={`= ${x}`}
          spoken={isEqual(String(x))}
          math={
            <mrow>
              <mo>=</mo>
              <mn>{x}</mn>
            </mrow>
          }
        />
      )}
    </ol>
  );
}

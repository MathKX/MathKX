// Decimals (specs/061). A question gives them as whole numbers of hundredths, and the service writes one in running text
// with a point, "1.25"; the dictionaries' `translate` sets the language's decimal mark (i18n/index.ts, localDecimal).
import { localDecimal, type Lang } from "../../i18n";
import { mixedText } from "./Fraction";
import type { QuestionForm } from "../../api/types";

/** The forms whose a and b are hundredths. */
export const isDecimalForm = (form: QuestionForm) => form === "decimal-sum" || form === "decimal-difference" || form === "decimal-product" || form === "decimal-quotient" || form === "decimal-shift" || form === "place-quotient" || form === "decimal-round";

/** `value` over a power of ten, as the service writes it: 125 over 100 is "1.25", 30 is "0.3", and 100 is "1". */
export function decimalText(value: number, denominator = 100): string {
  const places = String(denominator).length - 1;
  const digits = String(value).padStart(places + 1, "0");
  const decimals = digits.slice(digits.length - places).replace(/0+$/, "");
  const whole = digits.slice(0, digits.length - places);
  return decimals === "" ? whole : `${whole}.${decimals}`;
}

/**
 * The numbers of a question as its text reads them: decimals for hundredths, a decimal to write as a fraction
 * (specs/066), and a mixed number (specs/070).
 */
export const readNumbers = (form: QuestionForm, a: number, b: number, c?: number) =>
  isDecimalForm(form) ? { a: decimalText(a), b: decimalText(b) } : form === "decimal-fraction" ? { a: decimalText(a, b), b } : form === "mixed-fraction" ? { a: mixedText(a, b, c ?? 1), b } : { a, b };

/** A number of hundredths for the eye, "0,3" or "0.3". */
export const shownDecimal = (lang: Lang, hundredths: number) => localDecimal(lang, decimalText(hundredths));

/** A whole number with a no-break space between its thousands, "50 000", the same in both languages. */
export const spacedNumber = (n: number) => String(n).replace(/\B(?=(\d{3})+$)/g, "\u00a0");

/** A number of kroner (specs/091) or of squares (specs/106), with that space from 10 000 only. */
export const kronerText = (n: number) => (n < 10000 ? String(n) : spacedNumber(n));

/** An answer as its topic writes its numbers: an amount after several years with that space (specs/091, PR 174 review), and an area in small squares (specs/106). */
export const answerText = (form: QuestionForm, value: string) => ((form === "repeated-growth" || form === "area-unit") && /^\d+$/.test(value) ? kronerText(Number(value)) : value);

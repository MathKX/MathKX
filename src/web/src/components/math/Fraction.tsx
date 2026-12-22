// Fractions in text and in mathematics (specs/016). The service writes a fraction in running text as "3/4"; the eye sees
// that, or a stacked fraction in a prompt or figure, and a screen reader hears "3 firedeler" or "3 quarters", because
// "3/4" may be read as a date or as "3 slash 4".
import { translate, type Lang } from "../../i18n";

/**
 * A mixed number, "2 3/4" (specs/070), has a no-break space after its wholes, as the service writes it.
 * With the signs, spaces, and fraction slash the service accepts too, because a check's summary repeats the learner's own text.
 */
const FRACTION = /(?:(\d+)\u00a0)?([-−–]?\d+|\?)\s*[/⁄]\s*(\d+)/g;
/** A number the learner wrote with a hyphen gets a minus sign, as every other number has (specs/015 FR-007). */
const HYPHEN = /(^|\s)-(?=\d)/g;
const NAMED = { from: 2, to: 12 };
/** Hundredths have a name too: percent means hundredths (specs/017). */
const HUNDREDTHS = 100;

/** What follows the number in words: "firedel" or "firedeler". The figures have 2 to 12 parts, and so have the names. */
const partsName = (lang: Lang, bottom: number, one: boolean) => translate(lang, `fraction.${one ? "one" : "many"}.${bottom}`);

/** A fraction in words. With "?" above the line it asks: "hvor mange seksdeler". */
export function fractionWords(lang: Lang, top: string | number, bottom: string | number): string {
  const n = Number(bottom);
  if (n !== HUNDREDTHS && (n < NAMED.from || n > NAMED.to)) return translate(lang, "fraction.over", { top, bottom });
  if (top === "?") return translate(lang, "fraction.howMany", { parts: partsName(lang, n, false) });
  const negative = /^[-−–]/.test(String(top));
  const size = negative ? String(top).slice(1) : String(top);
  return `${negative ? translate(lang, "practice.spokenNegative", { n: size }) : size} ${partsName(lang, n, Number(size) === 1)}`;
}

/** A mixed number as the service writes it, "2 3/4", with a no-break space (specs/070). */
export const mixedText = (wholes: number, top: number, bottom: number) => `${wholes}\u00a0${top}/${bottom}`;

/** A mixed number as a learner types it, "2 3/4", with the no-break space that keeps its wholes and its fraction together (specs/071). */
export const typedMixed = (text: string) => text.replace(/^(\d+)\s+(?=\d+\s*[/⁄])/, "$1\u00a0");

/** And in words, "2 og 3 firedeler", so its wholes are not read as part of the numerator. */
export const mixedWords = (lang: Lang, wholes: string | number, top: string | number, bottom: string | number) => translate(lang, "fraction.mixed", { wholes, rest: fractionWords(lang, top, bottom) });

/** A text from the dictionaries, its fractions written for the eye and in words for a screen reader. */
export function FractionText({ text: raw, lang }: { text: string; lang: Lang }) {
  const text = raw.replace(HYPHEN, "$1−");
  const parts: (string | { written: string; words: string })[] = [];
  let end = 0;
  for (const match of text.matchAll(FRACTION)) {
    const [written, wholes, top = "", bottom = ""] = match;
    parts.push(text.slice(end, match.index), { written, words: wholes === undefined ? fractionWords(lang, top, bottom) : mixedWords(lang, wholes, top, bottom) });
    end = match.index + written.length;
  }
  parts.push(text.slice(end));
  return parts.map((part, i) =>
    typeof part === "string" ? (
      part
    ) : (
      <span key={i}>
        <span aria-hidden="true">{part.written}</span>
        <span className="mkx-visually-hidden">{part.words}</span>
      </span>
    ),
  );
}

/** One fraction in MathML, stacked. "?" is the number the question asks for. */
export function Stacked({ top, bottom }: { top: number | string; bottom: number | string }) {
  return (
    <mfrac>
      {top === "?" ? <mi>?</mi> : <mn>{top}</mn>}
      <mn>{bottom}</mn>
    </mfrac>
  );
}

/** A value as the service writes it, "3/4" or "1", for the eye only: the text beside it says it too. */
export function StackedValue({ value }: { value: string }) {
  const [top = "", bottom] = value.split("/");
  return (
    <math display="inline" aria-hidden="true">
      {bottom === undefined ? <mn>{top}</mn> : <Stacked top={top} bottom={bottom} />}
    </math>
  );
}

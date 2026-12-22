import { nb } from "./nb";
import { en } from "./en";

export type Lang = "nb" | "en";
export const LANGS: readonly Lang[] = ["nb", "en"];
export const LANGUAGE_NAMES: Record<Lang, string> = { nb: "Norsk bokmål", en: "English" };

export type Dictionary = typeof nb;
const dictionaries: Record<Lang, Dictionary> = { nb, en: en as Dictionary };

export type Params = Record<string, string | number | undefined>;

/** Flattens a nested dictionary into dotted keys. */
export function flattenKeys(value: unknown, prefix = ""): string[] {
  if (value === null || typeof value !== "object") return [prefix];
  return Object.entries(value as Record<string, unknown>).flatMap(([k, v]) => flattenKeys(v, prefix ? `${prefix}.${k}` : k));
}

function lookup(dictionary: Dictionary, key: string): string | undefined {
  // Code-keyed namespaces (feedback, explain) hold dotted codes as literal keys: try "namespace" + "the rest" first.
  const dot = key.indexOf(".");
  if (dot > 0) {
    const namespace = (dictionary as Record<string, unknown>)[key.slice(0, dot)];
    const remainder = key.slice(dot + 1);
    if (namespace && typeof namespace === "object" && typeof (namespace as Record<string, unknown>)[remainder] === "string") {
      return (namespace as Record<string, string>)[remainder];
    }
  }
  let node: unknown = dictionary;
  for (const part of key.split(".")) {
    if (node === null || typeof node !== "object" || !(part in (node as Record<string, unknown>))) return undefined;
    node = (node as Record<string, unknown>)[part];
  }
  return typeof node === "string" ? node : undefined;
}

const isDevelopment = import.meta.env.MODE !== "production";

/** A number as mathematics writes it: a negative one has a minus sign (U+2212), not a hyphen (specs/015 FR-007). */
export const formatNumber = (n: number): string => String(n).replace("-", "−");

/**
 * A decimal as the service writes it, "1.25", with the language's decimal mark, "1,25" in Norwegian (specs/061 FR-008). Any
 * other text is left as it is.
 */
export const localDecimal = (lang: Lang, text: string): string => (lang === "nb" && /^[-−]?\d+\.\d+$/.test(text) ? text.replace(".", ",") : text);

/**
 * Resolves a dictionary key with `{name}` placeholders. `{(name)}` puts a negative number in brackets, for a number after
 * an operator: "{a} − {(b)}" gives "4 − (−2)" (specs/015). A missing key throws in development and tests
 * (dictionary parity is a build-time contract) and returns the key with a console error in production.
 */
export function translate(lang: Lang, key: string, params?: Params): string {
  const text = lookup(dictionaries[lang], key);
  if (text === undefined) {
    const message = `Missing dictionary key "${key}" for language "${lang}"`;
    if (isDevelopment) throw new Error(message);
    console.error(message);
    return key;
  }
  return text.replace(/\{(?:(\w+)|\((\w+)\))\}/g, (match, plain?: string, bracketed?: string) => {
    const name = plain ?? bracketed ?? "";
    const value = params?.[name];
    if (value === undefined) return match;
    // What the learner wrote, {text}, is quoted as it is; a decimal from the service gets the language's mark.
    if (typeof value === "string") return name === "text" ? value : localDecimal(lang, value);
    return bracketed && value < 0 ? `(${formatNumber(value)})` : formatNumber(value);
  });
}

const DATE_LOCALES: Record<Lang, string> = { nb: "nb-NO", en: "en-GB" };

/** A date in the selected language's long format, in the browser's time zone ("24. oktober 2026", "24 October 2026"). */
export function formatDate(lang: Lang, iso: string): string {
  return new Intl.DateTimeFormat(DATE_LOCALES[lang], { dateStyle: "long" }).format(new Date(iso));
}

/** Code-keyed lookups (feedback, status, outcome, tag, step texts) share the translate path. */
export function translateCode(lang: Lang, namespace: string, code: string, params?: Params): string {
  return translate(lang, `${namespace}.${code}`, params);
}

// Choosing a question the learner did not choose (specs/005 contracts/selection.md): avoid the variation's last
// eight questions, in either order, using the variation's pool. Pure functions; the store calls them from load().
import type { PoolDto, QuestionForm } from "../api/types";
import type { Delivery, ShownQuestion } from "./observations";

/** How many recent deliveries of a variation a new question avoids (addendum §D). */
export const WINDOW = 8;

/**
 * A question's two numbers regardless of order: `3 + 7` and `7 + 3` are the same question to a learner. A third number
 * (specs/011) tells `2x + 3 = 11` from `2x + 1 = 11`, and a fourth (specs/012) tells `4x + 1 = 2x + 9` from
 * `3x + 1 = x + 9`, so each is part of the key when present. `1/5 + 2/5` and `2/5 + 1/5` are one question again
 * (specs/016), while `5/8 − 2/8` has only one order. `40 %` of 60 and `60 %` of 40 are two questions (specs/017). The
 * mean of 2, 3, and 10 and of 10, 2, and 3 are one question (specs/033, PR 114 review), and so are a box 2 by 3 by 4
 * and one 4 by 2 by 3, the same box standing another way (specs/034, PR 115 review), for its volume or its surface
 * area (specs/035). A bag with 2 red and 3 blue balls and one with 3 red and 2 blue are two questions (specs/057, PR 140
 * review), and so are 4/5 and 5/4 as decimals (specs/066).
 */
export const pairKey = (
  a: number,
  b: number,
  c?: number,
  d?: number,
  form?: QuestionForm,
) =>
  form === "mean" || form === "cuboid-volume" || form === "cuboid-surface"
    ? `${form}(${[a, b, c ?? 0].sort((p, q) => p - q).join(",")})`
    : form === "unlike-fraction-sum" ||
        form === "unlike-fraction-difference" ||
        form === "fraction-product" ||
        form === "fraction-quotient"
      ? pairedKey(a, b, c ?? 0, d ?? 0, form)
      : form === "percent-of"
        ? `${a}%${b}`
        : form === "probability" || form === "fraction-decimal" // 4/5 and 5/4 are two questions
          ? `${a}:${b}`
          : form === "fraction-sum"
            ? `${Math.min(a, b)}/${c}+${Math.max(a, b)}/${c}`
            : d !== undefined
              ? `${a}x+${c ?? 0}=${d}x+${b}`
              : c !== undefined
                ? `${a}x+${c}=${b}`
                : a <= b
                  ? `${a}+${b}`
                  : `${b}+${a}`;

/**
 * specs/022: a/b + c/d and c/d + a/b are one question; a/b − c/d keeps its order. specs/059: a/b · c/d and c/d · a/b are
 * one question, and never the same as their sum. specs/060: a/b : c/d keeps its order.
 */
function pairedKey(
  a: number,
  b: number,
  c: number,
  d: number,
  form:
    | "unlike-fraction-sum"
    | "unlike-fraction-difference"
    | "fraction-product"
    | "fraction-quotient",
) {
  const sign = { "unlike-fraction-sum": "+", "unlike-fraction-difference": "-", "fraction-product": "·", "fraction-quotient": ":" }[form];
  const [first, second] =
    (sign === "+" || sign === "·") && (c < a || (c === a && d < b))
      ? [`${c}/${d}`, `${a}/${b}`]
      : [`${a}/${b}`, `${c}/${d}`];
  return `${first}${sign}${second}`;
}

/** The key of a question as shown or recorded. */
export const questionKey = (q: ShownQuestion) =>
  pairKey(q.a, q.b, q.c, q.d, q.form);

/** The last eight deliveries of one variation, oldest first, by start time and then record order, whatever their outcome. */
export function recentWindow(
  deliveries: Delivery[],
  definitionId: string,
  version: number,
): Delivery[] {
  return deliveries
    .map((d, index) => ({ d, index }))
    .filter(
      ({ d }) =>
        d.instance.definitionId === definitionId &&
        d.instance.version === version,
    )
    .sort((x, y) =>
      x.d.startedAt < y.d.startedAt
        ? -1
        : x.d.startedAt > y.d.startedAt
          ? 1
          : x.index - y.index,
    )
    .slice(-WINDOW)
    .map(({ d }) => d);
}

export type Choice =
  | { kind: "fresh" }
  | { kind: "chosen"; seed: string | null; a: number; b: number }
  | { kind: "exhausted" };

/**
 * Keeps the first draw when it is not recent; otherwise picks, at `seed mod n`, one of the `n` pool questions outside
 * the window (in pool order); when there are none, the pool is exhausted for now and the first draw repeats.
 */
export function choose(
  firstDraw: ShownQuestion & { seed: string | null },
  window: Set<string>,
  pool: PoolDto["questions"],
): Choice {
  if (!window.has(questionKey(firstDraw))) return { kind: "fresh" };
  const outside = pool.filter(
    (q) => !window.has(questionKey({ ...q, form: firstDraw.form })),
  );
  if (outside.length === 0) return { kind: "exhausted" };
  const index = Number(BigInt(firstDraw.seed ?? "0") % BigInt(outside.length));
  const chosen = outside[index]!;
  return { kind: "chosen", seed: chosen.seed, a: chosen.a, b: chosen.b };
}

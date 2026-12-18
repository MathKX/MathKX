// specs/029: units of time. The working is the ladder of units, days at the top and seconds at the bottom, as the service
// gives it in `units` (seconds); the unit asked from, `from`, and the one asked for, `to`, are marked. Then the steps
// between them and the factor, `factor`, with the number times or divided by it; then, on the last step only, the time
// in the new unit, `x`. The service names the units in its texts by language-neutral names, s, min, h, and d, which the
// app writes as words, one or many, in the learner's language. The ladder is a list, and the marks are named in words.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface TimeLadderState {
  units?: number[];
  /** The size of each step on the ladder, from the top, as the service gives it: 24, 60, 60. */
  edges?: number[];
  from?: number;
  to?: number;
  factor?: number;
  x?: number;
}

const NAMES: Record<number, string> = {
  1: "s",
  60: "min",
  3600: "h",
  86400: "d",
};
const KEYS: Record<string, string> = { s: "S", min: "Min", h: "H", d: "D" };

export const isTimeForm = (form: string | undefined) => form === "time-unit";

/** A unit in words, one or many: "time", "timer"; "hour", "hours". The unit is its seconds or its name. */
export const timeWords = (lang: Lang, unit: number | string, count: number) => {
  const name = typeof unit === "number" ? (NAMES[unit] ?? "s") : unit;
  return translate(
    lang,
    `practice.time${count === 1 ? "One" : "Many"}${KEYS[name] ?? "S"}`,
  );
};

/** The question in words: "Hvor mange minutter er 3 timer?". */
export const timeText = (lang: Lang, a: number, b: number, c: number) =>
  translate(lang, "record.timeUnit", {
    a,
    from: timeWords(lang, b, a),
    to: timeWords(lang, c, 2),
  });

/** The values of a ladder's step text, with the units the service names written as words: one, many, and with the numbers. */
export function stepValues(
  lang: Lang,
  code: string,
  values: Record<string, number | string>,
): Record<string, number | string> {
  if (!code.startsWith("explain.timeLadder.")) return values;
  const { from = "s", to = "s", a, x } = values;
  return {
    ...values,
    fromOne: timeWords(lang, from, 1),
    fromMany: timeWords(lang, from, 2),
    toOne: timeWords(lang, to, 1),
    toMany: timeWords(lang, to, 2),
    fromA: timeWords(lang, from, Number(a)),
    toX: timeWords(lang, to, Number(x)),
  };
}

/** The ladder; before the first step, the question it answers. */
export function TimeLadderStep({
  a,
  b,
  c,
  state,
  lang,
}: {
  a: number;
  b: number;
  c: number | undefined;
  state: TimeLadderState;
  lang: Lang;
}) {
  const units = state.units ?? [];
  const from = state.from ?? b;
  const to = state.to ?? c ?? 0;
  if (units.length === 0) {
    return (
      <p className="mkx-ladder__question" data-testid="time-question">
        {timeText(lang, a, from, to)}
      </p>
    );
  }
  const [top, bottom] = [
    units.indexOf(Math.max(from, to)),
    units.indexOf(Math.min(from, to)),
  ];
  const onPath = (i: number) =>
    state.factor !== undefined && i >= top && i < bottom;
  const down = from > to;
  return (
    <div className="mkx-ladder" data-testid="time-ladder">
      <ol
        className="mkx-ladder__steps"
        aria-label={translate(lang, "a11y.timeLadder")}
      >
        {units.map((unit, i) => {
          const mark =
            unit === from
              ? "a11y.ladderFrom"
              : unit === to
                ? "a11y.ladderTo"
                : undefined;
          const next = units[i + 1];
          const edge = state.edges?.[i];
          return (
            <li
              key={unit}
              style={{ marginInlineStart: `${i * 1.5}rem` }}
              className={onPath(i) ? "mkx-ladder__path" : undefined}
            >
              <span
                className={
                  mark
                    ? "mkx-ladder__unit mkx-ladder__marked"
                    : "mkx-ladder__unit"
                }
                data-testid={mark ? "time-marked" : "time-unit"}
              >
                {timeWords(lang, unit, 2)}
                {mark ? (
                  <span className="mkx-visually-hidden">
                    , {translate(lang, mark)}
                  </span>
                ) : null}
              </span>
              {next !== undefined && edge !== undefined ? (
                <span
                  className="mkx-ladder__edge"
                  data-testid={onPath(i) ? "time-edge-on" : "time-edge"}
                >
                  <span aria-hidden="true">{edge}</span>
                  <span className="mkx-visually-hidden">
                    {translate(lang, "a11y.ladderStep", {
                      factor: edge,
                      small: timeWords(lang, next, 2),
                      large: timeWords(lang, unit, 1),
                    })}
                  </span>
                </span>
              ) : null}
            </li>
          );
        })}
      </ol>
      {state.factor !== undefined ? (
        <p className="mkx-ladder__working" data-testid="time-working">
          {state.x !== undefined
            ? `${a}\u00a0${timeWords(lang, from, a)} = ${state.x}\u00a0${timeWords(lang, to, state.x)}`
            : `${a} ${down ? "·" : divisionSign(lang)} ${state.factor}`}
        </p>
      ) : null}
    </div>
  );
}

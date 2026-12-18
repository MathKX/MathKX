// specs/028: units of length. The working is the ladder of units, km at the top and mm at the bottom, as the service gives
// it in `units` (millimetres); the unit asked from, `from`, and the one asked for, `to`, are marked. Then the steps between
// them and the factor, `factor`, with the number times or divided by it, the unit left out, as the factor changes the
// unit; then, on the last step only, the length in the new unit, `x`. The app only writes them.
// The ladder is a list, read in order, and the marks are named in words, so they do not depend on colour.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface UnitLadderState {
  units?: number[];
  from?: number;
  to?: number;
  factor?: number;
  x?: number;
}

const SYMBOLS: Record<number, string> = {
  1: "mm",
  10: "cm",
  100: "dm",
  1000: "m",
  1000000: "km",
};
const NAMES: Record<number, string> = {
  1: "Mm",
  10: "Cm",
  100: "Dm",
  1000: "M",
  1000000: "Km",
};

export const isLengthForm = (form: string | undefined) =>
  form === "length-unit";

/** A unit's symbol, the same in every language: a unit is given as its length in millimetres. */
export const unitSymbol = (unit: number) => SYMBOLS[unit] ?? "";

/** A unit in words, for a screen reader: "3 meter", "3 metres", "1 metre". */
export const unitWords = (lang: Lang, unit: number, count: number) =>
  translate(
    lang,
    `practice.unit${count === 1 ? "One" : "Many"}${NAMES[unit] ?? "M"}`,
  );

/** The question in words, as My work and the self-check write it: "Gjør om 3 m til cm.". */
export const lengthText = (lang: Lang, a: number, b: number, c: number) =>
  translate(lang, "record.lengthUnit", {
    a,
    from: unitSymbol(b),
    to: unitSymbol(c),
  });

/** The ladder; before the first step, the question it answers. */
export function UnitLadderStep({
  a,
  b,
  c,
  state,
  lang,
}: {
  a: number;
  b: number;
  c: number | undefined;
  state: UnitLadderState;
  lang: Lang;
}) {
  const units = state.units ?? [];
  const from = state.from ?? b;
  const to = state.to ?? c ?? 0;
  if (units.length === 0) {
    return (
      <p className="mkx-ladder__question" data-testid="length-question">
        {lengthText(lang, a, from, to)}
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
    <div className="mkx-ladder" data-testid="length-ladder">
      <ol
        className="mkx-ladder__steps"
        aria-label={translate(lang, "a11y.unitLadder")}
      >
        {units.map((unit, i) => {
          const mark =
            unit === from
              ? "a11y.ladderFrom"
              : unit === to
                ? "a11y.ladderTo"
                : undefined;
          const next = units[i + 1];
          return (
            <li
              key={unit}
              style={{ marginInlineStart: `${i * 1.75}rem` }}
              className={onPath(i) ? "mkx-ladder__path" : undefined}
            >
              <span
                className={
                  mark
                    ? "mkx-ladder__unit mkx-ladder__marked"
                    : "mkx-ladder__unit"
                }
                data-testid={mark ? "length-marked" : "length-unit"}
              >
                {unitSymbol(unit)}
                {mark ? (
                  <span className="mkx-visually-hidden">
                    , {translate(lang, mark)}
                  </span>
                ) : null}
              </span>
              {next !== undefined ? (
                <span
                  className="mkx-ladder__edge"
                  data-testid={onPath(i) ? "length-edge-on" : "length-edge"}
                >
                  <span aria-hidden="true">· {unit / next}</span>
                  <span className="mkx-visually-hidden">
                    {translate(lang, "a11y.ladderStep", {
                      factor: unit / next,
                      small: unitSymbol(next),
                      large: unitSymbol(unit),
                    })}
                  </span>
                </span>
              ) : null}
            </li>
          );
        })}
      </ol>
      {state.factor !== undefined ? (
        <p className="mkx-ladder__working" data-testid="length-working">
          {state.x !== undefined
            ? `${a}\u00a0${unitSymbol(from)} = ${state.x}\u00a0${unitSymbol(to)}`
            : `${a} ${down ? "·" : divisionSign(lang)} ${state.factor}`}
        </p>
      ) : null}
    </div>
  );
}

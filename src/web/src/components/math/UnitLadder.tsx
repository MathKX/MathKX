// specs/028: units of length. The working is the ladder of units, km at the top and mm at the bottom, as the service gives
// it in `units` (millimetres); the unit asked from, `from`, and the one asked for, `to`, are marked. Then the steps between
// them and the factor, `factor`, with the number times or divided by it, the unit left out, as the factor changes the
// unit; then, on the last step only, the length in the new unit, `x`. The app only writes them.
// The ladder is a list, read in order, and the marks are named in words, so they do not depend on colour.
// specs/030 and 031: units of volume climb the same ladder from l to ml, and units of mass the ladder t, kg, hg, g, a unit given as its volume in millilitres; `kind` picks
// the symbols, and the questions and step texts are the same as for lengths.
import { translate, type Lang } from "../../i18n";
import { kronerText } from "./Decimals";
import { divisionSign } from "./MultiplicationFigures";

export interface UnitLadderState {
  units?: number[];
  /** The size of each step on the ladder, from the top, as the service gives it (PR 111 review). */
  edges?: number[];
  from?: number;
  to?: number;
  factor?: number;
  x?: number;
}

export type LadderKind = "length" | "volume" | "mass" | "area";

const SYMBOLS: Record<LadderKind, Record<number, string>> = {
  length: { 1: "mm", 10: "cm", 100: "dm", 1000: "m", 1000000: "km" },
  volume: { 1: "ml", 10: "cl", 100: "dl", 1000: "l" },
  mass: { 1: "g", 100: "hg", 1000: "kg", 1000000: "t" },
  area: { 1: "mm²", 10: "cm²", 100: "dm²", 1000: "m²" }, // specs/106: by the side of the square, on a figure of its own
};
const NAMES: Record<LadderKind, Record<number, string>> = {
  length: { 1: "Mm", 10: "Cm", 100: "Dm", 1000: "M", 1000000: "Km" },
  volume: { 1: "Ml", 10: "Cl", 100: "Dl", 1000: "L" },
  mass: { 1: "G", 100: "Hg", 1000: "Kg", 1000000: "T" },
  area: { 1: "SquareMm", 10: "SquareCm", 100: "SquareDm", 1000: "SquareM" },
};

export const isLengthForm = (form: string | undefined) =>
  form === "length-unit";

/** Which ladder a question climbs: specs/030 units of volume, or units of length. */
export const ladderKind = (form: string | undefined): LadderKind =>
  form === "volume-unit" ? "volume" : form === "mass-unit" ? "mass" : "length";

/** A unit's symbol, the same in every language: a unit is given as its length in millimetres. */
export const unitSymbol = (unit: number, kind: LadderKind = "length") =>
  SYMBOLS[kind][unit] ?? "";

/** A unit in words, for a screen reader: "3 meter", "3 metres", "1 metre". */
export const unitWords = (
  lang: Lang,
  unit: number,
  count: number,
  kind: LadderKind = "length",
) =>
  translate(
    lang,
    `practice.unit${count === 1 ? "One" : "Many"}${NAMES[kind][unit] ?? "M"}`,
  );

/** The question in words, as My work and the self-check write it: "Gjør om 3 m til cm.". */
export const lengthText = (
  lang: Lang,
  a: number,
  b: number,
  c: number,
  kind: LadderKind = "length",
) =>
  translate(lang, "record.lengthUnit", {
    a: kind === "area" ? kronerText(a) : a,
    from: unitSymbol(b, kind),
    to: unitSymbol(c, kind),
  });

/** The ladder; before the first step, the question it answers. */
export function UnitLadderStep({
  a,
  b,
  c,
  state,
  lang,
  kind = "length",
}: {
  a: number;
  b: number;
  c: number | undefined;
  state: UnitLadderState;
  lang: Lang;
  kind?: LadderKind;
}) {
  const units = state.units ?? [];
  const from = state.from ?? b;
  const to = state.to ?? c ?? 0;
  if (units.length === 0) {
    return (
      <p className="mkx-ladder__question">
        <span aria-hidden="true" data-testid={`${kind}-question`}>
          {lengthText(lang, a, from, to, kind)}
        </span>
        <span className="mkx-visually-hidden">
          {translate(lang, "practice.spokenLengthUnit", {
            a,
            from: unitWords(lang, from, a, kind),
            to: unitWords(lang, to, 2, kind),
          })}
        </span>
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
    <div className="mkx-ladder" data-testid={`${kind}-ladder`}>
      <ol
        className="mkx-ladder__steps"
        aria-label={translate(
          lang,
          kind === "volume"
            ? "a11y.volumeLadder"
            : kind === "mass"
              ? "a11y.massLadder"
              : "a11y.unitLadder",
        )}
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
              style={{ marginInlineStart: `${i * 1.75}rem` }}
              className={onPath(i) ? "mkx-ladder__path" : undefined}
            >
              <span
                className={
                  mark
                    ? "mkx-ladder__unit mkx-ladder__marked"
                    : "mkx-ladder__unit"
                }
                data-testid={mark ? `${kind}-marked` : `${kind}-unit`}
              >
                {unitSymbol(unit, kind)}
                {mark ? (
                  <span className="mkx-visually-hidden">
                    , {translate(lang, mark)}
                  </span>
                ) : null}
              </span>
              {next !== undefined && edge !== undefined ? (
                <span
                  className="mkx-ladder__edge"
                  data-testid={onPath(i) ? `${kind}-edge-on` : `${kind}-edge`}
                >
                  <span aria-hidden="true">· {edge}</span>
                  <span className="mkx-visually-hidden">
                    {translate(lang, "a11y.ladderStep", {
                      factor: edge,
                      small: unitSymbol(next, kind),
                      large: unitSymbol(unit, kind),
                    })}
                  </span>
                </span>
              ) : null}
            </li>
          );
        })}
      </ol>
      {state.factor !== undefined ? (
        <p className="mkx-ladder__working" data-testid={`${kind}-working`}>
          {state.x !== undefined
            ? `${a}\u00a0${unitSymbol(from, kind)} = ${state.x}\u00a0${unitSymbol(to, kind)}`
            : `${a} ${down ? "·" : divisionSign(lang)} ${state.factor}`}
        </p>
      ) : null}
    </div>
  );
}

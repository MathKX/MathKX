// specs/027: place value. The working is a table with a column for each place of a, thousands to ones, and the digits
// in them, as the service gives them in `places` and `digits`; then the column of the digit asked, `place`, marked; then,
// on the last step only, what it is worth, `x`, under it. The app only writes them. A table is read by a screen reader
// as it is, and the marked column is named in words, so the mark does not depend on colour.
import { translate, type Lang } from "../../i18n";

export interface PlaceTableState {
  places?: number[];
  digits?: number[];
  digit?: number;
  place?: number;
  x?: number;
}

const PLACE_KEYS: Record<number, string> = {
  1000: "practice.placeThousands",
  100: "practice.placeHundreds",
  10: "practice.placeTens",
  1: "practice.placeOnes",
};

/** The question in words, as My work and the self-check write it: "Hva er sifferet 4 verdt i 347?". */
export const placeText = (lang: Lang, a: number, c: number) => translate(lang, "record.placeValue", { a, c });

/** The table; before the first step, the question it answers. */
export function PlaceTableStep({ a, c, state, lang }: { a: number; c: number | undefined; state: PlaceTableState; lang: Lang }) {
  const places = state.places ?? [];
  const digits = state.digits ?? [];
  if (places.length === 0) {
    return (
      <p className="mkx-place__question" data-testid="place-question">
        {placeText(lang, a, c ?? state.digit ?? 0)}
      </p>
    );
  }
  const marked = (p: number) => state.place === p;
  return (
    <table className="mkx-place" data-testid="place-table">
      <caption className="mkx-visually-hidden">{translate(lang, "a11y.placeTable", { a })}</caption>
      <thead>
        <tr>
          {places.map((p) => (
            <th key={p} scope="col" className={marked(p) ? "mkx-place__marked" : undefined} data-testid={marked(p) ? "place-marked" : undefined}>
              {translate(lang, PLACE_KEYS[p] ?? "practice.placeOnes")}
              <span className="mkx-place__unit"> ({p})</span>
              {marked(p) ? <span className="mkx-visually-hidden">, {translate(lang, "a11y.placeMarked")}</span> : null}
            </th>
          ))}
        </tr>
      </thead>
      <tbody>
        <tr>
          {places.map((p, i) => (
            <td key={p} className={marked(p) ? "mkx-place__marked" : undefined} data-testid="place-digit">
              {digits[i]}
            </td>
          ))}
        </tr>
        {state.x !== undefined ? (
          <tr data-testid="place-worth">
            {places.map((p) => (
              <td key={p} className={marked(p) ? "mkx-place__marked mkx-place__worth" : undefined}>
                {marked(p) ? (
                  <>
                    <span className="mkx-visually-hidden">{translate(lang, "a11y.placeWorth")} </span>
                    {state.x}
                  </>
                ) : null}
              </td>
            ))}
          </tr>
        ) : null}
      </tbody>
    </table>
  );
}

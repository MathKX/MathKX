// specs/037: going through one. A table of numbers and prices: what `count` things cost, `price`, and the number asked
// about, `asked`, at a price still unknown; the help adds a row for one thing at its price, `one`, and on its last step
// the price asked about, `x`. The service supplies every number; this only writes them. It is a real table, so a screen
// reader reads its rows and columns as they stand.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface RateState {
  count?: number;
  price?: number;
  asked?: number;
  /** The price of one. */
  one?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

/** One step of the working; before the first step, the question's own numbers. */
export function RateStep({
  a,
  b,
  c,
  state,
  lang,
}: {
  a: number;
  b: number;
  c: number | undefined;
  state: RateState;
  lang: Lang;
}) {
  const count = state.count ?? a;
  const price = state.price ?? b;
  const asked = state.asked ?? c ?? 2;
  const rows: { key: string; count: number; price: string }[] = [
    { key: "given", count, price: `${price} kr` },
    ...(state.one === undefined
      ? []
      : [{ key: "one", count: 1, price: `${state.one} kr` }]),
    {
      key: "asked",
      count: asked,
      price: state.x === undefined ? "?" : `${state.x} kr`,
    },
  ];
  return (
    <div className="mkx-rate-step" data-testid="rate-step">
      <table className="mkx-rate" data-testid="rate-table">
        <caption className="mkx-visually-hidden">
          {translate(lang, "a11y.rateTable")}
        </caption>
        <thead>
          <tr>
            <th scope="col">{translate(lang, "a11y.rateCount")}</th>
            <th scope="col">{translate(lang, "a11y.ratePrice")}</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr
              key={row.key}
              data-testid={`rate-row-${row.key}`}
              className={row.key === "one" ? "mkx-rate__one" : undefined}
            >
              <td>{row.count}</td>
              <td>{row.price}</td>
            </tr>
          ))}
        </tbody>
      </table>
      {state.one !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="rate-working">
          <li className="mkx-cuboid__working">{`${price} ${divisionSign(lang)} ${count} = ${state.one}`}</li>
          {state.x !== undefined ? (
            <li className="mkx-cuboid__working">
              {`${asked} · ${state.one}`}{" "}
              <span className="mkx-cuboid__total">{`= ${state.x} kr`}</span>
            </li>
          ) : null}
        </ul>
      ) : null}
    </div>
  );
}

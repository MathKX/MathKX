// A ten-frame: two rows of five cells. Cell states come from the service ("a", "b", "empty"). Each cell says what it
// holds, so a screen reader can tell the new counters from the part as the eye can (PR 69 review). It is
// hidden text, because NVDA does not read an `aria-label` on a list item (T098).
import { translate, type Lang } from "../../i18n";

export type Cell = "a" | "b" | "empty";

const cellKeys = { a: "a11y.cellFilled", b: "a11y.cellNew", empty: "a11y.cellEmpty" } as const;

export function TenFrame({ cells, lang, label }: { cells: Cell[]; lang: Lang; label?: string }) {
  return (
    <ul className="mkx-ten-frame" aria-label={label ?? translate(lang, "a11y.frame")} data-testid="ten-frame">
      {cells.map((cell, i) => (
        <li key={i} className={`mkx-cell mkx-cell--${cell}`}>
          <span className="mkx-visually-hidden">{`${i + 1}: ${translate(lang, cellKeys[cell])}`}</span>
        </li>
      ))}
    </ul>
  );
}

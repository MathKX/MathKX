// specs/074: a fraction divided by a whole number. One rectangle is the whole: `columns` equal columns, the `shaded` ones the
// fraction. The help then puts the shaded columns in `shares` groups of `group`; or, when they cannot be shared equally, cuts
// the rectangle across into as many rows, which makes `all` the equal parts. On its last step it marks one share, `taken`
// parts, and gives the quotient, `x`, with the fraction in lowest terms, `lowest`, when it can be simplified. The service
// supplies every number; this only draws them. The parts marked have a dot, and the figure is described in words, so its
// colours never carry the meaning alone.
import { Fragment } from "react";
import { translate, type Lang } from "../../i18n";
import { FractionText, fractionWords } from "./Fraction";
import { divisionSign } from "./MultiplicationFigures";
import { ProductGrid, writtenWords } from "./ProductGrid";

export interface SharedGridState {
  columns?: number;
  shaded?: number;
  shares?: number;
  /** From the step that shares the parts as they are. */
  group?: number;
  /** Or from the step that cuts them. */
  all?: number;
  /** Only on the step that names the answer. */
  taken?: number;
  x?: string;
  lowest?: string;
}

/** One step of the working; before the first step, the question's fraction. */
export function SharedGridStep({ a, b, c, state, lang }: { a: number; b: number; c: number; state: SharedGridState | undefined; lang: Lang }) {
  const { columns = b, shaded = a, shares = c, group, all, taken, x, lowest } = state ?? {};
  const solved = taken !== undefined && x !== undefined;
  const sign = divisionSign(lang);
  const label = [
    translate(lang, "a11y.productColumns", { b: columns, a: shaded }),
    ...(group === undefined ? [] : [translate(lang, "a11y.sharedGroups", { c: shares, g: group })]),
    ...(all === undefined ? [] : [translate(lang, "a11y.productRows", { d: shares, n: all })]),
    ...(solved && all !== undefined ? [translate(lang, "a11y.sharedRow", { f: fractionWords(lang, 1, shares) })] : []),
    ...(solved ? [translate(lang, "a11y.productTaken", { e: taken, x: writtenWords(lang, x) })] : []),
  ].join(" ");
  const grid = all === undefined ? { group, first: solved } : { rows: shares, chosen: solved ? 1 : undefined };
  return (
    <div className="mkx-product-step" data-testid="shared-step">
      <ProductGrid columns={columns} shaded={shaded} {...grid} label={label} />
      {group === undefined && all === undefined ? null : (
        <ul className="mkx-cuboid__lines" data-testid="shared-working">
          <li className="mkx-cuboid__working">{all === undefined ? `${shaded} ${sign} ${shares} = ${group}` : translate(lang, "a11y.productAll", { b: columns, d: shares, n: all })}</li>
          {solved ? (
            <li className="mkx-cuboid__working" data-testid="shared-solved">
              {/* On a narrow screen the working breaks before an equals sign, and nowhere else. */}
              {[`${shaded}/${columns} ${sign} ${shares}`, `= ${x}`, ...(lowest === undefined ? [] : [`= ${lowest}`])].map((part, i) => (
                <Fragment key={i}>
                  {i === 0 ? null : " "}
                  <span className="mkx-cuboid__total">
                    <FractionText text={part} lang={lang} />
                  </span>
                </Fragment>
              ))}
            </li>
          ) : null}
        </ul>
      )}
    </div>
  );
}

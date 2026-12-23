// specs/059: a fraction times a fraction. One rectangle is the whole: `columns` equal columns, the `shaded` ones the
// first fraction; the help then cuts it across into `rows`, which makes `all` the equal parts; and on its last step it
// takes the `chosen` rows of the shaded columns, `taken` parts, and gives the product, `x`, with the fraction in lowest
// terms, `lowest`, when it can be simplified. The service supplies every number; this only draws them. The parts taken
// have a dot, and the figure is described in words, so its colours never carry the meaning alone.
import { Fragment } from "react";
import { translate, type Lang } from "../../i18n";
import { FractionText, fractionWords } from "./Fraction";

export interface ProductGridState {
  columns?: number;
  shaded?: number;
  /** From the step that cuts the columns across. */
  rows?: number;
  all?: number;
  /** Only on the step that names the answer. */
  chosen?: number;
  taken?: number;
  x?: string;
  lowest?: string;
}

const LEFT = 58;
const TOP = 40;
const WIDE = 260;
const HIGH = 192;

interface GridProps {
  columns: number;
  shaded: number;
  rows?: number | undefined;
  chosen?: number | undefined;
  /** specs/074: the shaded columns in groups of this many, and whether the first group is the answer. */
  group?: number | undefined;
  first?: boolean;
  label?: string | undefined;
}

/** The rectangle; with `label` an image with that description, without it hidden. */
export function ProductGrid({ columns, shaded, rows = 1, chosen, group, first = false, label }: GridProps) {
  const [wide, high] = [WIDE / columns, HIGH / rows];
  const cells = Array.from({ length: rows * columns }, (_, i) => ({ column: i % columns, row: Math.floor(i / columns) }));
  const role = label === undefined ? { "aria-hidden": true as const } : { role: "img", "aria-label": label };
  return (
    <svg className="mkx-shape mkx-product" viewBox={`0 0 ${LEFT + WIDE + 2} ${TOP + HIGH + 2}`} {...role} data-testid="product-grid" data-values={`${columns} ${shaded} ${rows} ${chosen ?? 0}`}>
      <text className="mkx-product__name" x={LEFT + (shaded * wide) / 2} y={22} textAnchor="middle" data-testid="product-first">
        {`${shaded}/${columns}`}
      </text>
      <path className="mkx-product__span" d={`M ${LEFT + 2} ${TOP - 4} V ${TOP - 10} H ${LEFT + shaded * wide - 2} V ${TOP - 4}`} />
      {cells.map(({ column, row }) => {
        const taken = column < shaded && (group === undefined ? chosen !== undefined && row < chosen : first && column < group);
        const kind = taken ? "taken" : column < shaded ? "shaded" : "plain";
        const [x, y] = [LEFT + column * wide, TOP + row * high];
        return (
          <g key={`${column} ${row}`} data-testid={`product-${kind}`}>
            <rect className={`mkx-product__part mkx-product__part--${kind}`} x={x} y={y} width={wide} height={high} />
            {taken ? <circle className="mkx-product__dot" cx={x + wide / 2} cy={y + high / 2} r={5} /> : null}
          </g>
        );
      })}
      {group === undefined ? null : (
        <path className="mkx-joined__group" data-testid="product-groups" d={Array.from({ length: shaded / group }, (_, i) => `M ${LEFT + (i + 1) * group * wide} ${TOP} v ${HIGH}`).join(" ")} />
      )}
      {chosen === undefined ? null : (
        <g data-testid="product-second">
          <path className="mkx-product__span" d={`M ${LEFT - 4} ${TOP + 2} H ${LEFT - 10} V ${TOP + chosen * high - 2} H ${LEFT - 4}`} />
          <text className="mkx-product__name" x={LEFT - 15} y={TOP + (chosen * high) / 2 + 7} textAnchor="end">
            {`${chosen}/${rows}`}
          </text>
        </g>
      )}
    </svg>
  );
}

/** A fraction the service wrote, "8/15", in words. */
export const writtenWords = (lang: Lang, x: string) => {
  const [top = "", bottom = ""] = x.split("/");
  return fractionWords(lang, top, bottom);
};

export function describeProductGrid(lang: Lang, columns: number, shaded: number, { rows, all, taken, x }: ProductGridState) {
  return [
    translate(lang, "a11y.productColumns", { b: columns, a: shaded }),
    ...(rows === undefined || all === undefined ? [] : [translate(lang, "a11y.productRows", { d: rows, n: all })]),
    ...(taken === undefined || x === undefined ? [] : [translate(lang, "a11y.productTaken", { e: taken, x: writtenWords(lang, x) })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's first fraction. */
export function ProductGridStep({ a, b, c, d, state, lang }: { a: number; b: number; c: number; d: number; state: ProductGridState; lang: Lang }) {
  const { columns = b, shaded = a, rows, all, chosen, x, lowest } = state;
  return (
    <div className="mkx-product-step" data-testid="product-step">
      <ProductGrid columns={columns} shaded={shaded} rows={rows} chosen={chosen} label={describeProductGrid(lang, columns, shaded, state)} />
      {rows === undefined || all === undefined ? null : (
        <ul className="mkx-cuboid__lines" data-testid="product-working">
          <li className="mkx-cuboid__working">{translate(lang, "a11y.productAll", { b: columns, d: rows, n: all })}</li>
          {x === undefined ? null : (
            <li className="mkx-cuboid__working" data-testid="product-solved">
              {/* On a narrow screen the working breaks before an equals sign, and nowhere else. */}
              {[`${a}/${b} · ${c}/${d}`, `= ${x}`, ...(lowest === undefined ? [] : [`= ${lowest}`])].map((part, i) => (
                <Fragment key={i}>
                  {i === 0 ? null : " "}
                  <span className="mkx-cuboid__total">
                    <FractionText text={part} lang={lang} />
                  </span>
                </Fragment>
              ))}
            </li>
          )}
        </ul>
      )}
    </div>
  );
}

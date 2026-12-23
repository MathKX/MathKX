// specs/075: a whole number divided by a fraction, as a bar of `wholes`. The help then cuts every whole into `parts` and marks
// the fraction, `size` of them; and on its last step it puts the parts in groups of that size, `times` whole ones and `rest`
// parts left over, and gives the quotient, `x`, with the fraction in lowest terms, `lowest`, when it can be simplified. `all` is
// how many parts there are, left out while that is still the answer. The service supplies every number; this only draws them.
// The groups are cut with heavy lines and numbered, the parts left over are plain, and the figure is described in words, so
// its colours never carry the meaning alone.
import { Fragment } from "react";
import { translate, type Lang } from "../../i18n";
import { FractionText, fractionWords } from "./Fraction";
import { divisionSign } from "./MultiplicationFigures";
import { writtenWords } from "./ProductGrid";

export interface FitBarState {
  wholes?: number;
  /** From the step that cuts the wholes. */
  parts?: number;
  size?: number;
  all?: number;
  /** Only on the step that names the answer. */
  times?: number;
  rest?: number;
  x?: string;
  lowest?: string;
}

const LEFT = 8;
const TOP = 40;
const WIDE = 304;
const HIGH = 56;
const BELOW = TOP + HIGH;
/** Groups narrower than this are not numbered; the working still says how many there are. */
const NUMBERED = 26;

function Bar({ wholes, parts, size, times, label }: { wholes: number; parts?: number | undefined; size?: number | undefined; times?: number | undefined; label: string }) {
  const whole = WIDE / wholes;
  const part = parts === undefined ? whole : whole / parts;
  const group = size === undefined ? undefined : size * part;
  // The lines between the wholes stop above the numbers.
  const numbered = times !== undefined && group !== undefined && group >= NUMBERED;
  const every = (n: number, wide: number) => Array.from({ length: n }, (_, i) => LEFT + i * wide);
  return (
    <svg className="mkx-shape mkx-product" viewBox={`0 0 ${LEFT * 2 + WIDE} ${BELOW + 38}`} role="img" aria-label={label} data-testid="fit-bar" data-values={`${wholes} ${parts ?? 1} ${times ?? 0}`}>
      <text className="mkx-product__name" x={LEFT + WIDE / 2} y={22} textAnchor="middle" data-testid="fit-whole">
        {wholes}
      </text>
      <path className="mkx-product__span" d={`M ${LEFT + 1} ${TOP - 4} V ${TOP - 10} H ${LEFT + WIDE - 1} V ${TOP - 4}`} />
      <rect className="mkx-area__ground" x={LEFT} y={TOP} width={WIDE} height={HIGH} />
      {/* What is left over stays plain. */}
      <rect className="mkx-area__taken" x={LEFT} y={TOP} width={times === undefined || group === undefined ? WIDE : times * group} height={HIGH} />
      {parts === undefined ? null : <path className="mkx-bar__tick" data-testid="fit-parts" d={every(wholes * parts, part).slice(1).map((x) => `M ${x} ${TOP} v 14`).join(" ")} />}
      <path className="mkx-area__square" data-testid="fit-wholes" d={every(wholes, whole).slice(1).map((x) => `M ${x} ${TOP} v ${numbered ? 22 : HIGH}`).join(" ")} />
      {times === undefined || group === undefined || size === 1 ? null : (
        <path className="mkx-bar__cut" data-testid="fit-groups" d={every(times, group).map((x) => `M ${x + group} ${TOP} v ${HIGH}`).join(" ")} />
      )}
      <rect className="mkx-area__edge" x={LEFT} y={TOP} width={WIDE} height={HIGH} />
      {numbered
        ? every(times, group).map((x, i) => (
            <text key={i} className="mkx-product__name" x={x + group / 2} y={BELOW - 12} textAnchor="middle" data-testid="fit-number">
              {i + 1}
            </text>
          ))
        : null}
      {group === undefined ? null : (
        <g data-testid="fit-piece">
          <path className="mkx-product__span" d={`M ${LEFT + 1} ${BELOW + 5} v 6 H ${LEFT + Math.max(group, 5) - 1} v -6`} />
          <text className="mkx-product__name" x={Math.max(LEFT + group / 2, LEFT + 19)} y={BELOW + 32} textAnchor="middle">
            {`${size}/${parts}`}
          </text>
        </g>
      )}
    </svg>
  );
}

/** One step of the working; before the first step, the whole number. */
export function FitBarStep({ a, b, c, state, lang }: { a: number; b: number; c: number; state: FitBarState | undefined; lang: Lang }) {
  const { wholes = a, parts, size, all, times, rest, x, lowest } = state ?? {};
  const label = [
    translate(lang, "a11y.fitBar", { a: wholes }),
    ...(parts === undefined || size === undefined ? [] : [translate(lang, "a11y.fitBarParts", { c: parts, f: fractionWords(lang, size, parts), b: size })]),
    ...(times === undefined || rest === undefined || x === undefined ? [] : [translate(lang, "a11y.fitBarGroups", { t: times, r: rest, x: x.includes("/") ? writtenWords(lang, x) : x })]),
  ].join(" ");
  return (
    <div className="mkx-product-step" data-testid="fit-step">
      <Bar wholes={wholes} parts={parts} size={size} times={times} label={label} />
      {all === undefined ? null : (
        <ul className="mkx-cuboid__lines" data-testid="fit-working">
          <li className="mkx-cuboid__working">{`${wholes} · ${parts} = ${all}`}</li>
          {x === undefined ? null : (
            <li className="mkx-cuboid__working" data-testid="fit-solved">
              {/* On a narrow screen the working breaks before an equals sign, and nowhere else. */}
              {[`${a} ${divisionSign(lang)} ${b}/${c}`, `= ${x}`, ...(lowest === undefined ? [] : [`= ${lowest}`])].map((part, i) => (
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

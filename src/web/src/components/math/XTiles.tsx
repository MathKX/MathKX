// specs/087: collecting like terms. Every x is a tile and every 1 a smaller one, a row for each term in the order of the question.
// The help puts the rows with x next to each other; when the last term is subtracted its tiles are −x, and pairs of x and −x are
// crossed out; and the last step gives the number before x, `x`. The service supplies every number; this only draws them. A −x tile
// has its minus sign and a broken edge, crossed tiles have a line through them, and the rows are described in words, so colour
// never carries the meaning alone.
import { formatNumber, translate, type Lang } from "../../i18n";
import { UNKNOWN, likeTermsText } from "./MathExpr";

export interface LikeTermsState {
  a?: number;
  b?: number;
  /** Negative when the last term is subtracted. */
  c?: number;
  /** 1 from the step that puts the terms with x together. */
  grouped?: number;
  /** How many pairs of x and −x are crossed out. */
  crossed?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const LABEL = 68; // room for "− 10x" in a wide font
const PITCH = 25;
const TILE = 22;
const HIGH = 26;
const ROW = 36;
const MOST = 10;

/** One step of the working; before the first step, the question's own terms. */
export function LikeTermsStep({ a: askedA, b: askedB, c: askedC, state, lang }: { a: number; b: number; c: number; state: LikeTermsState | undefined; lang: Lang }) {
  const { a = askedA, b = askedB, c = askedC, grouped, crossed = 0, x } = state ?? {};
  const [size, minus] = [Math.abs(c), c < 0];
  const first = { key: "first", text: `${a}${UNKNOWN}`, tiles: a, tile: UNKNOWN };
  const constant = { key: "constant", text: `+ ${b}`, tiles: b, tile: "1" };
  const last = { key: "last", text: `${minus ? "−" : "+"} ${size}${UNKNOWN}`, tiles: size, tile: `${minus ? "−" : ""}${UNKNOWN}` };
  const rows = grouped === undefined ? [first, constant, last] : [first, last, constant];
  const label = [
    translate(lang, `a11y.tiles${minus ? "Minus" : "Plus"}${b === 1 ? "One" : ""}`, { a, b, c: size }),
    ...(grouped === undefined ? [] : [translate(lang, "a11y.tilesGrouped")]),
    ...(crossed === 0 ? [] : [translate(lang, "a11y.tilesCrossed", { n: crossed })]),
    ...(x === undefined || !minus ? [] : [translate(lang, x < 0 ? "a11y.tilesLeftMinus" : "a11y.tilesLeft", { n: Math.abs(x) })]),
  ].join(" ");
  return (
    <div className="mkx-distance-step" data-testid="like-terms-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${LABEL + MOST * PITCH} ${3 * ROW}`} role="img" aria-label={label} data-testid="like-terms-figure">
        {rows.map((row, r) => {
          const top = 4 + r * ROW;
          return (
            <g key={row.key} data-testid="like-terms-row" data-row={row.key}>
              <text className="mkx-distance__km" x={0} y={top + 18}>
                {row.text}
              </text>
              {Array.from({ length: row.tiles }, (_, i) => {
                const left = LABEL + i * PITCH;
                const out = row.key !== "constant" && i < crossed;
                const kept = x !== undefined && row.key !== "constant" && !out;
                return (
                  <g key={i} data-testid={out ? "like-terms-crossed" : kept ? "like-terms-kept" : "like-terms-tile"}>
                    <rect className={kept ? "mkx-distance__part" : "mkx-travel__road"} x={left} y={row.key === "constant" ? top + 4 : top} width={row.key === "constant" ? TILE - 4 : TILE} height={row.key === "constant" ? TILE - 4 : HIGH} strokeDasharray={row.key === "last" && minus ? "4 2" : undefined} />
                    <text className="mkx-tile__text" x={left + (row.key === "constant" ? TILE / 2 - 2 : TILE / 2)} y={top + 18} textAnchor="middle">
                      {row.tile}
                    </text>
                    {out ? <line className="mkx-power-rule__crossed" x1={left - 1} y1={top + HIGH + 1} x2={left + TILE + 1} y2={top - 1} /> : null}
                  </g>
                );
              })}
            </g>
          );
        })}
      </svg>
      {x === undefined ? null : (
        <ul className="mkx-cuboid__lines">
          <li className="mkx-cuboid__working" data-testid="like-terms-solved">
            {/* The minus signs are also said in words, and on a narrow screen the working breaks before the equals sign only. */}
            <span aria-hidden="true">
              <span className="mkx-cuboid__total">{likeTermsText(a, b, c)}</span> <span className="mkx-cuboid__total">{`= ${formatNumber(x)}${UNKNOWN} + ${b}`}</span>
            </span>
            <span className="mkx-visually-hidden">{translate(lang, minus ? "a11y.likeTermsSolvedMinus" : "a11y.likeTermsSolvedPlus", { a, b, c: size, x: x < 0 ? translate(lang, "practice.spokenNegative", { n: -x }) : x })}</span>
          </li>
        </ul>
      )}
    </div>
  );
}

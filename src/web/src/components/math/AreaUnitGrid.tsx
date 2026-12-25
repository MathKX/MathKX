// specs/106: an area in another unit. A square of the larger unit: first its side in that unit, then also in the smaller one, and the
// squares that fill it, which are too small to draw one by one when there are 10 000, so one corner is split instead. Under it the
// working so far. The service supplies every number; this only draws them, and describes the square in words.
import { translate, type Lang } from "../../i18n";
import { kronerText } from "./Decimals";
import { divisionSign } from "./MultiplicationFigures";
import { unitSymbol } from "./UnitLadder";

export interface AreaUnitState {
  /** The side of the square in the smaller unit. */
  side?: number;
  /** How many of the smaller squares fill it. */
  squares?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const SIZE = 200;
const LEFT = 104;
const TOP = 30;
const PARTS = 10;

/** The lines that split a square into ten by ten. */
const split = (size: number) => Array.from({ length: PARTS - 1 }, (_, i) => ((i + 1) * size) / PARTS).map((at) => `M ${at} 0 V ${size} M 0 ${at} H ${size}`).join(" ");

/** One step of the working; before the first step, the square alone. */
export function AreaUnitStep({ a, b, c, state, lang }: { a: number; b: number; c: number; state: AreaUnitState | undefined; lang: Lang }) {
  const { side, squares, x } = state ?? {};
  const [large, small] = [Math.max(b, c), Math.min(b, c)];
  const [big, bigSide] = [unitSymbol(large, "area"), `1\u00a0${unitSymbol(large)}`];
  const smallSide = side === undefined ? undefined : `${side}\u00a0${unitSymbol(small)}`;
  const corner = squares !== undefined && side !== undefined && side > PARTS;
  const label = [
    translate(lang, "a11y.areaUnitSquare", { big, s: smallSide === undefined ? bigSide : `${bigSide} = ${smallSide}` }),
    ...(squares === undefined || corner || side === undefined ? [] : [translate(lang, "a11y.areaUnitSplit", { f: side })]),
  ].join(" ");
  const lines: [string, string][] = [
    ...(squares === undefined || side === undefined ? [] : [[`${side} · ${side}`, `= ${kronerText(squares)}`] as [string, string]]),
    ...(squares === undefined || x === undefined
      ? []
      : ([
          [`${kronerText(a)}\u00a0${b > c ? "·" : divisionSign(lang)}\u00a0${kronerText(squares)}`, `= ${kronerText(x)}`],
          [`${kronerText(a)}\u00a0${unitSymbol(b, "area")}`, `= ${kronerText(x)}\u00a0${unitSymbol(c, "area")}`],
        ] as [string, string][])),
  ];
  return (
    <div className="mkx-distance-step" data-testid="area-unit-step">
      <svg className="mkx-shape mkx-area-unit" viewBox={`0 0 ${LEFT + SIZE + 8} ${TOP + SIZE + 6}`} role="img" aria-label={label} data-testid="area-unit-figure">
        <g transform={`translate(${LEFT} ${TOP})`}>
          <rect className="mkx-shape__face" width={SIZE} height={SIZE} />
          {squares === undefined ? null : <path className="mkx-area-unit__grid" d={split(SIZE)} data-testid="area-unit-grid" />}
          {corner ? <path className="mkx-area-unit__corner" d={split(SIZE / PARTS)} data-testid="area-unit-corner" /> : null}
          <rect className="mkx-shape__edge" width={SIZE} height={SIZE} />
        </g>
        <text className="mkx-shape__length" x={LEFT + SIZE / 2} y={TOP - 10} textAnchor="middle" data-testid="area-unit-side">
          {smallSide === undefined ? bigSide : `${bigSide} = ${smallSide}`}
        </text>
        <text className="mkx-shape__length" x={LEFT - 8} y={TOP + SIZE / 2 + 6} textAnchor="end">
          {smallSide ?? bigSide}
        </text>
        <g className="mkx-shape__areas">
          <text x={LEFT + SIZE / 2} y={TOP + SIZE / 2 + 7} textAnchor="middle">
            {`1\u00a0${big}`}
          </text>
        </g>
      </svg>
      {corner ? <p data-testid="area-unit-note">{translate(lang, "a11y.areaUnitCorner", { middle: unitSymbol(large / PARTS, "area"), small: unitSymbol(small, "area") })}</p> : null}
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines">
          {lines.map(([question, result]) => (
            <li key={question} className="mkx-cuboid__working">
              {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
              <span className="mkx-cuboid__total">{question}</span> <span className="mkx-cuboid__total">{result}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

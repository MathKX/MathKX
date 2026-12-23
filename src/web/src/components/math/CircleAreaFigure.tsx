// specs/077: the area of a circle. The help shows the circle with its diameter, or its radius; finds the radius from a
// diameter, `radius`; then cuts the circle into equal pieces and lays them side by side, almost a rectangle as high as the
// radius and as long as half the circumference, `half`; and on its last step gives the area, `x`. The service supplies every
// number; this only draws them, always the same size. The pieces point up and down in turn, as well as being of two colours,
// and the figure is described in words, so its colour never carries the meaning alone.
import { localDecimal, translate, type Lang } from "../../i18n";
import { CircleFigure } from "./CircleFigure";
import { divisionSign } from "./MultiplicationFigures";

export interface CircleAreaState {
  diameter?: number;
  radius?: number;
  /** Half the circumference in cm, from the step that lays the pieces side by side. */
  half?: string;
  /** Only on the step that names the answer. */
  x?: string;
}

const R = 48;
const PIECES = 16;
const TURN = Math.PI / PIECES;
/** Half the width of a piece's outer edge, and the height of its straight sides. */
const HALF = R * Math.sin(TURN);
const SIDE = R * Math.cos(TURN);
const LEFT = 66;
const LONG = (PIECES + 1) * HALF;
const WIDE = LEFT + LONG + 8;
const CENTRE = { x: WIDE / 2, y: R + 5 };
/** The line the pieces that point down stand on. */
const FLOOR = 2 * R + 26 + SIDE;

const at = (turns: number) => `${CENTRE.x + R * Math.cos(turns)} ${CENTRE.y + R * Math.sin(turns)}`;
const face = (upper: boolean) => `mkx-product__part ${upper ? "mkx-product__part--shaded" : "mkx-product__part--plain"}`;

/** The circle cut into pieces, and the pieces side by side: those of its upper half point down, and the rest up between them. */
function Pieces({ radius, half, label, lang }: { radius: number; half: string; label: string; lang: Lang }) {
  const pieces = Array.from({ length: PIECES }, (_, i) => i);
  return (
    <svg className="mkx-shape mkx-circle-area" viewBox={`0 0 ${WIDE} ${FLOOR + 38}`} role="img" aria-label={label} data-testid="circle-pieces" data-values={`${radius} ${half}`}>
      {pieces.map((i) => (
        <path key={`cut-${i}`} className={face(i >= PIECES / 2)} d={`M ${CENTRE.x} ${CENTRE.y} L ${at(2 * TURN * i)} A ${R} ${R} 0 0 1 ${at(2 * TURN * (i + 1))} Z`} />
      ))}
      {pieces.map((i) => {
        const x = LEFT + (i + 1) * HALF;
        const upper = i % 2 === 0;
        const [tip, edge] = upper ? [FLOOR, FLOOR - SIDE] : [FLOOR - SIDE, FLOOR];
        return <path key={`laid-${i}`} className={face(upper)} d={`M ${x} ${tip} L ${x - HALF} ${edge} A ${R} ${R} 0 0 ${upper ? 1 : 0} ${x + HALF} ${edge} Z`} data-testid="circle-piece" />;
      })}
      <path className="mkx-product__span" d={`M ${LEFT - 6} ${FLOOR - SIDE} h -6 V ${FLOOR} h 6 M ${LEFT + HALF} ${FLOOR + 8} v 7 H ${LEFT + LONG} v -7`} />
      <text className="mkx-shape__length" x={LEFT - 15} y={FLOOR - SIDE / 2 + 5} textAnchor="end" data-testid="circle-pieces-height">
        {`${radius} cm`}
      </text>
      <text className="mkx-shape__length" x={LEFT + (LONG + HALF) / 2} y={FLOOR + 32} textAnchor="middle" data-testid="circle-pieces-length">
        {`${localDecimal(lang, half)} cm`}
      </text>
    </svg>
  );
}

/** One step of the working; before the first step, the question's own circle. */
export function CircleAreaStep({ a, b, state, lang }: { a: number; b: number; state: CircleAreaState | undefined; lang: Lang }) {
  const { diameter = b === 2 ? undefined : a, radius = b === 2 ? a : undefined, half, x } = state ?? {};
  const label = [
    diameter === undefined ? translate(lang, "a11y.circleRadius", { r: radius ?? a }) : translate(lang, "a11y.circleDiameter", { d: diameter }),
    ...(diameter === undefined || radius === undefined ? [] : [translate(lang, "a11y.circleAreaRadius", { r: radius })]),
    ...(half === undefined || radius === undefined ? [] : [translate(lang, "a11y.circleAreaPieces", { h: half, r: radius })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.circleAreaSolved", { x })]),
  ].join(" ");
  const lines = [
    ...(diameter === undefined || radius === undefined ? [] : [[`${diameter} ${divisionSign(lang)} 2`, `= ${radius}`]]),
    ...(half === undefined || radius === undefined ? [] : [[`${localDecimal(lang, "3.14")} · ${radius}`, `= ${localDecimal(lang, half)}`]]),
    ...(x === undefined || half === undefined || radius === undefined ? [] : [[`${localDecimal(lang, half)} · ${radius}`, `= ${localDecimal(lang, x)}`]]),
  ];
  return (
    <div className="mkx-circle-step" data-testid="circle-area-step">
      {half === undefined || radius === undefined ? <CircleFigure length={radius ?? a} radius={radius !== undefined} label={label} /> : <Pieces radius={radius} half={half} label={label} lang={lang} />}
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines" data-testid="circle-area-working">
          {lines.map(([question, result], i) => (
            <li key={question} className="mkx-cuboid__working" data-testid={x !== undefined && i === lines.length - 1 ? "circle-area-solved" : undefined}>
              {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
              <span className="mkx-cuboid__total">{question}</span> <span className="mkx-cuboid__total">{result}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

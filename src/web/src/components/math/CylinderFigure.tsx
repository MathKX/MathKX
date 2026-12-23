// specs/079: the volume of a cylinder. The question draws it seen a little from above, with its height and the radius or the
// diameter of its top, which is as large as its bottom. The help finds the radius from a diameter, `radius`; then marks the
// lowest layer, 1 cm high, with the area of the bottom, `bottom`; and on its last step gives the volume, `x`. The service supplies
// every number; this only draws them, the cylinder always the same size and the layer
// its share of it, and describes the figure in words, so its colour never carries the
// meaning alone.
import { localDecimal, translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface CylinderState {
  diameter?: number;
  radius?: number;
  height?: number;
  /** The area of the bottom in cm², from the step that finds it. */
  bottom?: string;
  /** Only on the step that names the answer. */
  x?: string;
}

const RX = 62;
const RY = 20;
const X = 10 + RX;
const TOP = 34 + RY;
const HIGH = 96;
const FLOOR = TOP + HIGH;
const RIGHT = X + RX + 16;

/** The part of the cylinder between two heights: down its left side, round the front of its bottom, and up again. */
const side = (top: number, floor: number) => `M ${X - RX} ${top} V ${floor} A ${RX} ${RY} 0 0 0 ${X + RX} ${floor} V ${top} A ${RX} ${RY} 0 0 1 ${X - RX} ${top} Z`;

export function CylinderFigure({ length, height, radius = false, layer = false, label }: { length: number; height: number; radius?: boolean; layer?: boolean; label?: string }) {
  const role = label === undefined ? { "aria-hidden": true as const } : { role: "img", "aria-label": label };
  // The layer is 1 cm of the height, so that as many of it as the height says fill the cylinder.
  const thick = HIGH / height;
  return (
    <svg className="mkx-shape mkx-cylinder" viewBox={`0 0 ${RIGHT + 72} ${FLOOR + RY + 6}`} {...role} data-testid="cylinder-figure" data-values={`${radius ? "radius" : "diameter"} ${length} ${height}`}>
      <path className="mkx-cuboid__front" d={side(TOP, FLOOR)} />
      {layer ? <path className="mkx-cuboid__layer" d={side(FLOOR - thick, FLOOR)} data-testid="cylinder-layer" data-share={`1/${height}`} /> : null}
      <path className="mkx-shape__edge" fill="none" d={`M ${X - RX} ${TOP} V ${FLOOR} A ${RX} ${RY} 0 0 0 ${X + RX} ${FLOOR} V ${TOP}`} />
      {layer ? <path className="mkx-shape__edge" fill="none" d={`M ${X - RX} ${FLOOR - thick} A ${RX} ${RY} 0 0 0 ${X + RX} ${FLOOR - thick}`} /> : null}
      <ellipse className="mkx-cuboid__top" cx={X} cy={TOP} rx={RX} ry={RY} />
      <ellipse className="mkx-shape__edge" cx={X} cy={TOP} rx={RX} ry={RY} fill="none" />
      <line className="mkx-circle__length" x1={radius ? X : X - RX} y1={TOP} x2={X + RX} y2={TOP} />
      <circle className="mkx-shape__dot" cx={X} cy={TOP} r={3.5} />
      <text className="mkx-shape__length" x={radius ? X + RX / 2 : X} y={TOP - RY - 9} textAnchor="middle" data-testid="cylinder-length">
        {`${length} cm`}
      </text>
      <path className="mkx-product__span" d={`M ${RIGHT - 7} ${TOP} h 7 V ${FLOOR} h -7`} />
      <text className="mkx-shape__length" x={RIGHT + 8} y={(TOP + FLOOR) / 2 + 5} data-testid="cylinder-height">
        {`${height} cm`}
      </text>
    </svg>
  );
}

/** One step of the working; before the first step, the question's own cylinder. */
export function CylinderStep({ a, b, c, state, lang }: { a: number; b: number; c: number; state: CylinderState | undefined; lang: Lang }) {
  const { diameter = c === 2 ? undefined : a, radius = c === 2 ? a : undefined, height = b, bottom, x } = state ?? {};
  const label = [
    diameter === undefined ? translate(lang, "a11y.cylinderRadius", { r: radius ?? a, h: height }) : translate(lang, "a11y.cylinderDiameter", { d: diameter, h: height }),
    ...(diameter === undefined || radius === undefined ? [] : [translate(lang, "a11y.cylinderRadiusFound", { r: radius })]),
    ...(bottom === undefined ? [] : [translate(lang, "a11y.cylinderBottom", { g: bottom })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.cylinderSolved", { x })]),
  ].join(" ");
  const lines = [
    ...(diameter === undefined || radius === undefined ? [] : [[`${diameter} ${divisionSign(lang)} 2`, `= ${radius}`]]),
    ...(bottom === undefined || radius === undefined ? [] : [[`${localDecimal(lang, "3.14")} · ${radius} · ${radius}`, `= ${localDecimal(lang, bottom)}`]]),
    ...(x === undefined || bottom === undefined ? [] : [[`${localDecimal(lang, bottom)} · ${height}`, `= ${localDecimal(lang, x)}`]]),
  ];
  return (
    <div className="mkx-circle-step" data-testid="cylinder-step">
      <CylinderFigure length={radius ?? a} height={height} radius={radius !== undefined} layer={bottom !== undefined} label={label} />
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines" data-testid="cylinder-working">
          {lines.map(([question, result], i) => (
            <li key={question} className="mkx-cuboid__working" data-testid={x !== undefined && i === lines.length - 1 ? "cylinder-solved" : undefined}>
              {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
              <span className="mkx-cuboid__total">{question}</span> <span className="mkx-cuboid__total">{result}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

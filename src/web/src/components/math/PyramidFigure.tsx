// specs/107: the volume of a pyramid. It is drawn from the side and a little from above, with its height as a dashed line from the top to
// the middle of its base. The help marks the base with its area, `base`; then draws the box with the same base and height, `box`; and on
// its last step gives a third of that, `x`. The service supplies every number; this only draws them, roughly in proportion, and
// describes the pyramid in words, so the drawing never carries the meaning alone.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface PyramidState {
  /** The area of the base in cm². */
  base?: number;
  /** The volume of the box around the pyramid. */
  box?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

type Point = [number, number];

const LONG = 150;
/** How far the back edge of a square base lies to the right of the front one, and above it. */
const BACK: Point = [75, 48];
const LEFT = 104;
const RIGHT = 122;
const TOP = 12;
const UNDER = 36;

const within = (n: number, low: number, high: number) => Math.min(Math.max(n, low), high);
const path = (...points: Point[]) => `M ${points.map((p) => p.join(" ")).join(" L ")}`;

/** With `marked`, its base is shaded; with `boxed`, the box around it is drawn; with `label` an image with that description, without it hidden. */
export function PyramidFigure({ a, b, c, marked = false, boxed = false, label }: { a: number; b: number; c: number; marked?: boolean; boxed?: boolean; label?: string }) {
  const role = label === undefined ? { "aria-hidden": true as const } : { role: "img", "aria-label": label };
  // A very narrow base, or a very low or high pyramid, is drawn less so, to leave room for what the help marks.
  const deep = within(b / a, 0.4, 1);
  const [across, up] = [BACK[0] * deep, BACK[1] * deep];
  const high = LONG * within(c / a, 0.75, 1.2);
  const floor = TOP + high + up;
  const corners: [Point, Point, Point, Point] = [[0, floor], [LONG, floor], [LONG + across, floor - up], [across, floor - up]];
  const [front, right, farRight, farLeft] = corners;
  const middle: Point = [(LONG + across) / 2, floor - up / 2];
  const apex: Point = [middle[0], middle[1] - high];
  const over = ([x, y]: Point): Point => [x, y - high];
  return (
    <svg className="mkx-shape mkx-cuboid" viewBox={`${-LEFT} 0 ${LEFT + LONG + RIGHT} ${floor + UNDER}`} {...role} data-testid="pyramid-figure" data-sides={`${a} ${b} ${c}`}>
      <path className="mkx-cuboid__front" d={`${path(front, right, apex)} Z`} />
      <path className="mkx-cuboid__side" d={`${path(right, farRight, apex)} Z`} />
      {marked ? <path className="mkx-cuboid__layer" d={`${path(...corners)} Z`} data-testid="pyramid-base" /> : null}
      {boxed ? (
        <g data-testid="pyramid-box">
          <path className="mkx-pyramid__box" d={`${path(...(corners.map(over) as Point[]))} Z`} />
          {corners.map((corner) => (
            <path key={corner.join(" ")} className="mkx-pyramid__box" d={path(corner, over(corner))} />
          ))}
        </g>
      ) : null}
      <path className="mkx-pyramid__hidden" d={path(front, farLeft, farRight)} />
      <path className="mkx-pyramid__hidden" d={path(farLeft, apex)} />
      <path className="mkx-pyramid__hidden" d={path(apex, middle)} />
      <circle className="mkx-shape__dot" cx={middle[0]} cy={middle[1]} r={3} />
      <path className="mkx-shape__edge" d={`${path(front, right, apex)} Z ${path(right, farRight, apex)}`} />
      <path className="mkx-product__span" d={`M -8 ${apex[1]} h -7 V ${middle[1]} h 7`} />
      <text className="mkx-shape__length" x={-22} y={(apex[1] + middle[1]) / 2 + 6} textAnchor="end" data-testid="pyramid-height">
        {`${c}\u00a0cm`}
      </text>
      <text className="mkx-shape__length" x={LONG / 2} y={floor + 26} textAnchor="middle" data-testid="pyramid-length">
        {`${a}\u00a0cm`}
      </text>
      <text className="mkx-shape__length" x={LONG + across / 2 + 10} y={floor - up / 2 + 16} data-testid="pyramid-width">
        {`${b}\u00a0cm`}
      </text>
    </svg>
  );
}

/** One step of the working; before the first step, the question's own pyramid. */
export function PyramidStep({ a, b, c, state, lang }: { a: number; b: number; c: number; state: PyramidState | undefined; lang: Lang }) {
  const { base, box, x } = state ?? {};
  const label = [
    translate(lang, "a11y.pyramid", { a, b, c }),
    ...(base === undefined ? [] : [translate(lang, "a11y.pyramidBase", { g: base })]),
    ...(box === undefined ? [] : [translate(lang, "a11y.pyramidBox", { p: box })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.pyramidSolved", { x })]),
  ].join(" ");
  const lines: [string, string][] = [
    ...(base === undefined ? [] : [[`${a} · ${b}`, `= ${base}`] as [string, string]]),
    ...(base === undefined || box === undefined ? [] : [[`${base} · ${c}`, `= ${box}`] as [string, string]]),
    ...(box === undefined || x === undefined ? [] : [[`${box} ${divisionSign(lang)} 3`, `= ${x}`] as [string, string]]),
  ];
  return (
    <div className="mkx-cuboid-step" data-testid="pyramid-step">
      <PyramidFigure a={a} b={b} c={c} marked={base !== undefined} boxed={box !== undefined} label={label} />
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

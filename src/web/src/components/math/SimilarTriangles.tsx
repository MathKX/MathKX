// specs/099: sides of similar triangles. The question draws the two, always with the same shape and only the larger one larger; the
// sides at the bottom match, and so do those on the right, where the second has a "?". The help marks the pair that is known, finds how
// many times as long the one is, and on its last step puts in the side asked for. The service supplies every number; this only draws
// them. The triangles are not to scale, and are described in words.
import { localDecimal, translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface SimilarState {
  a?: number;
  b?: number;
  c?: number;
  /** From the second step: how many times as long the sides of the larger triangle are, "3" or "1.5". */
  times?: string;
  /** Only on the step that names the answer. */
  x?: number;
}

/** How wide the two are drawn, and the room for the length on the right of each. */
const WIDE = { small: 70, large: 112 } as const;
const ROOM = 60;
/** Where the top is, from the left, and how high it is, as shares of the width. */
const TOP = 0.35;
const HIGH = 0.85;
const FLOOR = WIDE.large * HIGH + 6;

function Triangle({ left, wide, base, right, marked }: { left: number; wide: number; base: string; right: string; marked: boolean }) {
  const [top, end] = [FLOOR - wide * HIGH, left + wide];
  return (
    <g data-testid="similar-triangle">
      <path className="mkx-cuboid__front" d={`M ${left} ${FLOOR} H ${end} L ${left + wide * TOP} ${top} Z`} />
      <path className="mkx-shape__edge" d={`M ${left} ${FLOOR} H ${end} L ${left + wide * TOP} ${top} Z`} />
      {marked ? <line className="mkx-shape__edge--marked" x1={left} y1={FLOOR} x2={end} y2={FLOOR} data-testid="similar-marked" /> : null}
      <text className="mkx-shape__length" x={left + wide / 2} y={FLOOR + 21} textAnchor="middle" data-testid="similar-length">
        {base}
      </text>
      <text className="mkx-shape__length" x={left + (wide * (1 + TOP)) / 2 + 9} y={(FLOOR + top) / 2} data-testid="similar-length">
        {right}
      </text>
    </g>
  );
}

export function SimilarFigure({ a, b, c, x, marked = false, label }: { a: number; b: number; c: number; x?: number | undefined; marked?: boolean; label?: string }) {
  const role = label === undefined ? { "aria-hidden": true as const } : { role: "img", "aria-label": label };
  const [first, second] = c > a ? [WIDE.small, WIDE.large] : [WIDE.large, WIDE.small];
  return (
    <svg className="mkx-shape mkx-similar" viewBox={`0 0 ${8 + WIDE.small + WIDE.large + 2 * ROOM} ${FLOOR + 28}`} {...role} data-testid="similar-figure" data-values={`${a} ${b} ${c}`}>
      <Triangle left={4} wide={first} base={`${a} cm`} right={`${b} cm`} marked={marked} />
      <Triangle left={4 + first + ROOM} wide={second} base={`${c} cm`} right={x === undefined ? "?" : `${x} cm`} marked={marked} />
    </svg>
  );
}

/** One step of the working; before the first step, the question's own triangles. */
export function SimilarStep({ a: askedA, b: askedB, c: askedC, state, lang }: { a: number; b: number; c: number; state: SimilarState | undefined; lang: Lang }) {
  const { a = askedA, b = askedB, c = askedC, times, x } = state ?? {};
  const [marked, grows, sign] = [state !== undefined, c > a, `\u00a0${divisionSign(lang)}\u00a0`];
  const k = times === undefined ? undefined : localDecimal(lang, times);
  const label = [
    translate(lang, "a11y.similarGiven", { a, b, c }),
    ...(marked ? [translate(lang, "a11y.similarPair", { a, c })] : []),
    ...(k === undefined ? [] : [translate(lang, grows ? "a11y.similarUp" : "a11y.similarDown", { k })]),
    x === undefined ? translate(lang, "a11y.similarAsked", { b }) : translate(lang, "a11y.similarSolved", { b, x }),
  ].join(" ");
  const lines = [
    ...(k === undefined ? [] : [`${grows ? c : a}${sign}${grows ? a : c} = ${k}`]),
    ...(k === undefined || x === undefined ? [] : [`${b}${grows ? " · " : sign}${k} = ${x}`]),
  ];
  return (
    <div className="mkx-distance-step" data-testid="similar-triangles-step">
      <SimilarFigure a={a} b={b} c={c} x={x} marked={marked} label={label} />
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines">
          {lines.map((line, i) => (
            <li key={line} className={`mkx-cuboid__working${i === 1 ? " mkx-cuboid__total" : ""}`}>
              {line}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

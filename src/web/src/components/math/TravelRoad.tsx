// specs/080: the time from a distance and a speed. The whole road, `distance` km, lies under a bracket; the help then marks the
// first `hour` on it, as many km as the speed; and on its last step cuts the road into `whole` hours, with the `rest` in km when
// half an hour is left, and gives the time, `x`. The service supplies every number; this only draws them. The half hour is
// dashed as well as of another colour, and the road is described in words, so its colour never carries the meaning alone.
import { localDecimal, translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface TravelState {
  distance?: number;
  speed?: number;
  /** The km of the first hour, from the step that marks it. */
  hour?: number;
  /** The whole hours, and the km left after them. */
  whole?: number;
  rest?: number;
  /** Only on the step that names the answer. */
  x?: string;
}

const WIDTH = 300;
/** Room at each end, so the hour under the road's first and last mark stays inside the figure. */
const SIDE = 18;
const BRACKET = 34;
const ROAD = 44;
const HIGH = 46;
const TICK = ROAD + HIGH + 6;
const HOURS = TICK + 18;

/** One step of the working; before the first step, the question's own numbers. */
export function TravelStep({ a, b, state, lang }: { a: number; b: number; state: TravelState | undefined; lang: Lang }) {
  const { distance = a, speed = b, hour, whole, rest, x } = state ?? {};
  const part = (WIDTH * speed) / distance;
  const parts = whole ?? (hour === undefined ? 0 : 1);
  const marks = Array.from({ length: parts + 1 }, (_, i) => i);
  const label = [
    translate(lang, "a11y.travelRoad", { a: distance, b: speed }),
    ...(hour === undefined || whole !== undefined ? [] : [translate(lang, "a11y.travelHour", { b: hour })]),
    ...(whole === undefined ? [] : [translate(lang, "a11y.travelWhole", { w: whole, b: speed })]),
    ...(rest === undefined ? [] : [translate(lang, "a11y.travelRest", { r: rest })]),
  ].join(" ");
  const km = (n: number, x: number) => (
    <text className="mkx-distance__km" x={x} y={ROAD + 20} textAnchor="middle" data-testid="travel-km">
      <tspan x={x}>{n}</tspan>
      {/* The unit symbol is the same in both languages. */}
      <tspan x={x} dy={18}>{"km"}</tspan>
    </text>
  );
  return (
    <div className="mkx-distance-step" data-testid="travel-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${WIDTH + 2 * SIDE} ${HOURS + 8}`} role="img" aria-label={label} data-testid="travel-road" data-values={`${distance} ${speed}`}>
        <text className="mkx-shape__length" x={SIDE + WIDTH / 2} y={BRACKET - 14} textAnchor="middle" data-testid="travel-distance">
          {`${distance} km`}
        </text>
        <path className="mkx-distance__bracket" d={`M ${SIDE} ${BRACKET + 4} v -8 h ${WIDTH} v 8`} />
        <rect className="mkx-travel__road" x={SIDE} y={ROAD} width={WIDTH} height={HIGH} />
        {marks.slice(0, -1).map((i) => (
          <g key={`hour-${i}`}>
            <rect className="mkx-distance__part" x={SIDE + i * part} y={ROAD} width={part} height={HIGH} data-testid="travel-hour" />
            {km(speed, SIDE + (i + 0.5) * part)}
          </g>
        ))}
        {rest === undefined ? null : (
          <>
            <rect className="mkx-travel__rest" x={SIDE + parts * part} y={ROAD} width={part / 2} height={HIGH} data-testid="travel-rest" />
            {km(rest, SIDE + (parts + 0.25) * part)}
          </>
        )}
        {(parts === 0 ? [] : marks).map((i) => (
          <g key={`mark-${i}`}>
            <line className="mkx-distance__tick" x1={SIDE + i * part} y1={ROAD + HIGH} x2={SIDE + i * part} y2={TICK} />
            <text className="mkx-distance__hour" x={SIDE + i * part} y={HOURS} textAnchor="middle" data-testid="travel-mark">
              {translate(lang, "a11y.travelMark", { h: i })}
            </text>
          </g>
        ))}
      </svg>
      {hour === undefined ? null : (
        <ul className="mkx-cuboid__lines" data-testid="travel-working">
          <li className="mkx-cuboid__working" data-testid={x === undefined ? undefined : "travel-solved"}>
            {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
            <span className="mkx-cuboid__total">{`${distance} ${divisionSign(lang)} ${speed}`}</span> <span className="mkx-cuboid__total">{x === undefined ? "= ?" : `= ${localDecimal(lang, x)}`}</span>
          </li>
        </ul>
      )}
    </div>
  );
}

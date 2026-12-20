// specs/052: the distance from a speed and a time. A road cut into `hours` equal parts, one for each hour, with the
// hours marked under it; the help then writes each part's length, `km`, which is the speed, inside it, and on its last
// step the whole road, `x`, under a bracket. The service supplies every number; this only draws them. The road is
// described in words, so its drawing never carries the meaning alone.
import { translate, type Lang } from "../../i18n";

export interface DistanceState {
  speed?: number;
  hours?: number;
  /** Each part's length in kilometres: the distance of one hour. */
  km?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

/** The road is at least this wide, and wider when it has many parts, so each part's kilometres fit inside it. */
const WIDTH = 300;
const PART = 48;
/** Room at each end, so the hour under the road's first and last mark stays inside the figure. */
const SIDE = 16;
const TOP = 18;
const ROAD = 30;
const HIGH = 46;
const TICK = ROAD + HIGH + 6;
const HOURS = TICK + 18;
/** The distance has a row of its own, under a bracket for the whole road. */
const BRACKET = HOURS + 16;
const LAST = BRACKET + 24;

/** The road; with `label` an image with that description, without it hidden. */
export function DistanceRoad({
  speed,
  hours,
  km,
  x,
  label,
  lang,
}: {
  speed: number;
  hours: number;
  km?: number | undefined;
  x?: number | undefined;
  label?: string | undefined;
  lang: Lang;
}) {
  const width = Math.max(WIDTH, hours * PART);
  const right = SIDE + width;
  const part = width / hours;
  const marks = Array.from({ length: hours + 1 }, (_, i) => i);
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  return (
    <svg
      className="mkx-shape mkx-distance"
      viewBox={`0 0 ${width + 2 * SIDE} ${(x === undefined ? HOURS : LAST) + 8}`}
      {...role}
      data-testid="distance-road"
      data-values={`${speed} ${hours}`}
    >
      <text className="mkx-shape__length" x={SIDE} y={TOP} data-testid="distance-speed">
        {translate(lang, "a11y.distanceSpeed", { a: speed })}
      </text>
      {marks.slice(0, -1).map((i) => (
        <rect
          key={`part-${i}`}
          className="mkx-distance__part"
          x={SIDE + i * part}
          y={ROAD}
          width={part}
          height={HIGH}
          data-testid="distance-part"
        />
      ))}
      {km === undefined
        ? null
        : marks.slice(0, -1).map((i) => (
            <text
              key={`km-${i}`}
              className="mkx-distance__km"
              x={SIDE + (i + 0.5) * part}
              y={ROAD + 20}
              textAnchor="middle"
              data-testid="distance-km"
            >
              <tspan x={SIDE + (i + 0.5) * part}>{km}</tspan>
              {/* The unit symbol is the same in both languages, as in "120 km" under the bracket. */}
              <tspan x={SIDE + (i + 0.5) * part} dy={18}>{"km"}</tspan>
            </text>
          ))}
      {marks.map((i) => (
        <g key={`hour-${i}`}>
          <line className="mkx-distance__tick" x1={SIDE + i * part} y1={ROAD + HIGH} x2={SIDE + i * part} y2={TICK} />
          <text className="mkx-distance__hour" x={SIDE + i * part} y={HOURS} textAnchor="middle" data-testid="distance-hour">
            {translate(lang, "a11y.distanceHour", { h: i })}
          </text>
        </g>
      ))}
      {x === undefined ? null : (
        <>
          <path
            className="mkx-distance__bracket"
            d={`M ${SIDE} ${BRACKET - 6} V ${BRACKET} H ${right} V ${BRACKET - 6}`}
          />
          <text
            className="mkx-shape__length"
            x={(SIDE + right) / 2}
            y={LAST}
            textAnchor="middle"
            data-testid="distance-x"
          >{`${x} km`}</text>
        </>
      )}
    </svg>
  );
}

export function describeDistance(
  lang: Lang,
  speed: number,
  hours: number,
  km: number | undefined,
  x: number | undefined,
) {
  return [
    translate(lang, "a11y.distanceRoad", { a: speed, b: hours }),
    ...(km === undefined ? [] : [translate(lang, "a11y.distanceEach", { a: km })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.distanceSolved", { x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function DistanceStep({
  a,
  b,
  state,
  lang,
}: {
  a: number;
  b: number;
  state: DistanceState;
  lang: Lang;
}) {
  const speed = state.speed ?? a;
  const hours = state.hours ?? b;
  return (
    <div className="mkx-distance-step" data-testid="distance-step">
      <DistanceRoad
        speed={speed}
        hours={hours}
        km={state.km}
        x={state.x}
        label={describeDistance(lang, speed, hours, state.km, state.x)}
        lang={lang}
      />
      {state.x !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="distance-working">
          <li className="mkx-cuboid__working">
            {`${speed} · ${hours}`} <span className="mkx-cuboid__total">{`= ${state.x}\u00a0km`}</span>
          </li>
        </ul>
      ) : null}
    </div>
  );
}

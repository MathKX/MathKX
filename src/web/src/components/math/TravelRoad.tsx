// The road of a drive. specs/081: the speed from a distance and a time; the road is cut into its hours from the start, and the
// help finds how many km each is, by way of half hours when the time has one.
//
// specs/080: the time from a distance and a speed. The whole road, `distance` km, lies under a bracket; the help then marks the
// first `hour` on it, as many km as the speed; and on its last step cuts the road into `whole` hours, with the `rest` in km when
// half an hour is left, and gives the time, `x`. The service supplies every number; this only draws them. The half hour is
// dashed as well as of another colour, and the road is described in words, so its colour never carries the meaning alone.
import { localDecimal, translate, type Lang } from "../../i18n";
import { decimalText } from "./Decimals";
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
/** How much lower the hour after a half hour stands, so it does not run into the one before it. */
const LOWER = 20;
/** A part narrower than this has room for its number, but not for the unit under it. */
const UNIT = 0.12;

/** A part of the road: from where and how much of it, 0 to 1, and its km, or "?" while the help has not found it. */
interface Part {
  from: number;
  share: number;
  km: number | "?";
  /** Half an hour after the whole ones. */
  rest?: boolean;
}

/** The whole road under its bracket, cut into parts, with a mark at each hour. */
function Road({ distance, parts, marks, label, values, lang }: { distance: number; parts: Part[]; marks: { at: number; hour: number | string; low?: boolean }[]; label: string; values: string; lang: Lang }) {
  const lower = marks.some(({ low }) => low === true) ? LOWER : 0;
  return (
    <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${WIDTH + 2 * SIDE} ${HOURS + lower + 8}`} role="img" aria-label={label} data-testid="travel-road" data-values={values}>
      <text className="mkx-shape__length" x={SIDE + WIDTH / 2} y={BRACKET - 14} textAnchor="middle" data-testid="travel-distance">
        {`${distance} km`}
      </text>
      <path className="mkx-distance__bracket" d={`M ${SIDE} ${BRACKET + 4} v -8 h ${WIDTH} v 8`} />
      <rect className="mkx-travel__road" x={SIDE} y={ROAD} width={WIDTH} height={HIGH} />
      {parts.map(({ from, share, km, rest }) => {
        const x = SIDE + (from + share / 2) * WIDTH;
        return (
          <g key={from}>
            <rect className={rest === true ? "mkx-travel__rest" : "mkx-distance__part"} x={SIDE + from * WIDTH} y={ROAD} width={share * WIDTH} height={HIGH} data-testid={rest === true ? "travel-rest" : "travel-hour"} />
            <text className="mkx-distance__km" x={x} y={ROAD + 20} textAnchor="middle" data-testid="travel-km">
              <tspan x={x}>{km}</tspan>
              {/* The unit symbol is the same in both languages. */}
              {share < UNIT ? null : <tspan x={x} dy={18}>{"km"}</tspan>}
            </text>
          </g>
        );
      })}
      {marks.map(({ at, hour, low }) => (
        <g key={at}>
          <line className="mkx-distance__tick" x1={SIDE + at * WIDTH} y1={ROAD + HIGH} x2={SIDE + at * WIDTH} y2={low === true ? TICK + LOWER : TICK} />
          {/* The hour after a half hour is longer to write, so it ends at the figure's edge rather than running past it. */}
          <text className="mkx-distance__hour" x={low === true ? WIDTH + 2 * SIDE - 2 : SIDE + at * WIDTH} y={low === true ? HOURS + LOWER : HOURS} textAnchor={low === true ? "end" : "middle"} data-testid="travel-mark">
            {translate(lang, "a11y.travelMark", { h: hour })}
          </text>
        </g>
      ))}
    </svg>
  );
}

/** The calculations under the road, the last of them the answer's when it is solved. */
function Working({ lines, solved, name }: { lines: [string, string][]; solved: boolean; name: string }) {
  return lines.length === 0 ? null : (
    <ul className="mkx-cuboid__lines" data-testid={`${name}-working`}>
      {lines.map(([question, result], i) => (
        <li key={question} className="mkx-cuboid__working" data-testid={solved && i === lines.length - 1 ? `${name}-solved` : undefined}>
          {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
          <span className="mkx-cuboid__total">{question}</span> <span className="mkx-cuboid__total">{`= ${result}`}</span>
        </li>
      ))}
    </ul>
  );
}

const upTo = (n: number) => Array.from({ length: n }, (_, i) => i);

/** One step of the working; before the first step, the question's own numbers. */
export function TravelStep({ a, b, state, lang }: { a: number; b: number; state: TravelState | undefined; lang: Lang }) {
  const { distance = a, speed = b, hour, whole, rest, x } = state ?? {};
  const share = speed / distance;
  const count = whole ?? (hour === undefined ? 0 : 1);
  const label = [
    translate(lang, "a11y.travelRoad", { a: distance, b: speed }),
    ...(hour === undefined || whole !== undefined ? [] : [translate(lang, "a11y.travelHour", { b: hour })]),
    ...(whole === undefined ? [] : [translate(lang, "a11y.travelWhole", { w: whole, b: speed })]),
    ...(rest === undefined ? [] : [translate(lang, "a11y.travelRest", { r: rest })]),
  ].join(" ");
  const parts: Part[] = [...upTo(count).map((i) => ({ from: i * share, share, km: speed })), ...(rest === undefined ? [] : [{ from: count * share, share: share / 2, km: rest, rest: true }])];
  return (
    <div className="mkx-distance-step" data-testid="travel-step">
      <Road distance={distance} parts={parts} marks={count === 0 ? [] : upTo(count + 1).map((i) => ({ at: i * share, hour: i }))} label={label} values={`${distance} ${speed}`} lang={lang} />
      <Working lines={hour === undefined ? [] : [[`${distance} ${divisionSign(lang)} ${speed}`, x === undefined ? "?" : localDecimal(lang, x)]]} solved={x !== undefined} name="travel" />
    </div>
  );
}

export interface TravelSpeedState {
  distance?: number;
  /** The time in hours, as "2.5": the whole hours, and 1 for half an hour after them. */
  hours?: string;
  whole?: number;
  half?: number;
  /** What the distance is divided by, from the step that asks for it. */
  divide?: number;
  /** The half hours the road is cut into, and the km of each. */
  halves?: number;
  each?: number;
  speed?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

/** One step of the working of a speed; before the first step, the question's own numbers. */
export function TravelSpeedStep({ a, b, state, lang }: { a: number; b: number; state: TravelSpeedState | undefined; lang: Lang }) {
  const { distance = a, hours = decimalText(50 * b), whole = Math.floor(b / 2), half = b % 2, divide, halves, each, speed, x } = state ?? {};
  const share = 1 / (whole + half / 2);
  const inHalves = halves !== undefined && speed === undefined;
  const label = [
    translate(lang, "a11y.travelSpeedRoad", { a: distance, t: hours }),
    inHalves ? translate(lang, "a11y.travelSpeedHalves", { n: halves, r: each ?? "?" })
      : speed === undefined ? translate(lang, half === 0 ? "a11y.travelSpeedHours" : "a11y.travelSpeedHoursHalf", { w: whole })
      : translate(lang, "a11y.travelSpeedWhole", { x: speed }),
    ...(speed === undefined || each === undefined ? [] : [translate(lang, "a11y.travelSpeedLast", { r: each })]),
  ].join(" ");
  const parts: Part[] = inHalves
    ? upTo(halves).map((i) => ({ from: i / halves, share: 1 / halves, km: each ?? "?" }))
    : [...upTo(whole).map((i) => ({ from: i * share, share, km: speed ?? ("?" as const) })), ...(half === 0 ? [] : [{ from: whole * share, share: share / 2, km: each ?? ("?" as const), rest: true }])];
  const lines: [string, string][] = [
    ...(divide === undefined ? [] : [[`${distance} ${divisionSign(lang)} ${divide}`, `${speed ?? "?"}`] as [string, string]]),
    ...(halves === undefined ? [] : [[`${distance} ${divisionSign(lang)} ${halves}`, `${each ?? "?"}`] as [string, string]]),
    ...(halves === undefined || speed === undefined ? [] : [[`${each ?? "?"} · 2`, `${speed}`] as [string, string]]),
  ];
  return (
    <div className="mkx-distance-step" data-testid="travel-speed-step">
      <Road distance={distance} parts={parts} marks={[...upTo(whole + 1).map((i) => ({ at: i * share, hour: i })), ...(half === 0 ? [] : [{ at: 1, hour: hours, low: true }])]} label={label} values={`${distance} ${hours}`} lang={lang} />
      <Working lines={lines} solved={x !== undefined} name="travel-speed" />
    </div>
  );
}

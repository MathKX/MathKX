// specs/055: where a line through two points crosses the y axis. A grid from 0 to 10 with the line through (a, b) and
// (c, d) and the two points named; the help then draws the steps from the first point to the second, `run` to the right
// and `rise` up or down, with the slope `m`; and on its last step it draws the way back along the line from the first
// point to the y axis, marks where the line crosses it, names the intercept, `x`, beside the axis, and writes the
// working under the grid. The service supplies every number; this only draws them. The grid is described in words, so
// its drawing never carries the meaning alone. The axes have no numbers on them, so no number on the grid names the
// intercept before the last step.
import { formatNumber, translate, type Lang } from "../../i18n";

export interface InterceptState {
  a?: number;
  b?: number;
  c?: number;
  d?: number;
  /** How far x grows from the first point to the second. */
  run?: number;
  /** How far y changes: below 0 when the line falls. */
  rise?: number;
  /** The slope: how far y changes for each step to the right. */
  m?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const N = 10;
const CELL = 20;
/** Room for the axes' names and the points' names around the grid, for the steps up or down on the right, and on the
 * left for the intercept's name, beside the y axis. */
const LEFT = 64;
const RIGHT = 70;
const TOP = 70;
const BOTTOM = 38;
const WIDTH = LEFT + N * CELL + RIGHT;
const HEIGHT = TOP + N * CELL + BOTTOM;
/** Half the widest point's name, "(10, 10)", so a name near the edge stays inside the figure; on the left, a name
 * also keeps clear of the intercept's name beside the y axis. */
const HALF_NAME = 46;
const LEAST_NAME = LEFT + 34;
/** A name above its point, or below it, clear of the point and of the axes' names. */
const ABOVE = -14;
const BELOW = 27;

const X = (x: number) => LEFT + x * CELL;
const Y = (y: number) => TOP + (N - y) * CELL;

/** The line through the two points, as far as it runs inside the grid. */
function lineEnds(a: number, b: number, c: number, d: number) {
  const m = (d - b) / (c - a);
  const at = (x: number) => b + m * (x - a);
  const ends = [0, N].map((x) => {
    const y = at(x);
    if (y >= 0 && y <= N) return { x, y };
    const edge = y < 0 ? 0 : N;
    return { x: a + (edge - b) / m, y: edge };
  });
  return ends as [{ x: number; y: number }, { x: number; y: number }];
}

const nameX = (x: number) => Math.min(Math.max(X(x), LEAST_NAME), WIDTH - HALF_NAME);

/** The grid; with `label` an image with that description, without it hidden. */
export function InterceptFigure({
  a,
  b,
  c,
  d,
  run,
  rise,
  x,
  label,
}: {
  a: number;
  b: number;
  c: number;
  d: number;
  run?: number | undefined;
  rise?: number | undefined;
  x?: number | undefined;
  label?: string | undefined;
}) {
  const role = label === undefined ? { "aria-hidden": true as const } : { role: "img", "aria-label": label };
  const falls = d < b;
  // Before the last step the line starts at the first point, so the grid shows where it crosses the y axis no sooner
  // than the working names it (Codex review).
  const [edge, to] = lineEnds(a, b, c, d);
  const from = x === undefined ? { x: a, y: b } : edge;
  const lines = Array.from({ length: N + 1 }, (_, i) => i);
  return (
    <svg
      className="mkx-shape mkx-intercept"
      viewBox={`0 0 ${WIDTH} ${HEIGHT}`}
      {...role}
      data-testid="intercept-grid"
      data-values={`${a} ${b} ${c} ${d}`}
    >
      {lines.map((i) => (
        <g key={`grid-${i}`}>
          <line className="mkx-intercept__grid" x1={X(i)} y1={Y(0)} x2={X(i)} y2={Y(N)} />
          <line className="mkx-intercept__grid" x1={X(0)} y1={Y(i)} x2={X(N)} y2={Y(i)} />
        </g>
      ))}
      <path className="mkx-intercept__axis" d={`M ${X(0)} ${Y(0)} H ${X(N) + 44} M ${X(N) + 38} ${Y(0) - 4} L ${X(N) + 44} ${Y(0)} L ${X(N) + 38} ${Y(0) + 4}`} />
      <path className="mkx-intercept__axis" d={`M ${X(0)} ${Y(0)} V ${Y(N) - 34} M ${X(0) - 4} ${Y(N) - 28} L ${X(0)} ${Y(N) - 34} L ${X(0) + 4} ${Y(N) - 28}`} />
      {/* The axes' names are the same in both languages. */}
      {/* The axes' names lie beyond their arrows, where no point's name or step reaches: right of the widest name at
          x = 10, in a wide bold font too, and below the steps there, and above the names at y = 10 (Codex review). */}
      <text className="mkx-intercept__axis-name" x={X(N) + 52} y={Y(0) + 12} data-testid="intercept-axis-name">{"x"}</text>
      <text className="mkx-intercept__axis-name" x={X(0)} y={Y(N) - 46} textAnchor="middle" data-testid="intercept-axis-name">{"y"}</text>
      <line className="mkx-intercept__line" x1={X(from.x)} y1={Y(from.y)} x2={X(to.x)} y2={Y(to.y)} />
      {x === undefined ? null : (
        <>
          {/* The way back along the line from the first point to the y axis, and where the line crosses it. */}
          <line className="mkx-intercept__back" x1={X(a)} y1={Y(b)} x2={X(0)} y2={Y(x)} data-testid="intercept-back" />
          <circle className="mkx-intercept__crossing" cx={X(0)} cy={Y(x)} r={6} data-testid="intercept-crossing" />
          <text className="mkx-intercept__value" x={X(0) - 10} y={Y(x) + 6} textAnchor="end" data-testid="intercept-value">
            {formatNumber(x)}
          </text>
        </>
      )}
      {run === undefined || rise === undefined ? null : (
        <>
          <path className="mkx-intercept__steps" d={`M ${X(a)} ${Y(b)} H ${X(c)} V ${Y(d)}`} />
          <text
            className="mkx-intercept__step-label"
            x={(X(a) + X(c)) / 2}
            y={falls ? Y(b) + 26 : Y(b) - 8}
            textAnchor="middle"
            data-testid="intercept-run"
          >
            {formatNumber(run)}
          </text>
          <text
            className="mkx-intercept__step-label"
            x={X(c) + 6}
            y={(Y(b) + Y(d)) / 2 + 5}
            data-testid="intercept-rise"
          >
            {formatNumber(rise)}
          </text>
        </>
      )}
      {[
        [a, b, falls ? ABOVE : BELOW],
        [c, d, falls ? BELOW : ABOVE],
      ].map(([x, y, dy], i) => (
        <g key={`point-${i}`}>
          <circle className="mkx-intercept__point" cx={X(x!)} cy={Y(y!)} r={5} data-testid="intercept-point" />
          <text className="mkx-intercept__name" x={nameX(x!)} y={Y(y!) + dy!} textAnchor="middle" data-testid="intercept-name">
            {`(${x}, ${y})`}
          </text>
        </g>
      ))}
    </svg>
  );
}

export function describeIntercept(lang: Lang, a: number, b: number, c: number, d: number, run: number | undefined, rise: number | undefined, m: number | undefined, x: number | undefined) {
  return [
    translate(lang, "a11y.interceptGrid", { a, b, c, d }),
    ...(run === undefined || rise === undefined || m === undefined
      ? []
      : [rise < 0 ? translate(lang, "a11y.interceptStepsDown", { run, fall: -rise, m }) : translate(lang, "a11y.interceptSteps", { run, rise, m })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.interceptSolved", { a, x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function InterceptStep({
  a,
  b,
  c,
  d,
  state,
  lang,
}: {
  a: number;
  b: number;
  c: number;
  d: number;
  state: InterceptState;
  lang: Lang;
}) {
  const [pa, pb, pc, pd] = [state.a ?? a, state.b ?? b, state.c ?? c, state.d ?? d];
  return (
    <div className="mkx-intercept-step" data-testid="intercept-step">
      <InterceptFigure
        a={pa}
        b={pb}
        c={pc}
        d={pd}
        run={state.run}
        rise={state.rise}
        x={state.x}
        label={describeIntercept(lang, pa, pb, pc, pd, state.run, state.rise, state.m, state.x)}
      />
      {state.x !== undefined && state.m !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="intercept-working">
          <li className="mkx-cuboid__working">
            {`${formatNumber(pb)} − ${formatNumber(pa)} · ${state.m < 0 ? `(${formatNumber(state.m)})` : formatNumber(state.m)}`}{" "}
            <span className="mkx-cuboid__total">{`= ${formatNumber(state.x)}`}</span>
          </li>
        </ul>
      ) : null}
    </div>
  );
}

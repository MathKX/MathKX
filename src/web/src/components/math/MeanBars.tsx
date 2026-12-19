// specs/033: the mean. Three bars, as tall as the numbers the service gives, each with its number above it. On the last
// step, where the service gives the mean as `x`, a dashed line marks how tall all three bars are when evened out. The
// working writes the numbers added, `sum`, then the sum divided by 3. The service supplies every number; this only draws
// them. The bars are described in words, so their heights never carry the meaning alone.
import { translate, type Lang } from "../../i18n";

export interface MeanState {
  values?: number[];
  /** The numbers added. */
  sum?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const BAR = 48;
const GAP = 28;
const HEIGHT = 150;
const TOP = 30;
const SIDE = 12;
const RIGHT = 64;

/**
 * The bars; with `label` an image with that description, without it hidden. A value of `null` is a bar not yet known
 * (specs/043): it is drawn as a "?" on the baseline, so no height gives it away. `x` is the height of the dashed line.
 */
export function MeanBars({
  values,
  x,
  label,
}: {
  values: readonly (number | null)[];
  x?: number | undefined;
  label?: string | undefined;
}) {
  const known = values.filter((n): n is number => n !== null);
  const tallest = Math.max(...known, x ?? 1, 1);
  const height = (n: number) => (n / tallest) * HEIGHT;
  const width = SIDE + values.length * BAR + (values.length - 1) * GAP + RIGHT;
  const base = TOP + HEIGHT;
  // A number sits above its bar, or just inside its top when the dashed line runs where it would stand (specs/043).
  const labelY = (n: number | null) => {
    const above = base - (n === null ? 0 : height(n)) - 10;
    const near =
      n !== null &&
      x !== undefined &&
      Math.abs(above - (base - height(x))) < 22;
    return near && height(n) > 30 ? base - height(n) + 18 : above;
  };
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  return (
    <svg
      className="mkx-shape mkx-mean"
      viewBox={`0 0 ${width} ${base + 8}`}
      {...role}
      data-testid="mean-bars"
      data-values={values.map((n) => n ?? "?").join(" ")}
    >
      <line
        className="mkx-shape__edge"
        x1={0}
        y1={base}
        x2={width - RIGHT + 8}
        y2={base}
      />
      {values.map((n, i) =>
        n === null ? null : (
          <rect
            key={i}
            className="mkx-mean__bar"
            x={SIDE + i * (BAR + GAP)}
            y={base - height(n)}
            width={BAR}
            height={height(n)}
          />
        ),
      )}
      {x === undefined ? null : (
        <g data-testid="mean-level">
          <line
            className="mkx-mean__level"
            x1={0}
            y1={base - height(x)}
            x2={width - RIGHT + 8}
            y2={base - height(x)}
          />
          <text
            className="mkx-shape__length mkx-mean__level-label"
            x={width - RIGHT + 14}
            y={base - height(x)}
            dominantBaseline="middle"
            data-testid="mean-x"
          >
            {x}
          </text>
        </g>
      )}
      {/* The numbers last, with a halo, so the dashed line never hides one. */}
      {values.map((n, i) => (
        <text
          key={i}
          className="mkx-shape__length mkx-shape__length--inside"
          x={SIDE + i * (BAR + GAP) + BAR / 2}
          y={labelY(n)}
          textAnchor="middle"
          data-testid={n === null ? "mean-unknown" : `mean-value-${i}`}
        >
          {n ?? "?"}
        </text>
      ))}
    </svg>
  );
}

export function describeMean(
  lang: Lang,
  values: number[],
  x: number | undefined,
) {
  const [a, b, c] = values;
  return [
    translate(lang, "a11y.meanBars", { a: a ?? "", b: b ?? "", c: c ?? "" }),
    ...(x === undefined ? [] : [translate(lang, "a11y.meanSolved", { x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function MeanStep({
  a,
  b,
  c,
  state,
  lang,
}: {
  a: number;
  b: number;
  c: number | undefined;
  state: MeanState;
  lang: Lang;
}) {
  const values = state.values ?? [a, b, c ?? 0];
  return (
    <div className="mkx-mean-step" data-testid="mean-step">
      <MeanBars
        values={values}
        x={state.x}
        label={describeMean(lang, values, state.x)}
      />
      {state.x !== undefined && state.sum !== undefined ? (
        <p
          className="mkx-mean__working"
          data-testid="mean-working"
        >{`${state.sum} : 3 = ${state.x}`}</p>
      ) : state.sum !== undefined ? (
        <p
          className="mkx-mean__working"
          data-testid="mean-working"
        >{`${values.join(" + ")} = ${state.sum}`}</p>
      ) : null}
    </div>
  );
}

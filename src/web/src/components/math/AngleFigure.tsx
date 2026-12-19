// specs/032: angles. A figure is a straight line with a ray on it (kind 0), a triangle (1), or three rays around a point
// (2), drawn to scale from the angles the service gives. Each angle has an arc and its size in degrees; the angle a
// question asks for is marked "?" until the last step, where the service gives it as `x`. The working writes the
// angles given added, `sum`, then what the figure's angles make, `full`, less the sum. The service supplies every
// number; this only draws them. The figure is described in words, so colour and shape never carry the meaning alone.
import { translate, type Lang } from "../../i18n";

export interface AngleState {
  kind?: number;
  angles?: number[];
  /** What all the figure's angles make together: 180 or 360. */
  full?: number;
  /** The angles given, added; not on a line. */
  sum?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

export const LINE = 0;
export const TRIANGLE = 1;
export const POINT = 2;

const KINDS = ["Line", "Triangle", "Point"] as const;
/** The word part of a key for the figure: Line, Triangle, or Point. */
export const kindName = (kind: number | undefined) =>
  KINDS[kind ?? TRIANGLE] ?? "Triangle";

const SIZE = 240;
const PAD = 34;
const ARC = 26;
const rad = (deg: number) => (deg * Math.PI) / 180;

/** One angle at a vertex: from the direction `from`, turning `size` degrees counterclockwise, both in degrees. */
interface Corner {
  at: [number, number];
  from: number;
  size: number;
  text: string;
  testid: string;
  asked: boolean;
}

/** The points and corners of a figure, in units where its rays, or the triangle's base, are 1 long; y is up. */
function layout(kind: number, a: number, b: number, x: number | undefined) {
  const missing = x === undefined ? "?" : `${x}°`;
  if (kind === TRIANGLE) {
    // Base from (0, 0) to (1, 0); the apex where the sides at a and at b meet, by the law of sines.
    const t = Math.sin(rad(b)) / Math.sin(rad(a + b));
    const apex: [number, number] = [t * Math.cos(rad(a)), t * Math.sin(rad(a))];
    const third = 180 - a - b;
    return {
      lines: [[[0, 0], [1, 0], apex, [0, 0]]] as [number, number][][],
      corners: [
        {
          at: [0, 0],
          from: 0,
          size: a,
          text: `${a}°`,
          testid: "angle-a",
          asked: false,
        },
        {
          at: [1, 0],
          from: 180 - b,
          size: b,
          text: `${b}°`,
          testid: "angle-b",
          asked: false,
        },
        {
          at: apex,
          from: 180 + a,
          size: third,
          text: missing,
          testid: "angle-x",
          asked: true,
        },
      ] as Corner[],
    };
  }
  if (kind === LINE) {
    return {
      lines: [
        [
          [-1, 0],
          [1, 0],
        ],
        [
          [0, 0],
          [Math.cos(rad(a)), Math.sin(rad(a))],
        ],
      ] as [number, number][][],
      corners: [
        {
          at: [0, 0],
          from: 0,
          size: a,
          text: `${a}°`,
          testid: "angle-a",
          asked: false,
        },
        {
          at: [0, 0],
          from: a,
          size: 180 - a,
          text: missing,
          testid: "angle-x",
          asked: true,
        },
      ] as Corner[],
    };
  }
  // Around a point: rays at 90°, then a and b further on, so the figure starts straight up.
  const start = 90;
  const ray = (deg: number): [number, number][] => [
    [0, 0],
    [Math.cos(rad(deg)), Math.sin(rad(deg))],
  ];
  return {
    lines: [ray(start), ray(start + a), ray(start + a + b)],
    corners: [
      {
        at: [0, 0],
        from: start,
        size: a,
        text: `${a}°`,
        testid: "angle-a",
        asked: false,
      },
      {
        at: [0, 0],
        from: start + a,
        size: b,
        text: `${b}°`,
        testid: "angle-b",
        asked: false,
      },
      {
        at: [0, 0],
        from: start + a + b,
        size: 360 - a - b,
        text: missing,
        testid: "angle-x",
        asked: true,
      },
    ] as Corner[],
  };
}

/** A label: its centre and text, in the figure's own units, which are px at the figure's full size. */
export interface AngleLabel {
  x: number;
  y: number;
  text: string;
  testid: string;
}

/** The longest an arc's label may stand from its vertex, past the arc and clear of the sides. */
const FAR = 100;

/**
 * The figure, scaled so its larger side is SIZE long, and where each angle's size is written: on the angle's middle
 * line, far enough out to clear the two sides of a narrow angle and the labels of the angles beside it (PR 113 review),
 * and, in a triangle, near enough to its own corner to keep clear of the other corners' labels.
 */
export function figureOf(
  kind: number,
  a: number,
  b: number,
  x: number | undefined,
) {
  const { lines, corners } = layout(kind, a, b, x);
  const points = lines.flat();
  const [minX, maxX] = [
    Math.min(...points.map((p) => p[0])),
    Math.max(...points.map((p) => p[0])),
  ];
  const [minY, maxY] = [
    Math.min(...points.map((p) => p[1])),
    Math.max(...points.map((p) => p[1])),
  ];
  const scale = SIZE / Math.max(maxX - minX, maxY - minY, 0.5);
  const sx = (p: [number, number]) => p[0] * scale;
  const sy = (p: [number, number]) => -p[1] * scale;
  const length = (p: [number, number], q: [number, number]) =>
    Math.hypot(p[0] - q[0], p[1] - q[1]) * scale;
  const labels: AngleLabel[] = corners.map((c, i) => {
    let out = Math.max(ARC + 34, 18 / Math.sin(rad(Math.min(c.size, 180) / 2)));
    if (kind === POINT) {
      // Far enough from the labels of the angles on either side.
      for (const other of [corners[(i + 1) % 3]!, corners[(i + 2) % 3]!]) {
        out = Math.max(
          out,
          26 / Math.sin(rad(Math.min(c.size + other.size, 360) / 4)),
        );
      }
    }
    if (kind === TRIANGLE) {
      const others = corners
        .filter((o) => o !== c)
        .map((o) => length(c.at, o.at));
      out = Math.min(out, 0.33 * Math.min(...others));
    }
    out = Math.min(out, FAR);
    const middle = rad(c.from + c.size / 2);
    return {
      x: sx(c.at) + out * Math.cos(middle),
      y: sy(c.at) - out * Math.sin(middle),
      text: c.text,
      testid: c.testid,
    };
  });
  return {
    lines: lines.map((line) =>
      line.map((p) => [sx(p), sy(p)] as [number, number]),
    ),
    corners,
    labels,
    scale,
    sx,
    sy,
    viewBox: `${minX * scale - PAD} ${-maxY * scale - PAD} ${(maxX - minX) * scale + 2 * PAD} ${(maxY - minY) * scale + 2 * PAD}`,
  };
}

/** The figure; with `label` it is an image with that description, without it hidden, as the question says it in words. */
export function AngleFigure({
  kind,
  a,
  b,
  x,
  label,
}: {
  kind: number;
  a: number;
  b: number;
  x?: number | undefined;
  label?: string | undefined;
}) {
  const figure = figureOf(kind, a, b, x);
  const role =
    label === undefined
      ? { "aria-hidden": true as const }
      : { role: "img", "aria-label": label };
  return (
    <svg
      className="mkx-shape mkx-angles"
      viewBox={figure.viewBox}
      {...role}
      data-testid="angle-figure"
      data-kind={kind}
      data-angles={kind === LINE ? `${a}` : `${a} ${b}`}
    >
      {kind === TRIANGLE ? (
        <polygon
          className="mkx-shape__face"
          points={figure.lines[0]!.map((p) => p.join(",")).join(" ")}
        />
      ) : null}
      {figure.corners.map((c) => (
        <Arc key={c.testid} corner={c} sx={figure.sx} sy={figure.sy} />
      ))}
      {figure.lines.map((line, i) => (
        <polyline
          key={i}
          className="mkx-shape__edge"
          points={line.map((p) => p.join(",")).join(" ")}
        />
      ))}
      {kind === POINT ? (
        <circle className="mkx-shape__dot" cx={0} cy={0} r={4} />
      ) : null}
      {figure.labels.map((l) => (
        <text
          key={l.testid}
          className="mkx-shape__length mkx-shape__length--inside"
          x={l.x}
          y={l.y}
          textAnchor="middle"
          dominantBaseline="middle"
          data-testid={l.testid}
        >
          {l.text}
        </text>
      ))}
    </svg>
  );
}

function Arc({
  corner,
  sx,
  sy,
}: {
  corner: Corner;
  sx: (p: [number, number]) => number;
  sy: (p: [number, number]) => number;
}) {
  const [cx, cy] = [sx(corner.at), sy(corner.at)];
  const r = corner.asked ? ARC + 6 : ARC;
  const [from, to] = [rad(corner.from), rad(corner.from + corner.size)];
  // Counterclockwise on the page is SVG's negative sweep, as y runs down.
  const d = `M ${cx} ${cy} L ${cx + r * Math.cos(from)} ${cy - r * Math.sin(from)} A ${r} ${r} 0 ${corner.size > 180 ? 1 : 0} 0 ${cx + r * Math.cos(to)} ${cy - r * Math.sin(to)} Z`;
  return (
    <path
      className={
        corner.asked
          ? "mkx-angles__arc mkx-angles__arc--asked"
          : "mkx-angles__arc"
      }
      d={d}
    />
  );
}

/** The figure in words: what it is, the angles it gives, and, once named, the missing one. */
export function describeAngles(
  lang: Lang,
  kind: number,
  a: number,
  b: number,
  x: number | undefined,
) {
  return [
    translate(lang, `a11y.angle${kindName(kind)}`, { a, b }),
    ...(x === undefined ? [] : [translate(lang, "a11y.angleSolved", { x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own figure. */
export function AngleStep({
  a,
  b,
  c,
  state,
  lang,
}: {
  a: number;
  b: number;
  c: number | undefined;
  state: AngleState;
  lang: Lang;
}) {
  const kind = state.kind ?? c ?? TRIANGLE;
  const [first, second] = state.angles ?? [a, b];
  const angleA = first ?? a;
  const angleB = kind === LINE ? 0 : (second ?? b);
  return (
    <div className="mkx-angles-step" data-testid="angle-step">
      <AngleFigure
        kind={kind}
        a={angleA}
        b={angleB}
        x={state.x}
        label={describeAngles(lang, kind, angleA, angleB, state.x)}
      />
      {state.x !== undefined &&
      state.full !== undefined &&
      state.sum !== undefined ? (
        <p
          className="mkx-angles__working"
          data-testid="angle-working"
        >{`${state.full}° − ${state.sum}° = ${state.x}°`}</p>
      ) : state.sum !== undefined ? (
        <p
          className="mkx-angles__working"
          data-testid="angle-working"
        >{`${angleA}° + ${angleB}° = ${state.sum}°`}</p>
      ) : null}
    </div>
  );
}

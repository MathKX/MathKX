// specs/102: the angles of a polygon. The help draws lines from one corner, which split it into triangles, and writes the working under
// it. The service supplies every number of the working; this only draws a polygon with that many sides, and describes it in words. Unless
// all the angles are equal, the corners stand unevenly, so that the figure does not say that they are; it is not drawn to scale.
import { translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface PolygonState {
  sides?: number;
  /** How many triangles the lines from one corner make. */
  triangles?: number;
  /** What all the angles make, where that is not the answer. */
  altogether?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const RADIUS = 84;
const EDGE = 8;
const MIDDLE = RADIUS + EDGE;
/**
 * Where the corners stand round the circle, as shares of a turn: evenly when all the angles are equal, or else further and further
 * apart, up to four times as far, so that the angles clearly differ.
 */
const places = (corners: number, even: boolean) => {
  const steps = Array.from({ length: corners }, (_, i) => (even ? 1 : 1 + (3 * i) / (corners - 1)));
  const all = steps.reduce((sum, step) => sum + step, 0);
  return steps.map((_, i) => steps.slice(0, i).reduce((sum, step) => sum + step, 0) / all);
};

/** One step of the working; before the first step, the polygon alone. */
export function PolygonStep({ a, b, state, lang }: { a: number; b: number; state: PolygonState | undefined; lang: Lang }) {
  const { triangles, altogether, x } = state ?? {};
  const corners = places(a, b === 1).map((place) => {
    const angle = 2 * Math.PI * place - Math.PI / 2;
    return [MIDDLE + RADIUS * Math.cos(angle), MIDDLE + RADIUS * Math.sin(angle)].map((n) => n.toFixed(1)).join(" ");
  });
  const label = triangles === undefined ? translate(lang, "a11y.polygonPlain", { a }) : translate(lang, triangles === 2 ? "a11y.polygonHalved" : "a11y.polygonFan", { a, t: triangles });
  const sum = altogether ?? (b === 0 ? x : undefined);
  const lines = [
    ...(triangles === undefined || sum === undefined ? [] : [`${triangles} · 180° = ${sum}°`]),
    ...(altogether === undefined || x === undefined ? [] : [b === 1 ? `${altogether}°\u00a0${divisionSign(lang)}\u00a0${a} = ${x}°` : `${altogether}° − ${b}° = ${x}°`]),
  ];
  return (
    <div className="mkx-distance-step" data-testid="polygon-angles-step">
      <svg className="mkx-shape mkx-polygon" viewBox={`0 0 ${2 * MIDDLE} ${2 * MIDDLE}`} role="img" aria-label={label} data-testid="polygon-angles-figure">
        <path className="mkx-distance__part" d={`M ${corners.join(" L ")} Z`} data-testid="polygon-outline" />
        {triangles === undefined ? null : corners.slice(2, -1).map((corner) => <path key={corner} className="mkx-polygon__line" d={`M ${corners[0]} L ${corner}`} data-testid="polygon-line" />)}
      </svg>
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines">
          {lines.map((line, i) => (
            <li key={line} className={`mkx-cuboid__working${x !== undefined && i === lines.length - 1 ? " mkx-cuboid__total" : ""}`}>
              {line}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

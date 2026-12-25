// specs/097: division with a remainder. A bar as long as the number to divide. On the second step the whole groups are marked off, and
// on the last what is left over gets its number. The service supplies every number; this only draws them. The bar is described in
// words, and the numbers stand over it, so its colours never carry the meaning alone.
import { translate, type Lang } from "../../i18n";

export interface RemainderState {
  /** From the second step: how many whole groups there are, and what they take. */
  groups?: number;
  used?: number;
  /** Only on the step that names the answer: what is left over. */
  x?: number;
}

const LONG = 280;
const SIDE = 2;
const TOP = 28;
const HIGH = 40;
/** Half the width of a digit, so that what is left over keeps its number inside the figure, also when the part is narrow. */
const HALF = 6;

/** One step of the working; before the first step, the whole bar. */
export function RemainderStep({ a, b, state, lang }: { a: number; b: number; state: RemainderState | undefined; lang: Lang }) {
  const { groups, used, x } = state ?? {};
  const at = (n: number) => SIDE + (n * LONG) / a;
  const divided = groups !== undefined && used !== undefined;
  const label = [
    translate(lang, "a11y.remainderWhole", { a }),
    ...(divided ? [translate(lang, "a11y.remainderGroups", { n: groups, b, u: used })] : []),
    ...(x === undefined ? [] : [translate(lang, "a11y.remainderLeft", { x })]),
  ].join(" ");
  const lines = [...(divided ? [`${groups} · ${b} = ${used}`] : []), ...(x === undefined ? [] : [`${a} − ${used} = ${x}`])];
  return (
    <div className="mkx-distance-step" data-testid="division-remainder-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${LONG + 2 * SIDE} ${TOP + HIGH + 2}`} role="img" aria-label={label} data-testid="division-remainder-figure">
        <rect className="mkx-travel__road" x={SIDE} y={TOP} width={LONG} height={HIGH} />
        {Array.from({ length: groups ?? 0 }, (_, i) => (
          <rect key={i} className="mkx-distance__part" x={at(i * b)} y={TOP} width={at(b) - SIDE} height={HIGH} data-testid="remainder-group" />
        ))}
        <text className="mkx-distance__km" x={at((used ?? a) / 2)} y={TOP - 9} textAnchor="middle" data-testid="remainder-number">
          {used ?? a}
        </text>
        {x === undefined || used === undefined ? null : (
          <text className="mkx-distance__km" x={Math.min(at(used + x / 2), SIDE + LONG - HALF)} y={TOP - 9} textAnchor="middle" data-testid="remainder-number">
            {x}
          </text>
        )}
      </svg>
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

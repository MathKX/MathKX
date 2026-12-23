// specs/082: a length from the scale of a map or a drawing. One line stands for the length, with what it is on paper above it and
// what it is in reality below. The help says what the scale means; marks 1 cm of the line with its real length, `each`; and on its
// last step gives the length asked for, `x`. The service supplies every number; this only draws them. The line is cut into its
// centimetres only when their number is known, and it is described in words, so its colour never carries the meaning alone.
import { localDecimal, translate, type Lang } from "../../i18n";
import { decimalText, spacedNumber } from "./Decimals";
import { divisionSign } from "./MultiplicationFigures";

export interface MapScaleState {
  scale?: string;
  /** 1 for a drawing, 0 for a map. */
  plan?: number;
  unit?: string;
  /** The length on paper in cm, and the real one; the one asked for is only on the last step. */
  paper?: number;
  real?: string;
  /** What 1 cm is in reality, from the step that finds it. */
  each?: string;
  x?: string | number;
}

const WIDTH = 280;
/** Room at each end for the text under a narrow first centimetre. */
const SIDE = 26;
const LINE = 50;
const HIGH = 24;

/** One step of the working; before the first step, the question's own numbers. */
export function MapScaleStep({ a, b, c, state, lang }: { a: number; b: number; c: number; state: MapScaleState | undefined; lang: Lang }) {
  const { scale = spacedNumber(b), plan = b < 1000 ? 1 : 0, unit = b < 1000 ? "m" : "km", paper, real, each, x } = state?.scale !== undefined ? state : (c === 2 ? { real: b < 1000 ? String(a) : decimalText(a / 10) } : { paper: a }) as MapScaleState;
  const shown = (n: string | number | undefined) => (n === undefined ? "?" : localDecimal(lang, String(n)));
  const share = each === undefined ? undefined : paper !== undefined ? 1 / paper : Number(each) / Number(real);
  const narrow = share !== undefined && share < 0.25;
  const label = [
    translate(lang, plan === 1 ? "a11y.mapScalePlan" : "a11y.mapScaleMap", { s: scale }),
    paper === undefined ? translate(lang, "a11y.mapScalePaperFind") : translate(lang, "a11y.mapScalePaper", { v: paper }),
    real === undefined ? translate(lang, "a11y.mapScaleRealFind") : translate(lang, "a11y.mapScaleReal", { v: real, u: unit }),
    ...(each === undefined ? [] : [translate(lang, "a11y.mapScaleEach", { v: each, u: unit })]),
  ].join(" ");
  const middle = SIDE + WIDTH / 2;
  return (
    <div className="mkx-distance-step" data-testid="map-scale-step">
      <svg className="mkx-shape mkx-scale" viewBox={`0 0 ${WIDTH + 2 * SIDE} ${LINE + HIGH + 60}`} role="img" aria-label={label} data-testid="map-scale-figure">
        <text className="mkx-distance__km" x={middle} y={16} textAnchor="middle" data-testid="map-scale-paper">
          {translate(lang, "a11y.mapScaleOnPaper", { v: shown(paper) })}
        </text>
        <rect className="mkx-scale__line" x={SIDE} y={LINE} width={WIDTH} height={HIGH} />
        {paper === undefined ? null : Array.from({ length: paper - 1 }, (_, i) => <line key={i} className="mkx-distance__tick" x1={SIDE + ((i + 1) * WIDTH) / paper} x2={SIDE + ((i + 1) * WIDTH) / paper} y1={LINE} y2={LINE + HIGH} data-testid="map-scale-tick" />)}
        {share === undefined ? null : (
          <>
            <rect className="mkx-scale__one" x={SIDE} y={LINE} width={share * WIDTH} height={HIGH} data-testid="map-scale-one" />
            <text className="mkx-distance__km" x={SIDE + (share * WIDTH) / 2} y={LINE - 8} textAnchor="middle">
              {"1 cm"}
            </text>
            {/* Under a narrow centimetre the length starts at the figure's edge rather than running past it. */}
            <text className="mkx-distance__km" x={narrow ? 2 : SIDE + (share * WIDTH) / 2} y={LINE + HIGH + 17} textAnchor={narrow ? "start" : "middle"} data-testid="map-scale-each">
              {`${shown(each)} ${unit}`}
            </text>
          </>
        )}
        <text className="mkx-distance__km" x={middle} y={LINE + HIGH + 50} textAnchor="middle" data-testid="map-scale-real">
          {translate(lang, "a11y.mapScaleInReality", { v: shown(real), u: unit })}
        </text>
      </svg>
      {x === undefined ? null : (
        <ul className="mkx-cuboid__lines" data-testid="map-scale-working">
          <li className="mkx-cuboid__working" data-testid="map-scale-solved">
            {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
            <span className="mkx-cuboid__total">{c === 2 ? `${shown(real)} ${divisionSign(lang)} ${shown(each)}` : `${shown(paper)} · ${shown(each)}`}</span> <span className="mkx-cuboid__total">{`= ${shown(x)}`}</span>
          </li>
        </ul>
      )}
    </div>
  );
}

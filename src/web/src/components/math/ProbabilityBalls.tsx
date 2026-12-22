// specs/057: the probability of one draw. The balls in the bag, `red` red ones first and then `blue` blue ones, in rows
// of ten; the help then counts them all, `all`; and on its last step it gives the probability of a red one, `x`, with
// the fraction in lowest terms, `lowest`, when it can be simplified. The service supplies every number; this only draws
// them. Each ball has the letter of its colour, and the figure is described in words, so its colours never carry the
// meaning alone.
import { translate, type Lang } from "../../i18n";
import { FractionText, fractionWords } from "./Fraction";

export interface ProbabilityState {
  red?: number;
  blue?: number;
  /** From the step that counts all the balls. */
  all?: number;
  /** Only on the step that names the answer. */
  x?: string;
  lowest?: string;
}

const PER_ROW = 10;
const SPACE = 30;
const RADIUS = 12.5;
const SIDE = 2;

/** The balls; with `label` an image with that description, without it hidden. */
export function ProbabilityBalls({ red, blue, label, lang }: { red: number; blue: number; label?: string | undefined; lang: Lang }) {
  const balls = Array.from({ length: red + blue }, (_, i) => ({
    colour: i < red ? "red" : "blue",
    x: SIDE + SPACE / 2 + (i % PER_ROW) * SPACE,
    y: SIDE + SPACE / 2 + Math.floor(i / PER_ROW) * SPACE,
  }));
  const below = SIDE + Math.ceil(balls.length / PER_ROW) * SPACE;
  const role = label === undefined ? { "aria-hidden": true as const } : { role: "img", "aria-label": label };
  return (
    <svg
      className="mkx-shape mkx-probability"
      viewBox={`0 0 ${PER_ROW * SPACE + 2 * SIDE} ${below + 32}`}
      {...role}
      data-testid="probability-balls"
      data-values={`${red} ${blue}`}
    >
      {balls.map(({ colour, x, y }) => (
        <g key={`${x} ${y}`} data-testid={`probability-${colour}`}>
          <circle className={`mkx-probability__ball mkx-probability__ball--${colour}`} cx={x} cy={y} r={RADIUS} />
          <text className={`mkx-probability__letter mkx-probability__letter--${colour}`} x={x} y={y + 6} textAnchor="middle">
            {colour === "red" ? "R" : "B"}
          </text>
        </g>
      ))}
      <text className="mkx-shape__length" x={SIDE} y={below + 22} data-testid="probability-count">
        {translate(lang, "a11y.probabilityCount", { a: red, b: blue })}
      </text>
    </svg>
  );
}

/** A fraction the service wrote, "3/8", in words. */
const words = (lang: Lang, x: string) => {
  const [top = "", bottom = ""] = x.split("/");
  return fractionWords(lang, top, bottom);
};

export function describeProbability(lang: Lang, red: number, blue: number, total: number | undefined, x: string | undefined) {
  return [
    translate(lang, "a11y.probabilityBalls", { a: red, b: blue }),
    ...(total === undefined ? [] : [translate(lang, "a11y.probabilityTotal", { t: total })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.probabilitySolved", { x: words(lang, x) })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own balls. */
export function ProbabilityStep({ a, b, state, lang }: { a: number; b: number; state: ProbabilityState; lang: Lang }) {
  const { red = a, blue = b, all, x, lowest } = state;
  return (
    <div className="mkx-probability-step" data-testid="probability-step">
      <ProbabilityBalls red={red} blue={blue} label={describeProbability(lang, red, blue, all, x)} lang={lang} />
      {all === undefined ? null : (
        <ul className="mkx-cuboid__lines" data-testid="probability-working">
          <li className="mkx-cuboid__working">{translate(lang, "a11y.probabilitySum", { a: red, b: blue, t: all })}</li>
          {x === undefined ? null : (
            <li className="mkx-cuboid__working" data-testid="probability-solved">
              <span className="mkx-cuboid__total">
                <FractionText
                  text={lowest === undefined ? translate(lang, "a11y.probabilityRed", { x }) : translate(lang, "a11y.probabilityRedLowest", { x, y: lowest })}
                  lang={lang}
                />
              </span>
            </li>
          )}
        </ul>
      )}
    </div>
  );
}

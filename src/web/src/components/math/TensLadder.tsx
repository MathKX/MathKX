// specs/086: a number in standard form. The number in front stands at the top, and each number below it is 10 times the one before,
// or a tenth of it, with the decimal marks under each other, so the digits are seen to move. The help numbers the times, and on
// its last step gives the number or the exponent, `x`. The service supplies every number; this only draws them. The ladder is
// also described in words.
import { localDecimal, translate, type Lang } from "../../i18n";
import { decimalText } from "./Decimals";
import { divisionSign } from "./MultiplicationFigures";
import { powerText } from "./PowerFigures";

export interface StandardFormState {
  /** The number in front. */
  first?: string;
  /** 1 when each number is a tenth of the one before. */
  down?: number;
  numbers?: string[];
  /** 1 from the step that numbers the times. */
  counted?: number;
  /** The exponent, when the question gives it or the last step has found it. */
  power?: number;
  /** The whole number, in the same way. */
  number?: string;
  /** Only on the step that names the answer. */
  x?: number;
}

const WIDTH = 300;
const PITCH = 32;
const FIRST = 20;
/** Where the decimal marks stand, and where the arrows start, for numbers that grow and for numbers that shrink. */
const UP = { mark: 160, arrow: 182 };
const DOWN = { mark: 30, arrow: 124 };

/** One step of the working; before the first step, the number in front. */
export function StandardFormStep({ a, b, state, lang }: { a: number; b: number; c: number; state: StandardFormState | undefined; lang: Lang }) {
  const { first = decimalText(a, 10), down = b < 0 ? 1 : 0, numbers = [first], counted, power, number, x } = state ?? {};
  const place = down === 1 ? DOWN : UP;
  const times = numbers.length - 1;
  const size = times > 6 ? "mkx-distance__km" : "mkx-shape__length"; // hundreds of millions need the room on a phone
  const by = down === 1 ? `${divisionSign(lang)} 10` : "· 10";
  const label = [
    translate(lang, "a11y.ladderStart", { a: first }),
    ...(times === 0 ? [] : [translate(lang, down === 1 ? "a11y.ladderDown" : "a11y.ladderUp", { list: numbers.slice(1).map((n) => localDecimal(lang, n)).join(lang === "nb" ? "; " : ", ") })]),
    ...(counted === undefined ? [] : [translate(lang, times === 1 ? "a11y.ladderCountOne" : "a11y.ladderCount", { n: times })]),
  ].join(" ");
  const solved = x !== undefined && power !== undefined && number !== undefined;
  return (
    <div className="mkx-distance-step" data-testid="standard-form-step">
      <svg className="mkx-shape mkx-distance" viewBox={`0 0 ${WIDTH} ${FIRST + times * PITCH + 10}`} role="img" aria-label={label} data-testid="standard-form-figure">
        {numbers.map((written, i) => {
          const [whole = "", decimals] = localDecimal(lang, written).split(lang === "nb" ? "," : ".");
          const y = FIRST + i * PITCH;
          return (
            <g key={written} data-testid="standard-form-number" data-number={written}>
              <text className={size} x={place.mark} y={y} textAnchor="end">
                {whole}
              </text>
              {decimals === undefined ? null : (
                <text className={size} x={place.mark} y={y}>
                  {`${lang === "nb" ? "," : "."}${decimals}`}
                </text>
              )}
              {i === 0 ? null : (
                <>
                  <path className="mkx-distance__bracket" d={`M ${place.arrow} ${y - PITCH - 5} c 18 4 18 ${PITCH - 8} 0 ${PITCH - 4} m 7 -6 l -7 6 l 8 3`} />
                  <text className="mkx-distance__km" x={place.arrow + 22} y={y - PITCH / 2} data-testid="standard-form-by">
                    {by}
                  </text>
                  {counted === undefined ? null : (
                    <>
                      <circle className="mkx-travel__road" cx={place.arrow + 92} cy={y - PITCH / 2 - 5} r={11} />
                      <text className="mkx-distance__km" x={place.arrow + 92} y={y - PITCH / 2} textAnchor="middle" data-testid="standard-form-count">
                        {i}
                      </text>
                    </>
                  )}
                </>
              )}
            </g>
          );
        })}
      </svg>
      {solved ? (
        <ul className="mkx-cuboid__lines">
          <li className="mkx-cuboid__working" data-testid="standard-form-solved">
            {/* The raised exponent is also said in words, and on a narrow screen the working breaks before the equals sign only. */}
            <span aria-hidden="true">
              <span className="mkx-cuboid__total">{`${localDecimal(lang, first)} · ${powerText(10, power)}`}</span> <span className="mkx-cuboid__total">{`= ${localDecimal(lang, number)}`}</span>
            </span>
            <span className="mkx-visually-hidden">{translate(lang, power < 0 ? "a11y.standardSolvedSmall" : "a11y.standardSolved", { a: first, b: Math.abs(power), v: number })}</span>
          </li>
        </ul>
      ) : null}
    </div>
  );
}

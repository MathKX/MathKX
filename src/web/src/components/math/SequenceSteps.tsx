// specs/058: a term of a sequence that changes by the same amount each time. The three terms given stand in boxes with
// their numbers under them, and the term asked for in a box of its own after a gap. The help first marks the change
// between the terms, `change`, then the steps from the first term to the one asked for, `steps`, and on its last step
// gives the term, `x`, with the working. The service supplies every number; this only draws them. The figure is described
// in words, so its drawing never carries the meaning alone.
import { Fragment } from "react";
import { formatNumber, translate, type Lang } from "../../i18n";

export interface NumberSequenceState {
  first?: number;
  second?: number;
  third?: number;
  /** The number of the term asked for. */
  position?: number;
  /** From one term to the next: below 0 when the sequence falls. */
  change?: number;
  /** From the step that counts them: the steps from the first term to the one asked for. */
  steps?: number;
  /** Only on the step that names the answer: the change without its sign, what the steps come to, and the term. */
  size?: number;
  moved?: number;
  x?: number;
}

const WIDTH = 320;
const BOX = 54;
const HIGH = 38;
const TOP = 46;
const BELOW = TOP + HIGH;
/** The middle of each box: the three terms given, then the one asked for, after the dots. */
const GIVEN = [30, 108, 186] as const;
const ASKED = WIDTH - 30;
const DOTS = (GIVEN[2] + ASKED) / 2;
const BRACKET = BELOW + 36;

const signed = (change: number) => (change > 0 ? `+ ${change}` : `− ${-change}`);

/** The boxes; with `label` an image with that description, without it hidden. */
export function NumberSequenceFigure({
  terms,
  position,
  change,
  steps,
  x,
  label,
  lang,
}: {
  terms: readonly [number, number, number];
  position: number;
  change?: number | undefined;
  steps?: number | undefined;
  x?: number | undefined;
  label?: string | undefined;
  lang: Lang;
}) {
  const role = label === undefined ? { "aria-hidden": true as const } : { role: "img", "aria-label": label };
  const box = (at: number, text: string, number: number, asked: boolean) => (
    <g key={at}>
      <rect className={`mkx-sequence__box${asked ? " mkx-sequence__box--asked" : ""}`} x={at - BOX / 2} y={TOP} width={BOX} height={HIGH} rx={6} />
      <text className="mkx-sequence__value" x={at} y={TOP + 27} textAnchor="middle" data-testid={asked ? "sequence-asked" : "sequence-term"}>
        {text}
      </text>
      <text className="mkx-sequence__position" x={at} y={BELOW + 21} textAnchor="middle" data-testid="sequence-position">
        {translate(lang, "a11y.sequencePosition", { n: number })}
      </text>
    </g>
  );
  return (
    <svg className="mkx-shape mkx-sequence" viewBox={`0 0 ${WIDTH} ${BRACKET + 40}`} {...role} data-testid="sequence-figure" data-values={`${terms.join(" ")} ${position}`}>
      {change === undefined
        ? null
        : GIVEN.slice(0, 2).map((from, i) => {
            const to = GIVEN[i + 1] ?? from;
            const middle = (from + to) / 2;
            return (
              <g key={from} data-testid="sequence-change">
                <path className="mkx-sequence__arc" d={`M ${from + 6} ${TOP - 3} Q ${middle} ${TOP - 30} ${to - 6} ${TOP - 3}`} />
                <path className="mkx-sequence__tip" d={`M ${to - 4} ${TOP - 2} l -10 -2 l 6 -7 z`} />
                <text className="mkx-sequence__label" x={middle} y={20} textAnchor="middle">
                  {signed(change)}
                </text>
              </g>
            );
          })}
      {terms.map((term, i) => box(GIVEN[i] ?? 0, formatNumber(term), i + 1, false))}
      <text className="mkx-sequence__value" x={DOTS} y={TOP + 24} textAnchor="middle">
        …
      </text>
      {box(ASKED, x === undefined ? "?" : formatNumber(x), position, true)}
      {steps === undefined ? null : (
        <g data-testid="sequence-steps">
          <path className="mkx-sequence__arc" d={`M ${GIVEN[0]} ${BRACKET - 6} V ${BRACKET + 6} H ${ASKED} V ${BRACKET - 6}`} />
          <text className="mkx-sequence__label" x={(GIVEN[0] + ASKED) / 2} y={BRACKET + 30} textAnchor="middle" data-testid="sequence-count">
            {translate(lang, "a11y.sequenceCount", { k: steps })}
          </text>
        </g>
      )}
    </svg>
  );
}

export function describeNumberSequence(
  lang: Lang,
  terms: readonly [number, number, number],
  position: number,
  { change, steps, x }: Pick<NumberSequenceState, "change" | "steps" | "x">,
) {
  const [a, b, c] = terms;
  return [
    translate(lang, x === undefined ? "a11y.sequenceTerms" : "a11y.sequenceTermsSolved", { a, b, c, n: position }),
    ...(change === undefined ? [] : [translate(lang, change > 0 ? "a11y.sequenceRising" : "a11y.sequenceFalling", { s: Math.abs(change) })]),
    ...(steps === undefined ? [] : [translate(lang, "a11y.sequenceWalked", { n: position, k: steps })]),
    ...(x === undefined ? [] : [translate(lang, "a11y.sequenceSolved", { n: position, x })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function NumberSequenceStep({ a, b, c, d, state, lang }: { a: number; b: number; c: number; d: number; state: NumberSequenceState; lang: Lang }) {
  const terms = [state.first ?? a, state.second ?? b, state.third ?? c] as const;
  const { position = d, change, steps, size, moved, x } = state;
  return (
    <div className="mkx-sequence-step" data-testid="sequence-step">
      <NumberSequenceFigure terms={terms} position={position} change={change} steps={steps} x={x} label={describeNumberSequence(lang, terms, position, state)} lang={lang} />
      {steps === undefined ? null : (
        <ul className="mkx-cuboid__lines" data-testid="sequence-working">
          <li className="mkx-cuboid__working">{translate(lang, "a11y.sequenceStepsWorking", { n: position, k: steps })}</li>
          {change === undefined || size === undefined || moved === undefined || x === undefined ? null : (
            <li className="mkx-cuboid__working" data-testid="sequence-solved">
              {/* On a narrow screen the working breaks before an equals sign, and nowhere else. */}
              {translate(lang, change > 0 ? "a11y.sequenceWorkingRising" : "a11y.sequenceWorkingFalling", { a: terms[0], k: steps, s: size, m: moved, x })
                .split(/ (?==)/)
                .map((part, i) => (
                  <Fragment key={i}>
                    {i === 0 ? null : " "}
                    <span className="mkx-cuboid__total">{part}</span>
                  </Fragment>
                ))}
            </li>
          )}
        </ul>
      )}
    </div>
  );
}

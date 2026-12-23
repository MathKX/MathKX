// specs/078: a circle's diameter or radius from its circumference. The help shows the circle and its circumference straightened
// to a line, `around` cm; then that the diameter fits 3.14 `times` along it; then the diameter, and for a radius half of it. The
// service supplies every number; this only draws them, always the same size, and describes the figure in words.
import { localDecimal, translate, type Lang } from "../../i18n";
import { CircleFigure } from "./CircleFigure";
import { decimalText } from "./Decimals";
import { divisionSign } from "./MultiplicationFigures";

export interface CircleMeasureState {
  around?: string;
  /** How many times the diameter fits along the circumference, 3.14, from the step that says so. */
  times?: string;
  diameter?: number;
  radius?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

/** One step of the working; before the first step, the question's own circle. */
export function CircleMeasureStep({ a, b, state, lang }: { a: number; b: number; state: CircleMeasureState | undefined; lang: Lang }) {
  const { around = decimalText(a), times, diameter, radius, x } = state ?? {};
  const cm = `${localDecimal(lang, around)} cm`;
  // Along the line it is the diameter that fits, also when the question asks for the radius.
  const byRadius = b === 2 && times === undefined;
  const label = [
    translate(lang, "a11y.circleMeasureAround", { c: around }),
    ...(times === undefined ? [] : [translate(lang, "a11y.circleMeasureTimes")]),
    diameter !== undefined ? translate(lang, "a11y.circleAcross", { d: diameter }) : translate(lang, byRadius ? "a11y.circleMeasureFindRadius" : "a11y.circleMeasureFindDiameter"),
    ...(radius === undefined ? [] : [translate(lang, "a11y.circleMeasureRadius", { r: radius })]),
  ].join(" ");
  const lines = [
    ...(times === undefined ? [] : [[`${localDecimal(lang, times)} · ${diameter ?? "?"}`, `= ${localDecimal(lang, around)}`]]),
    ...(times === undefined || diameter === undefined ? [] : [[`${localDecimal(lang, around)} ${divisionSign(lang)} ${localDecimal(lang, times)}`, `= ${diameter}`]]),
    ...(diameter === undefined || radius === undefined ? [] : [[`${diameter} ${divisionSign(lang)} 2`, `= ${radius}`]]),
  ];
  return (
    <div className="mkx-circle-step" data-testid="circle-measure-step">
      <CircleFigure length={diameter ?? "?"} radius={byRadius} unrolled={times !== undefined} around={cm} label={label} />
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines" data-testid="circle-measure-working">
          {lines.map(([question, result], i) => (
            <li key={question} className="mkx-cuboid__working" data-testid={x !== undefined && i === lines.length - 1 ? "circle-measure-solved" : undefined}>
              {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
              <span className="mkx-cuboid__total">{question}</span> <span className="mkx-cuboid__total">{result}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

// specs/043: the missing number from the mean. The bars of the mean (specs/033), with the two numbers given as bars and
// the third a "?" on the baseline until the last step; the dashed line marks the mean throughout, as the question gives
// it. The working writes the total, 3 times the mean, and the two given added; on the last step the total less them,
// and the third bar is drawn to its height. The service supplies every number; this only draws them.
import { translate, type Lang } from "../../i18n";
import { MeanBars } from "./MeanBars";

export interface MeanMissingState {
  /** The two numbers given. */
  values?: number[];
  mean?: number;
  /** The sum of all three: 3 times the mean. */
  together?: number;
  /** The sum of the two given. */
  known?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

export function describeMeanMissing(
  lang: Lang,
  mean: number,
  b: number,
  c: number,
  together: number | undefined,
  known: number | undefined,
  x: number | undefined,
) {
  return [
    x === undefined
      ? translate(lang, "a11y.meanMissingBars", { a: mean, b, c })
      : translate(lang, "a11y.meanMissingShape", { a: mean, b, c, x }),
    ...(together === undefined || known === undefined
      ? []
      : [translate(lang, "a11y.meanMissingTotal", { t: together, k: known })]),
  ].join(" ");
}

/** One step of the working; before the first step, the question's own numbers. */
export function MeanMissingStep({
  a,
  b,
  c,
  state,
  lang,
}: {
  a: number;
  b: number;
  c: number | undefined;
  state: MeanMissingState;
  lang: Lang;
}) {
  const [first, second] = state.values ?? [b, c ?? 0];
  const mean = state.mean ?? a;
  return (
    <div className="mkx-mean-step" data-testid="missing-step">
      <MeanBars
        values={[first ?? b, second ?? c ?? 0, state.x ?? null]}
        x={mean}
        label={describeMeanMissing(
          lang,
          mean,
          first ?? b,
          second ?? c ?? 0,
          state.together,
          state.known,
          state.x,
        )}
      />
      {state.together !== undefined && state.known !== undefined ? (
        <ul className="mkx-cuboid__lines" data-testid="missing-working">
          <li className="mkx-mean__working">{`3 · ${mean} = ${state.together}`}</li>
          <li className="mkx-mean__working">{`${first} + ${second} = ${state.known}`}</li>
          {state.x !== undefined ? (
            <li className="mkx-mean__working">
              {`${state.together} − ${state.known}`}{" "}
              <span className="mkx-cuboid__total">{`= ${state.x}`}</span>
            </li>
          ) : null}
        </ul>
      ) : null}
    </div>
  );
}

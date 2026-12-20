// specs/051: putting a number in an expression. The working is written line by line under the expression a·x + b, which
// alone stands before the first step: first
// x swapped for its value, a · c + b, with the value marked; then the product worked first, p + b; then, on the last step
// only, the answer. The service supplies every number; this only writes them. The lines are text, so a screen reader
// reads them as they stand, and the marked value is also bold, so colour never carries the meaning alone.
import type { Lang } from "../../i18n";

export interface SubstitutionState {
  coefficient?: number;
  constant?: number;
  value?: number;
  /** The product worked first, a · c. */
  product?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

/** One step of the working; before the first step, the question's own expression alone. */
export function SubstitutionStep({
  a,
  b,
  state,
}: {
  a: number;
  b: number;
  c: number;
  state: SubstitutionState;
  lang: Lang;
}) {
  const coefficient = state.coefficient ?? a;
  const constant = state.constant ?? b;
  return (
    <div className="mkx-substitution" data-testid="substitution-step">
      <p className="mkx-substitution__line" data-testid="substitution-line">
        <span>{`${coefficient}x + ${constant}`}</span>
      </p>
      {state.value !== undefined ? (
        <p className="mkx-substitution__line" data-testid="substitution-line">
          <span>
            {"= "}
            {`${coefficient} · `}
            <strong
              className="mkx-substitution__value"
              data-testid="substitution-value"
            >
              {state.value}
            </strong>
            {` + ${constant}`}
          </span>
        </p>
      ) : null}
      {state.product !== undefined ? (
        <p className="mkx-substitution__line" data-testid="substitution-line">
          <span>{`= ${state.product} + ${constant}`}</span>
        </p>
      ) : null}
      {state.x !== undefined ? (
        <p
          className="mkx-substitution__line mkx-substitution__answer"
          data-testid="substitution-line"
        >
          <span>{`= ${state.x}`}</span>
        </p>
      ) : null}
    </div>
  );
}

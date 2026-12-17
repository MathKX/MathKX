// Why a form's request did not go through, when no single field is to blame (specs/007 FR-038): announced, and given the
// focus, because the pressed button was disabled meanwhile and had lost it. The fields come next. A form clears it when it
// is sent again, so the same failure twice is said twice.
import { useEffect, useRef, type ReactNode } from "react";
import { Alert } from "@digdir/designsystemet-react";

interface FormFailureProps {
  /** Nothing while there is no failure. The region is always there, so what appears in it is announced. */
  children: ReactNode;
  color?: "danger" | "warning";
  "data-testid": string;
}

export function FormFailure({ children, color = "danger", "data-testid": testId }: FormFailureProps) {
  const region = useRef<HTMLDivElement>(null);
  const failed = Boolean(children);
  useEffect(() => {
    if (failed) region.current?.focus();
  }, [failed]);
  return (
    <div ref={region} role="alert" tabIndex={-1}>
      {failed ? (
        <Alert data-color={color} data-size="sm" data-testid={testId}>
          {children}
        </Alert>
      ) : null}
    </div>
  );
}

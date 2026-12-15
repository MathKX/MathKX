// What was just done, where the button that did it may be gone: it takes the focus, so it is read and the keyboard keeps
// its place (specs/007 FR-038).
import { useEffect, useRef, type ReactNode } from "react";
import { Alert } from "@digdir/designsystemet-react";

export function Said({ children, "data-testid": testId }: { children: ReactNode; "data-testid": string }) {
  const text = useRef<HTMLDivElement>(null);
  useEffect(() => text.current?.focus(), []);
  return (
    <div ref={text} tabIndex={-1} data-testid={testId}>
      <Alert data-color="success" data-size="sm">
        {children}
      </Alert>
    </div>
  );
}

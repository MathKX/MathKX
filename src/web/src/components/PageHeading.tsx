// A page's h1 that takes focus when the page was reached by navigating inside the app, so keyboard and
// screen-reader users land at its start (specs/004 FR-016). On the app's first load focus stays where the browser puts it,
// unless `focus` says that the learner moved on within the page, as from one step of setup to the next. With `waits`, a
// notice above the page has the focus, and the heading takes it once the notice is gone.
import { useEffect, useRef, type ReactNode } from "react";
import { Heading } from "@digdir/designsystemet-react";
import { hasNavigatedInApp } from "../router";

export function PageHeading({ children, id, focus = false, waits = false, "data-testid": testId }: { children: ReactNode; id?: string; focus?: boolean; waits?: boolean; "data-testid"?: string }) {
  const ref = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    if (!waits && (focus || hasNavigatedInApp())) ref.current?.focus();
  }, [focus, waits]);
  return (
    <Heading level={1} data-size="lg" id={id} ref={ref} tabIndex={-1} className="mkx-page-heading" data-testid={testId}>
      {children}
    </Heading>
  );
}

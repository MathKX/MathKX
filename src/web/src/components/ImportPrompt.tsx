// "Add it to the profile" or "Don't add it" (specs/007 US4, FR-028; contracts/app.md "Guest work on sign-in").
import { useEffect, useRef, useState } from "react";
import { Alert, Button, Heading, Paragraph } from "@digdir/designsystemet-react";
import { translate, type Lang } from "../i18n";
import { movedOnInApp } from "../router";
import type { GuestWork } from "../state/guestWork";
import { useStore } from "../state/store";
import { focusPage } from "./focusPage";

/** "5 questions, 1 check, and 2 lessons". */
export function amountOfWork(lang: Lang, work: GuestWork): string {
  const parts = (["questions", "checks", "lessons"] as const)
    .filter((kind) => work[kind] > 0)
    .map((kind) => translate(lang, `guestWork.${kind}${work[kind] === 1 ? "One" : "Many"}`, { n: work[kind] }));
  return new Intl.ListFormat(lang, { type: "conjunction" }).format(parts);
}

/**
 * Asked after a sign-in, in place of the page, while the browser has guest work. On a shared device it may be someone
 * else's, so neither answer is the default: the two buttons look the same, neither has the focus, and Escape does nothing.
 */
export function ImportPrompt() {
  const { state, addGuestWork, discardGuestWork, postponeGuestWork } = useStore();
  const lang = state.language;
  const panel = useRef<HTMLDivElement>(null);
  const [busy, setBusy] = useState(false);
  const [failure, setFailure] = useState<"too-large" | "failed" | null>(null);
  useEffect(() => {
    panel.current?.focus();
    return movedOnInApp; // the page comes after the answer, also when the app was opened with the question
  }, []);
  if (!state.guestWork) return null;

  const add = async () => {
    setBusy(true);
    setFailure(null);
    const failed = await addGuestWork();
    setBusy(false);
    if (failed === null) return;
    setFailure(failed);
    panel.current?.focus(); // the pressed button was disabled meanwhile, or is gone
  };

  return (
    <div ref={panel} role="dialog" tabIndex={-1} aria-labelledby="guest-work-title" aria-describedby="guest-work-text" className="mkx-prose mkx-panel" data-testid="import-prompt">
      <Heading level={1} data-size="sm" id="guest-work-title">
        {translate(lang, "guestWork.title")}
      </Heading>
      <div id="guest-work-text">
        <Paragraph data-testid="import-work">{translate(lang, "guestWork.what", { work: amountOfWork(lang, state.guestWork) })}</Paragraph>
        <Paragraph>{translate(lang, "guestWork.shared")}</Paragraph>
        <Paragraph>{translate(lang, "guestWork.choice")}</Paragraph>
      </div>
      <div role="alert">
        {failure ? (
          <Alert data-color="warning" data-size="sm" data-testid="import-failed">
            {translate(lang, failure === "too-large" ? "guestWork.tooLarge" : "guestWork.failed")}
          </Alert>
        ) : null}
      </div>
      <div className="mkx-controls">
        {failure === "too-large" ? null : (
          <Button type="button" variant="secondary" data-size="md" className="mkx-target" disabled={busy} onClick={() => void add()} data-testid="import-add">
            {translate(lang, busy ? "guestWork.adding" : "guestWork.add")}
          </Button>
        )}
        <Button type="button" variant="secondary" data-size="md" className="mkx-target" disabled={busy} onClick={discardGuestWork} data-testid="import-discard">
          {translate(lang, "guestWork.dontAdd")}
        </Button>
        {failure ? (
          <Button type="button" variant="tertiary" data-size="md" className="mkx-target" disabled={busy} onClick={postponeGuestWork} data-testid="import-later">
            {translate(lang, "guestWork.later")}
          </Button>
        ) : null}
      </div>
    </div>
  );
}

/** How much of the guest work could not be added, until it has been read. */
export function LeftOutStatus() {
  const { state, dismissLeftOut } = useStore();
  const lang = state.language;
  if (state.mode !== "profile") return null;
  return (
    <div role="status" data-testid="left-out-status">
      {state.leftOut === 0 ? null : (
        <Alert data-color="info" data-size="sm" className="mkx-saving">
          <Paragraph>{translate(lang, state.leftOut === 1 ? "guestWork.leftOutOne" : "guestWork.leftOutMany", { n: state.leftOut })}</Paragraph>
          <Button type="button" variant="tertiary" data-size="sm" className="mkx-target" onClick={() => (focusPage(), dismissLeftOut())} data-testid="left-out-dismiss">
            {translate(lang, "guestWork.close")}
          </Button>
        </Alert>
      )}
    </div>
  );
}

// What a signed-in learner is told about their record and session (specs/007 contracts/app.md "Modes" and "Signed in",
// research R11): the saving status above the page, and what stands in place of the page when it cannot be shown.
import { useEffect, useRef, useState } from "react";
import { Alert, Button, Paragraph } from "@digdir/designsystemet-react";
import { translate } from "../i18n";
import { useRouter } from "../router";
import { useStore } from "../state/store";

/** "Could not be saved", while it is tried again, or once when some work is lost. Always there, so it is announced. */
export function SavingStatus() {
  const { state, dismissSaving } = useStore();
  const lang = state.language;
  if (state.mode !== "profile") return null;
  return (
    <div role="status" data-testid="saving-status" data-saving={state.saving ?? undefined}>
      {state.saving === null ? null : (
        <Alert data-color="warning" data-size="sm" className="mkx-saving">
          <Paragraph>{translate(lang, state.saving === "retrying" ? "profile.savingRetrying" : "profile.savingDropped")}</Paragraph>
          {state.saving === "dropped" ? (
            <Button type="button" variant="tertiary" data-size="sm" className="mkx-target" onClick={dismissSaving} data-testid="saving-dismiss">
              {translate(lang, "profile.savingDismiss")}
            </Button>
          ) : null}
        </Alert>
      )}
    </div>
  );
}

/** The profile is to be deleted, or a sign-in has cancelled that (FR-031), until it is read. Always there, as above. */
export function DeletionStatus() {
  const { state, dismissDeletion } = useStore();
  const { path } = useRouter();
  const lang = state.language;
  const notice = useRef<HTMLDivElement>(null);
  const requested = state.deletion === "requested";
  useEffect(() => {
    if (requested) notice.current?.focus(); // the page with the pressed button is gone
  }, [requested, path]);
  return (
    <div ref={notice} tabIndex={-1} role="status" data-testid="deletion-status">
      {state.deletion === null ? null : (
        <Alert data-color="info" data-size="sm" className="mkx-saving">
          <Paragraph>{translate(lang, requested ? "profile.deletionRequested" : "profile.deletionCancelled")}</Paragraph>
          <Button type="button" variant="tertiary" data-size="sm" className="mkx-target" onClick={dismissDeletion} data-testid="deletion-dismiss">
            {translate(lang, "profile.savingDismiss")}
          </Button>
        </Alert>
      )}
    </div>
  );
}

/** Signing out stopped, because work is not saved: nothing is lost without the learner choosing it (FR-021). */
export function UnsavedWork() {
  const { state, signOut } = useStore();
  const { navigate } = useRouter();
  const lang = state.language;
  const panel = useRef<HTMLDivElement>(null);
  useEffect(() => panel.current?.focus(), []);
  const leave = async (anyway: boolean) => {
    if (await signOut(anyway, state.everywhere)) navigate("/");
  };
  return (
    <div ref={panel} role="alertdialog" tabIndex={-1} aria-labelledby="unsaved-title" aria-describedby="unsaved-text" className="mkx-prose mkx-panel" data-testid="unsaved-work">
      <Paragraph id="unsaved-title">
        <strong>{translate(lang, state.unsaved === 1 ? "profile.unsavedOne" : "profile.unsavedMany", { n: state.unsaved })}</strong>
      </Paragraph>
      <Paragraph id="unsaved-text">{translate(lang, "profile.unsavedChoice")}</Paragraph>
      <div className="mkx-controls">
        <Button type="button" variant="primary" data-size="md" className="mkx-target" onClick={() => void leave(false)} data-testid="unsaved-retry">
          {translate(lang, "profile.tryAgain")}
        </Button>
        <Button type="button" variant="secondary" data-color="danger" data-size="md" className="mkx-target" onClick={() => void leave(true)} data-testid="unsaved-anyway">
          {translate(lang, "profile.signOutAnyway")}
        </Button>
      </div>
    </div>
  );
}

function TryAgain({ text, testId, onRetry }: { text: string; testId: string; onRetry: () => Promise<void> }) {
  const { state } = useStore();
  const [busy, setBusy] = useState(false);
  const retry = async () => {
    setBusy(true);
    await onRetry();
    setBusy(false);
  };
  return (
    <Alert data-color="warning" role="alert" className="mkx-prose" data-testid={testId}>
      <Paragraph>{text}</Paragraph>
      <div className="mkx-controls">
        <Button type="button" data-size="md" className="mkx-target" disabled={busy} onClick={() => void retry()} data-testid={`${testId}-retry`}>
          {translate(state.language, "profile.tryAgain")}
        </Button>
      </div>
    </Alert>
  );
}

/** Signed in, but the record did not load. */
export function RecordFailed() {
  const { state, retryRecord } = useStore();
  return <TryAgain text={translate(state.language, "profile.recordFailed")} testId="record-failed" onRetry={retryRecord} />;
}

/** The tab was hidden, and the service has not said whether this is still the same learner's session. */
export function CoverFailed() {
  const { state, uncover } = useStore();
  return <TryAgain text={translate(state.language, "profile.coverFailed")} testId="cover-failed" onRetry={uncover} />;
}

/** The service ended the session while the learner was working. After signing in they are back at this address. */
export function SessionEnded() {
  const { state } = useStore();
  const { navigate } = useRouter();
  const lang = state.language;
  return (
    <Alert data-color="info" role="alert" className="mkx-prose" data-testid="session-ended">
      <Paragraph>{translate(lang, state.unsure === null ? "profileErrors.signed-out" : `profile.${state.unsure}Unknown`)}</Paragraph>
      <div className="mkx-controls">
        <Button type="button" data-size="md" className="mkx-target" onClick={() => navigate("/sign-in")} data-testid="session-ended-sign-in">
          {translate(lang, "profile.signIn")}
        </Button>
      </div>
    </Alert>
  );
}

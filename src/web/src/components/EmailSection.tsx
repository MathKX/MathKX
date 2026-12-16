// The recovery address in settings and in setup's third step (specs/007 contracts/app.md "Settings" and "Setup"; US1, US5
// scenarios 1 and 2, FR-018, FR-019; DL-022).
// A new address waits until the code sent to it is typed, and the confirmed one is used until then. What is shown is what
// the service last said, never what the page expects it to be: another tab may have changed it.
import { useEffect, useRef, useState, type FormEvent, type ReactNode } from "react";
import { Alert, Button, Heading, Paragraph } from "@digdir/designsystemet-react";
import type { ProfileSettingsDto } from "../api/types";
import { translate, type Lang } from "../i18n";
import { useStore } from "../state/store";
import { EmailCodeField } from "./EmailCodeField";
import { FormField } from "./FormField";
import { Said } from "./Said";

type Addresses = ProfileSettingsDto["email"];

interface EmailSectionProps {
  lang: Lang;
  email: Addresses | "loading" | "failed";
  /** Loads the settings again: after a change, and after one that had no answer. Null when they could not be loaded. */
  onChanged: () => Promise<ProfileSettingsDto | null>;
  /** In setup: the step's heading, with the ID `setup-step`, and the way on without an address. The page moves on by itself once one is confirmed. */
  setup?: { heading: ReactNode; onWithout: () => void };
}

interface Done {
  text: string;
  email?: string;
}
type Work = "send" | "verify" | "cancel" | "remove";

export function EmailSection({ lang, email, onChanged, setup }: EmailSectionProps) {
  const { requestEmail, verifyEmail, cancelPendingEmail, removeEmail } = useStore();
  const [view, setView] = useState<"shown" | "edit" | "remove">("shown");
  const [address, setAddress] = useState("");
  const [code, setCode] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<{ work: Work; code: string } | null>(null);
  const [said, setSaid] = useState<Done | null>(null);
  const [lost, setLost] = useState<string | null>(null); // the address of a send that had no answer
  const heading = useRef<HTMLHeadingElement>(null);
  const section = useRef<HTMLElement>(null);

  /** Makes one change, shows the address as the service then has it, and says what was done, given what it then has. */
  const change = async (work: Work, call: () => Promise<string | null>, done: (now: Addresses | undefined) => Done, next?: () => Promise<void>) => {
    if (busy) return;
    setBusy(true);
    setError(null);
    setSaid(null);
    const answer = await call();
    if (answer === null) return; // signed out meanwhile
    if (answer === "changed" && next) {
      await next();
      return;
    }
    if (answer === "changed") {
      setCode("");
      const now = await onChanged();
      setLost(null);
      setView("shown");
      setSaid(done(now?.email));
    } else {
      if (!REFUSALS.has(answer)) {
        await onChanged(); // it may have been made, with only the answer lost
        if (work === "remove") setView("shown");
      }
      setError({ work, code: answer });
    }
    setBusy(false);
  };
  const send = (to: string, again = false) =>
    change(
      "send",
      async () => {
        const answer = await requestEmail(to);
        if (answer !== null && answer !== "changed" && !REFUSALS.has(answer)) {
          setLost(to);
          setCode(""); // a new code may have stopped the one that was typed
        }
        return answer;
      },
      () => ({ text: again ? "settings.emailSentAgain" : "settings.emailSent", email: to }),
    );

  const open = (next: "edit" | "remove", from = "") => {
    setAddress(from);
    setError(null);
    setSaid(null);
    setLost(null);
    setView(next);
  };
  const close = () => {
    setError(null);
    setView("shown");
    (heading.current ?? section.current)?.focus(); // the pressed button is gone
  };
  // On without an address: only once none is left waiting on the service. One confirmed elsewhere meanwhile moves the page on itself.
  const goOn = setup && (async () => {
    if (!(await onChanged())?.email.verified) setup.onWithout();
  });
  const cancel = () => void change("cancel", cancelPendingEmail, (now) => ({ text: cancelled(verified, now) }), goOn);

  const fieldError = (work: Work, codes: Record<string, string>) => {
    const key = error?.work === work ? codes[error.code] : undefined;
    return key === undefined ? undefined : translate(lang, key);
  };
  const addressError = fieldError("send", { "invalid-email": "settings.emailInvalid" });
  const codeError = fieldError("verify", CODE_ERRORS);
  const failure = error === null || addressError !== undefined || codeError !== undefined ? null : failureText(error.work, error.code);

  const { verified, pending } = typeof email === "string" ? { verified: null, pending: null } : email;
  // A send without an answer that the service did take: its code is on the way, and the next thing to do is to type it.
  const editing = view === "edit" && (!pending || pending !== lost);
  const addressForm = (
    <form
      onSubmit={(event: FormEvent) => {
        event.preventDefault();
        void send(address.trim());
      }}
      className="mkx-sign-in__form"
      noValidate
    >
      <FormField
        label={translate(lang, verified ? "settings.emailNewLabel" : "settings.emailLabel")}
        type="email"
        value={address}
        onChange={setAddress}
        autoComplete="email"
        autoCapitalize="none"
        autoFocus={editing}
        error={addressError}
        data-testid="email-address"
      />
      <div className="mkx-controls">
        <Action type="submit" variant="secondary" busy={busy} testId="email-send">
          {translate(lang, busy ? "settings.emailSending" : "settings.emailSend")}
        </Action>
        {editing ? (
          <Action variant="tertiary" busy={busy} onClick={close} testId="email-edit-cancel">
            {translate(lang, "settings.emailBack")}
          </Action>
        ) : null}
        {setup ? <Without lang={lang} busy={busy} onClick={pending ? cancel : setup.onWithout} /> : null}
      </div>
    </form>
  );

  return (
    <section ref={section} tabIndex={-1} aria-labelledby={setup ? "setup-step" : "settings-email"} className={setup ? "mkx-codes" : undefined}>
      {setup ? (
        setup.heading
      ) : (
        <Heading level={2} data-size="sm" id="settings-email" ref={heading} tabIndex={-1}>
          {translate(lang, "settings.emailTitle")}
        </Heading>
      )}
      <Paragraph>{translate(lang, "settings.emailWhat")}</Paragraph>
      <Paragraph>{translate(lang, "settings.emailWho")}</Paragraph>
      {said ? <Said data-testid="email-said">{translate(lang, said.text, said.email === undefined ? undefined : { email: said.email })}</Said> : null}
      <div role="alert">
        {failure ? (
          <Alert data-color="danger" data-size="sm" data-testid="email-error">
            {translate(lang, failure)}
          </Alert>
        ) : null}
      </div>
      {email === "loading" ? (
        <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>
      ) : email === "failed" ? (
        <>
          <Alert data-color="warning" data-size="sm" role="alert" data-testid="email-failed">
            <Paragraph>{translate(lang, "settings.emailFailed")}</Paragraph>
            <Button type="button" variant="tertiary" data-size="sm" className="mkx-target" onClick={() => void onChanged()} data-testid="email-retry">
              {translate(lang, "profile.tryAgain")}
            </Button>
          </Alert>
          {setup ? (
            <div className="mkx-controls">
              <Without lang={lang} busy={busy} onClick={cancel} />
            </div>
          ) : null}
        </>
      ) : view === "remove" && verified ? (
        <RemoveAddress lang={lang} busy={busy} onRemove={() => void change("remove", removeEmail, () => ({ text: "settings.emailRemoved" }))} onKeep={close} />
      ) : (
        <>
          {verified ? (
            <Paragraph className="mkx-address" data-testid="email-verified">
              {translate(lang, "settings.emailVerified", { email: verified })}
            </Paragraph>
          ) : null}
          {pending ? (
            <Paragraph className="mkx-address" data-testid="email-pending">
              {translate(lang, verified ? "settings.emailPendingKeeps" : "settings.emailPending", { email: pending })}
            </Paragraph>
          ) : null}
          {editing || (!verified && !pending) ? (
            addressForm
          ) : pending ? (
            <form
              onSubmit={(event: FormEvent) => {
                event.preventDefault();
                void change("verify", () => verifyEmail(code), () => ({ text: "settings.emailConfirmed" }));
              }}
              className="mkx-sign-in__form"
              noValidate
            >
              <EmailCodeField lang={lang} value={code} onChange={setCode} error={codeError} data-testid="email-code" />
              <div className="mkx-controls">
                <Action type="submit" variant="primary" busy={busy} testId="email-verify">
                  {translate(lang, "settings.emailConfirm")}
                </Action>
                <Action variant="secondary" busy={busy} onClick={() => void send(pending, true)} testId="email-again">
                  {translate(lang, "emailCode.again")}
                </Action>
                <Action variant="tertiary" busy={busy} onClick={() => open("edit", pending)} testId="email-change">
                  {translate(lang, "settings.emailChange")}
                </Action>
                <Action variant="tertiary" busy={busy} onClick={cancel} testId="email-cancel">
                  {translate(lang, verified ? "settings.emailCancel" : "settings.emailWithout")}
                </Action>
              </div>
            </form>
          ) : null}
          {!editing && verified ? (
            <div className="mkx-controls">
              {pending ? null : (
                <Action variant="secondary" busy={busy} onClick={() => open("edit")} testId="email-change">
                  {translate(lang, "settings.emailChange")}
                </Action>
              )}
              <Action variant="tertiary" busy={busy} onClick={() => open("remove")} testId="email-remove">
                {translate(lang, "settings.emailRemove")}
              </Action>
            </div>
          ) : null}
        </>
      )}
    </section>
  );
}

/** Says what is lost before the address is removed (FR-019). */
function RemoveAddress({ lang, busy, onRemove, onKeep }: { lang: Lang; busy: boolean; onRemove: () => void; onKeep: () => void }) {
  const panel = useRef<HTMLDivElement>(null);
  useEffect(() => panel.current?.focus(), []);
  return (
    <div ref={panel} role="group" tabIndex={-1} aria-labelledby="email-remove-title" aria-describedby="email-remove-what" className="mkx-panel mkx-codes" data-testid="email-remove-panel">
      <Heading level={3} data-size="xs" id="email-remove-title">
        {translate(lang, "settings.emailRemoveTitle")}
      </Heading>
      <Paragraph id="email-remove-what">{translate(lang, "settings.emailRemoveWhat")}</Paragraph>
      <div className="mkx-controls">
        <Action variant="primary" busy={busy} onClick={onRemove} testId="email-remove-yes">
          {translate(lang, "settings.emailRemove")}
        </Action>
        <Action variant="secondary" busy={busy} onClick={onKeep} testId="email-remove-no">
          {translate(lang, "settings.emailKeep")}
        </Action>
      </div>
    </div>
  );
}

interface ActionProps {
  type?: "button" | "submit";
  variant: "primary" | "secondary" | "tertiary";
  busy: boolean;
  onClick?: () => void;
  testId: string;
  children: ReactNode;
}

const Action = ({ type = "button", variant, busy, onClick, testId, children }: ActionProps) => (
  <Button type={type} variant={variant} data-size="md" className="mkx-target" disabled={busy} onClick={onClick} data-testid={testId}>
    {children}
  </Button>
);

const Without = ({ lang, busy, onClick }: { lang: Lang; busy: boolean; onClick: () => void }) => (
  <Action variant="secondary" busy={busy} onClick={onClick} testId="email-without">
    {translate(lang, "settings.emailWithout")}
  </Action>
);

/** Another tab can have confirmed the new address first, and cancelling does not bring the old one back. */
const cancelled = (before: string | null | undefined, now: Addresses | undefined) =>
  now === undefined || (now.verified ?? null) !== (before ?? null) ? "settings.emailNoneWaiting" : before ? "settings.emailCancelled" : "settings.emailNotAdded";

const CODE_ERRORS: Record<string, string> = { "no-match": "emailCode.wrong", "code-expired": "emailCode.expired" };

/** The service said no to these, so nothing was changed. */
const REFUSALS = new Set(["invalid-email", "no-match", "code-expired", "too-many-tries", "csrf"]);

/** Too many sends are counted over an hour, and too many wrong codes over minutes (R3, R5). */
const failureText = (work: Work, code: string) =>
  code === "too-many-tries" && work === "send" ? "settings.emailTooMany" : REFUSALS.has(code) ? `profileErrors.${code}` : "settings.emailUnanswered";

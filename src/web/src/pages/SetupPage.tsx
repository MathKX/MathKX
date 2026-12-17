// "Create a profile" (specs/007 contracts/app.md "Setup"; US1, FR-001 to FR-005, FR-018): the ID and a password, the
// details to keep, an optional recovery address, and done. The step, the password, and the codes are this page's own
// state: never in the store, the browser's storage, or the address. Until the second step is confirmed there is no
// profile, so a reload starts again. After that the learner is signed in, and only the last two steps are left. Where the
// service sends no email (research R8), there is no step for the address, and the last step is the third.
import { useCallback, useEffect, useRef, useState, type FormEvent, type ReactNode } from "react";
import { Alert, Button, Checkbox, Paragraph } from "@digdir/designsystemet-react";
import type { ProfileSettingsDto, SetupOfferDto } from "../api/types";
import { EmailSection } from "../components/EmailSection";
import { amountOfWork } from "../components/ImportPrompt";
import { FormFailure } from "../components/FormFailure";
import { focusPage } from "../components/focusPage";
import { PageHeading } from "../components/PageHeading";
import { PasswordField, isPasswordRule } from "../components/PasswordField";
import { RecoveryCodes } from "../components/RecoveryCodes";
import { translate, type Lang } from "../i18n";
import { Link } from "../router";
import { saveTextFile } from "../saveTextFile";
import { workOf } from "../state/guestWork";
import { loadDevice, saveDevice } from "../state/storage";
import { useStore } from "../state/store";

export const ID_REMINDER_FILE = "mathkx-id.txt";

export function idReminderText(lang: Lang, learnerId: string): string {
  const address = `${window.location.origin}/sign-in`;
  return [translate(lang, "setup.fileTitle"), "", translate(lang, "setup.fileId", { learnerId }), translate(lang, "setup.fileAddress", { address }), "", translate(lang, "setup.fileNoPassword"), ""].join("\n");
}

type Step = 1 | 2 | 3 | 4;

/** A setup whose password was accepted: it waits, for a day, to be confirmed. */
interface Pending {
  setupToken: string;
  learnerId: string;
  codes: readonly string[];
}

export function SetupPage() {
  const { state } = useStore();
  const lang = state.language;
  // A signed-in learner is here again after something else took the page's place, such as a record that could not be loaded.
  const afterCreated: Step = state.emailOffered ? 3 : 4;
  const [step, setStep] = useState<Step>(state.mode === "profile" ? afterCreated : 1);
  const [resumed] = useState(step === 3);
  const [pending, setPending] = useState<Pending | null>(null);
  const [password, setPassword] = useState("");
  const [again, setAgain] = useState("");
  const [expired, setExpired] = useState(false);
  const [verified, setVerified] = useState<string | null>(null);

  return (
    <section className="mkx-prose mkx-setup" data-testid="setup-page" lang={lang}>
      {step === 1 ? (
        <ChoosePassword
          password={password}
          onPassword={setPassword}
          again={again}
          onAgain={setAgain}
          expired={expired}
          onAccepted={(accepted) => {
            setPending(accepted);
            setStep(2);
          }}
        />
      ) : step === 2 && pending ? (
        <KeepDetails
          {...pending}
          onCreated={() => {
            setPassword("");
            setAgain("");
            setPending(null);
            setStep(afterCreated);
          }}
          onExpired={() => {
            setPending(null);
            setExpired(true);
            setStep(1);
          }}
        />
      ) : step === 3 ? (
        <AddEmail
          fresh={!resumed}
          onDone={(address) => {
            setVerified(address);
            setStep(4);
          }}
        />
      ) : (
        <Done verified={verified} />
      )}
    </section>
  );
}

function StepHeading({ step, lang, focus = step > 1, children }: { step: Step; lang: Lang; focus?: boolean; children: ReactNode }) {
  const steps = useStore().state.emailOffered ? 4 : 3;
  return (
    <PageHeading id="setup-step" focus={focus} data-testid={`setup-step-${step}`}>
      <span className="mkx-setup__count">
        {translate(lang, "setup.step", { n: Math.min(step, steps), steps })}
        {/* The count is on a line of its own by style only, and NVDA read "Step 1 of 4Choose a password" (T098). */}
        <br />
      </span>{" "}
      {children}
    </PageHeading>
  );
}

interface ChoosePasswordProps {
  password: string;
  onPassword: (password: string) => void;
  again: string;
  onAgain: (again: string) => void;
  /** An earlier setup waited too long, so this is a new one. */
  expired: boolean;
  onAccepted: (pending: Pending) => void;
}

/** Step 1. Nothing is stored before the service has accepted the password. */
function ChoosePassword({ password, onPassword, again, onAgain, expired, onAccepted }: ChoosePasswordProps) {
  const { state, startSetup, choosePassword } = useStore();
  const lang = state.language;
  const [offer, setOffer] = useState<SetupOfferDto | null>(null);
  const [notOffered, setNotOffered] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [shown, setShown] = useState(false);
  // The error's code, not its text, so a language switch shows it in the new language.
  const [error, setError] = useState<string | null>(null);
  const [newId, setNewId] = useState<"id-taken" | "offer-expired" | null>(null);

  const ask = async (): Promise<boolean> => {
    setNotOffered(null);
    const answer = await startSetup();
    if (typeof answer === "string") {
      setOffer(null);
      setNotOffered(answer);
      return false;
    }
    setOffer(answer);
    return true;
  };
  const asked = useRef(false); // offers are counted against an hourly limit, so one is asked for once
  useEffect(() => {
    if (asked.current) return;
    asked.current = true;
    void ask();
  });

  const onSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (busy || !offer) return;
    setBusy(true);
    setError(null);
    setNewId(null);
    const answer: Awaited<ReturnType<typeof choosePassword>> = password === again ? await choosePassword(offer.offer, password) : await Promise.resolve({ code: "mismatch" }); // later, so the same slip twice is said twice
    if ("setupToken" in answer) {
      onAccepted({ setupToken: answer.setupToken, learnerId: offer.learnerId, codes: answer.recoveryCodes });
      return;
    }
    if (answer.offer) {
      setOffer(answer.offer);
      setNewId("id-taken");
    } else if (answer.code === "setup-expired") {
      if (await ask()) setNewId("offer-expired");
    } else setError(answer.code);
    setBusy(false);
  };

  const work = workOf(state);
  const failure = error === null || error === "mismatch" || isPasswordRule(error) ? null : (START_ERRORS[error] ?? "profileErrors.unreachable");
  return (
    <>
      <StepHeading step={1} lang={lang} focus={expired}>
        {translate(lang, "setup.passwordTitle")}
      </StepHeading>
      {expired ? (
        <Alert data-color="warning" data-size="sm" role="alert" data-testid="setup-expired">
          {translate(lang, "profileErrors.setup-expired")}
        </Alert>
      ) : null}
      <Paragraph>{translate(lang, "setup.what")}</Paragraph>
      <Paragraph>
        <Link to="/privacy" className="mkx-inline-target" data-testid="setup-privacy">
          {translate(lang, "setup.privacy")}
        </Link>
      </Paragraph>
      {work ? <Paragraph data-testid="setup-work">{translate(lang, "setup.work", { work: amountOfWork(lang, work) })}</Paragraph> : null}
      {notOffered !== null ? (
        <Alert data-color="warning" data-size="sm" role="alert" data-testid="setup-not-offered">
          <Paragraph>{translate(lang, START_ERRORS[notOffered] ?? "profileErrors.unreachable")}</Paragraph>
          <Button type="button" variant="tertiary" data-size="sm" className="mkx-target" onClick={() => (focusPage(), void ask())} data-testid="setup-ask-again">
            {translate(lang, "profile.tryAgain")}
          </Button>
        </Alert>
      ) : offer === null ? (
        <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>
      ) : null}
      {offer === null ? null : (
        <>
          <LearnerId lang={lang} learnerId={offer.learnerId} />
          <FormFailure color="warning" data-testid="setup-new-id">
            {newId ? translate(lang, newId === "id-taken" ? "profileErrors.id-taken" : "setup.offerExpired") : null}
          </FormFailure>
          <FormFailure data-testid="setup-error">{failure ? translate(lang, failure) : null}</FormFailure>
          <form onSubmit={onSubmit} className="mkx-sign-in__form" noValidate>
            {/* So a password manager knows whose password this is. */}
            <input type="text" name="username" autoComplete="username" value={offer.learnerId} readOnly hidden />
            <PasswordField
              label={translate(lang, "setup.password")}
              description={translate(lang, "setup.passwordRules")}
              value={password}
              onChange={onPassword}
              autoComplete="new-password"
              shown={shown}
              error={isPasswordRule(error) ? translate(lang, `profileErrors.${error}`) : undefined}
              data-testid="setup-password"
            />
            <PasswordField
              label={translate(lang, "setup.passwordAgain")}
              value={again}
              onChange={onAgain}
              autoComplete="new-password"
              shown={shown}
              error={error === "mismatch" ? translate(lang, "setup.mismatch") : undefined}
              data-testid="setup-password-again"
            />
            <Checkbox label={translate(lang, "setup.showPassword")} checked={shown} onChange={(e) => setShown(e.currentTarget.checked)} data-testid="setup-show" />
            <div className="mkx-controls">
              <Button type="submit" variant="primary" data-size="md" className="mkx-target" disabled={busy} data-testid="setup-next">
                {translate(lang, "setup.next")}
              </Button>
            </div>
          </form>
        </>
      )}
      <Paragraph>
        <Link to="/sign-in" className="mkx-inline-target">
          {translate(lang, "setup.haveProfile")}
        </Link>
      </Paragraph>
    </>
  );
}

/** The ID, to copy, with what it is and is not. */
function LearnerId({ lang, learnerId, children }: { lang: Lang; learnerId: string; children?: ReactNode }) {
  const [copied, setCopied] = useState<{ learnerId: string; text: string } | null>(null);
  const copy = async () => {
    let text = "setup.copied";
    try {
      await navigator.clipboard.writeText(learnerId);
    } catch {
      text = "setup.notCopied"; // refused, or the browser has no clipboard to offer
    }
    setCopied({ learnerId, text });
  };
  return (
    <div className="mkx-panel-accent" data-testid="setup-id">
      <Paragraph>
        {translate(lang, "signIn.learnerId")} <strong className="mkx-setup__id">{learnerId}</strong>
      </Paragraph>
      <Paragraph>{translate(lang, "setup.idNotSecret")}</Paragraph>
      <div className="mkx-controls">
        <Button type="button" variant="secondary" data-size="md" className="mkx-target" onClick={() => void copy()} data-testid="setup-copy">
          {translate(lang, "setup.copy")}
        </Button>
        {children}
      </div>
      <div role="status" data-testid="setup-copied">
        {copied?.learnerId === learnerId ? translate(lang, copied.text) : null}
      </div>
    </div>
  );
}

/** Step 2: the ID reminder, and apart from it the recovery codes. Confirming it makes the profile. */
function KeepDetails({ setupToken, learnerId, codes, onCreated, onExpired }: Pending & { onCreated: () => void; onExpired: () => void }) {
  const { state, createProfile } = useStore();
  const lang = state.language;
  const [saved, setSaved] = useState(false);
  const [unsaved, setUnsaved] = useState(false);
  const savedBox = useRef<HTMLInputElement>(null);
  const [keep, setKeep] = useState(() => loadDevice().keepSignedIn);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [withWork, setWithWork] = useState(true);
  const unanswered = useRef(false); // the profile may have been made, with only the answer lost

  const onSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (busy) return;
    setUnsaved(!saved);
    if (!saved) {
      savedBox.current?.focus();
      return;
    }
    setBusy(true);
    setError(null);
    saveDevice({ keepSignedIn: keep });
    const failed = await createProfile({ setupToken, learnerId, keep, withWork });
    if (failed === null) {
      onCreated();
      return;
    }
    if (failed === "setup-expired" && !unanswered.current) {
      onExpired();
      return;
    }
    if (WORK_REFUSALS.has(failed)) setWithWork(false);
    else if (failed !== "csrf" && failed !== "setup-expired") unanswered.current = true;
    setError(failed);
    setBusy(false);
  };

  const unsure = error === "setup-expired"; // an earlier try may have made the profile, with its answer lost, or never have arrived
  const failure = error === null ? null : unsure ? "setup.unsure" : WORK_REFUSALS.has(error) ? "setup.workRefused" : error === "csrf" ? "profileErrors.csrf" : "setup.unanswered";
  return (
    <>
      <StepHeading step={2} lang={lang}>
        {translate(lang, "setup.keepTitle")}
      </StepHeading>
      <Paragraph>{translate(lang, "setup.keepWhat")}</Paragraph>
      <LearnerId lang={lang} learnerId={learnerId}>
        <Button type="button" variant="secondary" data-size="md" className="mkx-target" onClick={() => saveTextFile(ID_REMINDER_FILE, idReminderText(lang, learnerId))} data-testid="setup-reminder">
          {translate(lang, "setup.reminder")}
        </Button>
      </LearnerId>
      <RecoveryCodes codes={codes} lang={lang} />
      <Paragraph data-testid="setup-honest">{translate(lang, state.emailOffered ? "setup.honest" : "setup.honestNoEmail")}</Paragraph>
      <Paragraph>{translate(lang, "setup.inactive")}</Paragraph>
      <form onSubmit={onSubmit} className="mkx-sign-in__form" noValidate>
        <Checkbox
          ref={savedBox}
          label={translate(lang, "setup.saved")}
          checked={saved}
          onChange={(e) => {
            setSaved(e.currentTarget.checked);
            setUnsaved(false);
          }}
          error={unsaved ? translate(lang, "setup.savedFirst") : undefined}
          data-testid="setup-saved"
        />
        <Checkbox label={translate(lang, "signIn.keep")} checked={keep} disabled={busy} onChange={(e) => setKeep(e.currentTarget.checked)} data-testid="setup-keep" />
        <div role="alert" className="mkx-visually-hidden">
          {unsaved ? translate(lang, "setup.savedFirst") : null}
        </div>
        <FormFailure color={unsure ? "warning" : "danger"} data-testid="setup-error">
          {failure ? translate(lang, failure) : null}
        </FormFailure>
        {unsure ? (
          <div className="mkx-setup__next">
            <Link to="/sign-in" className="mkx-inline-target" data-testid="setup-sign-in">
              {translate(lang, "signIn.title")}
            </Link>
            <Button type="button" variant="secondary" data-size="md" className="mkx-target" onClick={onExpired} data-testid="setup-restart">
              {translate(lang, "setup.restart")}
            </Button>
          </div>
        ) : (
          <div className="mkx-controls">
            <Button type="submit" variant="primary" data-size="md" className="mkx-target" disabled={busy} data-testid="setup-confirm">
              {translate(lang, busy ? "setup.creating" : withWork ? "setup.next" : "setup.nextWithoutWork")}
            </Button>
          </div>
        )}
      </form>
    </>
  );
}

/** Step 3, which can be left without an address at every point (FR-018). */
function AddEmail({ fresh, onDone }: { fresh: boolean; onDone: (verified: string | null) => void }) {
  const { state, loadSettings } = useStore();
  const lang = state.language;
  const [email, setEmail] = useState<ProfileSettingsDto["email"] | "loading" | "failed">(fresh ? {} : "loading");
  const load = async () => {
    const loaded = await loadSettings();
    if (loaded?.email.verified) onDone(loaded.email.verified);
    else setEmail(loaded?.email ?? "failed");
    return loaded;
  };
  const newest = useRef(load);
  newest.current = load;
  const onChanged = useCallback(() => newest.current(), []);
  const asked = useRef(fresh);
  useEffect(() => {
    if (asked.current) return;
    asked.current = true;
    void onChanged();
  }, [onChanged]);
  return (
    <EmailSection
      lang={lang}
      email={email}
      onChanged={onChanged}
      setup={{
        heading: (
          <StepHeading step={3} lang={lang}>
            {translate(lang, "setup.emailTitle")}
          </StepHeading>
        ),
        onWithout: () => onDone(null),
      }}
    />
  );
}

function Done({ verified }: { verified: string | null }) {
  const { state } = useStore();
  const lang = state.language;
  return (
    <>
      <StepHeading step={4} lang={lang}>
        {translate(lang, "setup.doneTitle")}
      </StepHeading>
      <Paragraph>{translate(lang, "setup.done")}</Paragraph>
      {state.emailOffered ? (
        <Paragraph className="mkx-address" data-testid="setup-email">
          {verified ? translate(lang, "settings.emailVerified", { email: verified }) : translate(lang, "setup.emailLater")}
        </Paragraph>
      ) : null}
      <div className="mkx-setup__next">
        <Link to={state.skillId ? `/practice/${encodeURIComponent(state.skillId)}` : "/"} className="mkx-inline-target" data-testid="setup-practise">
          {translate(lang, "setup.practise")}
        </Link>
        <Link to="/record" className="mkx-inline-target" data-testid="setup-record">
          {translate(lang, "setup.toRecord")}
        </Link>
      </div>
    </>
  );
}

const START_ERRORS: Record<string, string> = { "too-many-tries": "setup.tooMany", csrf: "profileErrors.csrf" };
/** The service did not take the guest work, and made no profile. */
const WORK_REFUSALS = new Set(["import-too-large", "invalid-write"]);

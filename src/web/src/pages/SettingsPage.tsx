// A signed-in learner's settings (specs/007 contracts/app.md "Settings"; US5, FR-011 to FR-013): recovery codes, the
// password, and the signed-in devices. Email comes with slice 6; downloading the work and deleting the profile, which "My
// work" sends a learner here for, with slice 7.
import { useEffect, useRef, useState, type FormEvent } from "react";
import { Alert, Button, Heading, Paragraph } from "@digdir/designsystemet-react";
import type { ProfileSettingsDto } from "../api/types";
import { PageHeading } from "../components/PageHeading";
import { PasswordField, isPasswordRule } from "../components/PasswordField";
import { RecoveryCodes } from "../components/RecoveryCodes";
import { formatDate, translate, type Lang } from "../i18n";
import { Link, useRouter } from "../router";
import { useStore } from "../state/store";

type Loaded = ProfileSettingsDto | "loading" | "failed";

export function SettingsPage() {
  const { state, loadSettings } = useStore();
  const lang = state.language;
  const [settings, setSettings] = useState<Loaded>("loading");
  const asked = useRef(0); // only the newest answer is shown
  const load = async () => {
    const ask = ++asked.current;
    setSettings("loading");
    const loaded = await loadSettings();
    if (ask === asked.current) setSettings(loaded ?? "failed");
  };
  const firstLoad = useRef(load);
  useEffect(() => {
    void firstLoad.current();
    return () => {
      asked.current++;
    };
  }, []);

  return (
    <section className="mkx-prose mkx-settings" data-testid="settings-page">
      <PageHeading>{translate(lang, "settings.title")}</PageHeading>
      <RecoveryCodesSection lang={lang} />
      <PasswordSection lang={lang} onChanged={load} />
      <DevicesSection lang={lang} settings={settings} onRetry={load} />
      <Paragraph>{translate(lang, "settings.later")}</Paragraph>
      <Paragraph>
        <Link to="/record" className="mkx-inline-target">
          {translate(lang, "nav.record")}
        </Link>
      </Paragraph>
    </section>
  );
}

function RecoveryCodesSection({ lang }: { lang: Lang }) {
  const { newRecoveryCodes } = useStore();
  const [password, setPassword] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [codes, setCodes] = useState<readonly string[] | null>(null);
  const field = useRef<HTMLInputElement>(null);
  const heading = useRef<HTMLHeadingElement>(null);

  const onSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (busy) return;
    setBusy(true);
    setError(null);
    const made = await newRecoveryCodes(password);
    setBusy(false);
    if (made === null) return; // signed out meanwhile
    if (typeof made === "string") {
      setError(made);
      if (made === "no-match") field.current?.focus();
      return;
    }
    setPassword("");
    setCodes(made);
  };

  const onDone = () => {
    setCodes(null);
    heading.current?.focus(); // the pressed button is gone
  };

  return (
    <section aria-labelledby="settings-codes">
      <Heading level={2} data-size="sm" id="settings-codes" ref={heading} tabIndex={-1}>
        {translate(lang, "settings.codesTitle")}
      </Heading>
      {codes ? (
        <RecoveryCodes codes={codes} lang={lang} onDone={onDone} />
      ) : (
        <>
          <Paragraph>{translate(lang, "settings.codesWhat")}</Paragraph>
          <Failure code={error} lang={lang} unanswered="settings.codesUnanswered" testId="codes-error" />
          <form onSubmit={onSubmit} className="mkx-sign-in__form" noValidate>
            <PasswordField
              label={translate(lang, "settings.yourPassword")}
              value={password}
              onChange={setPassword}
              autoComplete="current-password"
              error={error === "no-match" ? translate(lang, "settings.wrongPassword") : undefined}
              inputRef={field}
              data-testid="codes-password"
            />
            <div className="mkx-controls">
              <Button type="submit" variant="secondary" data-size="md" className="mkx-target" disabled={busy} data-testid="codes-submit">
                {translate(lang, busy ? "settings.codesMaking" : "settings.codesMake")}
              </Button>
            </div>
          </form>
        </>
      )}
    </section>
  );
}

function PasswordSection({ lang, onChanged }: { lang: Lang; onChanged: () => Promise<void> }) {
  const { state, changePassword } = useStore();
  const [current, setCurrent] = useState("");
  const [next, setNext] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [changed, setChanged] = useState(false);
  const currentField = useRef<HTMLInputElement>(null);
  const nextField = useRef<HTMLInputElement>(null);

  const onSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (busy) return;
    setBusy(true);
    setError(null);
    setChanged(false);
    const answer = await changePassword(current, next);
    setBusy(false);
    if (answer === null) return; // signed out meanwhile
    if (answer !== "changed") {
      setError(answer);
      if (isPasswordRule(answer)) nextField.current?.focus();
      else if (answer === "no-match") currentField.current?.focus();
      return;
    }
    setCurrent("");
    setNext("");
    setChanged(true);
    void onChanged(); // the other devices are signed out
  };

  return (
    <section aria-labelledby="settings-password">
      <Heading level={2} data-size="sm" id="settings-password">
        {translate(lang, "settings.passwordTitle")}
      </Heading>
      <Paragraph>{translate(lang, "settings.passwordWhat")}</Paragraph>
      <Failure code={error} lang={lang} unanswered="settings.passwordUnanswered" testId="password-error" />
      <div role="status" data-testid="password-status">
        {changed ? (
          <Alert data-color="success" data-size="sm">
            {translate(lang, "settings.passwordChanged")}
          </Alert>
        ) : null}
      </div>
      <form onSubmit={onSubmit} className="mkx-sign-in__form" noValidate>
        {/* So a password manager knows whose password this is, and changes the one it has. */}
        <input type="text" name="username" autoComplete="username" value={state.learnerId ?? ""} readOnly hidden />
        <PasswordField
          label={translate(lang, "settings.currentPassword")}
          value={current}
          onChange={setCurrent}
          autoComplete="current-password"
          error={error === "no-match" ? translate(lang, "settings.wrongPassword") : undefined}
          inputRef={currentField}
          data-testid="password-current"
        />
        <PasswordField
          label={translate(lang, "settings.newPassword")}
          description={translate(lang, "settings.passwordRule")}
          value={next}
          onChange={setNext}
          autoComplete="new-password"
          error={isPasswordRule(error) ? translate(lang, `profileErrors.${error}`) : undefined}
          inputRef={nextField}
          data-testid="password-new"
        />
        <div className="mkx-controls">
          <Button type="submit" variant="secondary" data-size="md" className="mkx-target" disabled={busy} data-testid="password-submit">
            {translate(lang, busy ? "settings.changing" : "settings.changePassword")}
          </Button>
        </div>
      </form>
    </section>
  );
}

function DevicesSection({ lang, settings, onRetry }: { lang: Lang; settings: Loaded; onRetry: () => Promise<void> }) {
  const { signOut } = useStore();
  const { navigate } = useRouter();
  const everywhere = async () => {
    if (await signOut(false, true)) navigate("/");
  };
  return (
    <section aria-labelledby="settings-devices">
      <Heading level={2} data-size="sm" id="settings-devices">
        {translate(lang, "settings.devicesTitle")}
      </Heading>
      {settings === "loading" ? (
        <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>
      ) : settings === "failed" ? (
        <Alert data-color="warning" data-size="sm" role="alert" data-testid="devices-failed">
          <Paragraph>{translate(lang, "settings.devicesFailed")}</Paragraph>
          <Button type="button" variant="tertiary" data-size="sm" className="mkx-target" onClick={() => void onRetry()} data-testid="devices-retry">
            {translate(lang, "profile.tryAgain")}
          </Button>
        </Alert>
      ) : (
        <>
          <Paragraph data-testid="devices-count">{translate(lang, settings.devices.count === 1 ? "settings.devicesOne" : "settings.devicesMany", { n: settings.devices.count })}</Paragraph>
          <ul data-testid="devices">
            {settings.devices.lastUsed.map((used, i) => (
              <li key={i}>{translate(lang, "settings.lastUsed", { date: formatDate(lang, used) })}</li>
            ))}
          </ul>
        </>
      )}
      <Paragraph>{translate(lang, "settings.everywhereWhat")}</Paragraph>
      <Button type="button" variant="secondary" data-size="md" className="mkx-target" onClick={() => void everywhere()} data-testid="sign-out-everywhere">
        {translate(lang, "settings.everywhere")}
      </Button>
    </section>
  );
}

/** What went wrong, unless it is said at a field. Without an answer, the change may have been made. */
function Failure({ code, lang, unanswered, testId }: { code: string | null; lang: Lang; unanswered: string; testId: string }) {
  const text = code === null || code === "no-match" || isPasswordRule(code) ? null : code === "too-many-tries" || code === "csrf" ? `profileErrors.${code}` : unanswered;
  return (
    <div role="alert">
      {text ? (
        <Alert data-color="danger" data-size="sm" data-testid={testId}>
          {translate(lang, text)}
        </Alert>
      ) : null}
    </div>
  );
}

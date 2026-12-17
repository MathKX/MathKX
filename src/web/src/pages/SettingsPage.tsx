// A signed-in learner's settings (specs/007 contracts/app.md "Settings"; US5, FR-011 to FR-013, FR-018): the recovery
// address where the service sends email (research R8), recovery codes, the password, the signed-in devices, "Download my work" (FR-033), and "Delete my profile" (FR-031).
import { useEffect, useRef, useState, type FormEvent } from "react";
import { Alert, Button, Heading, Paragraph } from "@digdir/designsystemet-react";
import type { ProfileSettingsDto } from "../api/types";
import { EmailSection } from "../components/EmailSection";
import { FormFailure } from "../components/FormFailure";
import { PageHeading } from "../components/PageHeading";
import { PasswordField, isPasswordRule } from "../components/PasswordField";
import { RecoveryCodes } from "../components/RecoveryCodes";
import { Said } from "../components/Said";
import { formatDate, translate, type Lang } from "../i18n";
import { Link, useRouter } from "../router";
import { saveTextFile } from "../saveTextFile";
import { useStore } from "../state/store";

type Loaded = ProfileSettingsDto | "loading" | "failed";

export function SettingsPage() {
  const { state, loadSettings } = useStore();
  const lang = state.language;
  const [settings, setSettings] = useState<Loaded>("loading");
  const asked = useRef(0); // only the newest answer is shown
  const load = async () => {
    const ask = ++asked.current;
    setSettings((shown) => (shown === "failed" ? "loading" : shown)); // what is known stays while it is loaded again
    const loaded = await loadSettings();
    if (ask === asked.current) setSettings(loaded ?? "failed");
    return loaded;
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
      {state.emailOffered ? <EmailSection lang={lang} email={typeof settings === "string" ? settings : settings.email} onChanged={load} /> : null}
      <RecoveryCodesSection lang={lang} />
      <PasswordSection lang={lang} onChanged={load} />
      <DevicesSection lang={lang} settings={settings} onRetry={load} />
      <DownloadSection lang={lang} />
      <DeleteSection lang={lang} />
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

function PasswordSection({ lang, onChanged }: { lang: Lang; onChanged: () => Promise<unknown> }) {
  const { state, changePassword } = useStore();
  const [current, setCurrent] = useState("");
  const [next, setNext] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [changed, setChanged] = useState(false);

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
      <div data-testid="password-status">{changed ? <Said data-testid="password-said">{translate(lang, "settings.passwordChanged")}</Said> : null}</div>
      <form onSubmit={onSubmit} className="mkx-sign-in__form" noValidate>
        {/* So a password manager knows whose password this is, and changes the one it has. */}
        <input type="text" name="username" autoComplete="username" value={state.learnerId ?? ""} readOnly hidden />
        <PasswordField
          label={translate(lang, "settings.currentPassword")}
          value={current}
          onChange={setCurrent}
          autoComplete="current-password"
          error={error === "no-match" ? translate(lang, "settings.wrongPassword") : undefined}
          data-testid="password-current"
        />
        <PasswordField
          label={translate(lang, "settings.newPassword")}
          description={translate(lang, "settings.passwordRule")}
          value={next}
          onChange={setNext}
          autoComplete="new-password"
          error={isPasswordRule(error) ? translate(lang, `profileErrors.${error}`) : undefined}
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

function DevicesSection({ lang, settings, onRetry }: { lang: Lang; settings: Loaded; onRetry: () => Promise<unknown> }) {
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

function DownloadSection({ lang }: { lang: Lang }) {
  const { exportWork } = useStore();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);

  const onDownload = async () => {
    if (busy) return;
    setBusy(true);
    setError(null);
    setSaved(false);
    const file = await exportWork();
    setBusy(false);
    if (file === null) return; // signed out meanwhile
    if (typeof file === "string") {
      setError(file);
      return;
    }
    // The name is the date only, as the service names it: the ID would show on a shared device.
    saveTextFile(`mathkx-${file.exportedAt.slice(0, 10)}.json`, file.text, "application/json");
    setSaved(true);
  };

  return (
    <section aria-labelledby="settings-download">
      <Heading level={2} data-size="sm" id="settings-download">
        {translate(lang, "settings.downloadTitle")}
      </Heading>
      <Paragraph>{translate(lang, "settings.downloadWhat")}</Paragraph>
      <Failure code={error} lang={lang} unanswered={error === "unsaved" ? "settings.downloadUnsaved" : "settings.downloadFailed"} testId="download-error" />
      <div role="status" data-testid="download-status">
        {saved ? (
          <Alert data-color="success" data-size="sm">
            {translate(lang, "settings.downloaded")}
          </Alert>
        ) : null}
      </div>
      <Button type="button" variant="secondary" data-size="md" className="mkx-target" aria-disabled={busy} onClick={() => void onDownload()} data-testid="download">
        {translate(lang, busy ? "settings.downloading" : "settings.download")}
      </Button>
    </section>
  );
}

function DeleteSection({ lang }: { lang: Lang }) {
  const [asking, setAsking] = useState(false);
  const heading = useRef<HTMLHeadingElement>(null);
  const onKeep = () => {
    setAsking(false);
    heading.current?.focus(); // the pressed button is gone
  };
  return (
    <section aria-labelledby="settings-delete">
      <Heading level={2} data-size="sm" id="settings-delete" ref={heading} tabIndex={-1}>
        {translate(lang, "settings.deleteTitle")}
      </Heading>
      {asking ? (
        <DeleteProfile lang={lang} onKeep={onKeep} />
      ) : (
        <>
          <Paragraph>{translate(lang, "settings.deleteWhat")}</Paragraph>
          <Button type="button" variant="secondary" data-color="danger" data-size="md" className="mkx-target" onClick={() => setAsking(true)} data-testid="delete-open">
            {translate(lang, "settings.deleteOpen")}
          </Button>
        </>
      )}
    </section>
  );
}

/** Says what will happen, and how to cancel it, before the password is asked for (FR-031, research R9). */
function DeleteProfile({ lang, onKeep }: { lang: Lang; onKeep: () => void }) {
  const { state, deleteProfile } = useStore();
  const [password, setPassword] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  // What will happen takes the focus, without the form. As the group's description it was read again each time the focus
  // came back to the password, ahead of why the password was refused (T098).
  const what = useRef<HTMLDivElement>(null);
  useEffect(() => what.current?.focus(), []);

  const onSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (busy) return;
    setBusy(true);
    setError(null);
    const failed = await deleteProfile(password);
    setBusy(false);
    setError(failed); // otherwise the page is gone
  };

  return (
    <div role="group" aria-labelledby="delete-title" className="mkx-panel mkx-codes" data-testid="delete-panel">
      <div ref={what} tabIndex={-1} className="mkx-codes" data-testid="delete-what">
        <Heading level={3} data-size="xs" id="delete-title">
          {translate(lang, "settings.deleteAsk")}
        </Heading>
        <ul className="mkx-points">
          <li>{translate(lang, "settings.deleteNow")}</li>
          <li>{translate(lang, "settings.deleteCancel", { learnerId: state.learnerId ?? "" })}</li>
          <li>{translate(lang, "settings.deleteLater")}</li>
          <li>{translate(lang, "settings.deleteBackups")}</li>
        </ul>
      </div>
      <Failure code={error} lang={lang} unanswered="settings.deleteUnanswered" testId="delete-error" />
      <form onSubmit={onSubmit} className="mkx-sign-in__form" noValidate>
        <PasswordField
          label={translate(lang, "settings.yourPassword")}
          value={password}
          onChange={setPassword}
          autoComplete="current-password"
          error={error === "no-match" ? translate(lang, "settings.wrongPassword") : undefined}
          data-testid="delete-password"
        />
        <div className="mkx-controls">
          <Button type="submit" variant="primary" data-color="danger" data-size="md" className="mkx-target" disabled={busy} data-testid="delete-yes">
            {translate(lang, busy ? "settings.deleting" : "settings.deleteYes")}
          </Button>
          <Button type="button" variant="secondary" data-size="md" className="mkx-target" disabled={busy} onClick={onKeep} data-testid="delete-no">
            {translate(lang, "settings.deleteNo")}
          </Button>
        </div>
      </form>
    </div>
  );
}

/** What went wrong, unless it is said at a field. Without an answer, the change may have been made. */
function Failure({ code, lang, unanswered, testId }: { code: string | null; lang: Lang; unanswered: string; testId: string }) {
  const text = code === null || code === "no-match" || isPasswordRule(code) ? null : code === "too-many-tries" || code === "csrf" ? `profileErrors.${code}` : unanswered;
  return <FormFailure data-testid={testId}>{text ? translate(lang, text) : null}</FormFailure>;
}

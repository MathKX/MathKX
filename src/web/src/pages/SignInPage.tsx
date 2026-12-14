// Sign-in (specs/007 contracts/app.md "Routes"; US2, FR-006 to FR-009). The ID in any accepted form and the password,
// with "Keep me signed in on this device" starting from this browser's last choice. A wrong ID and a wrong password get
// the same sentence. "I forgot my password" comes with recovery (slice 5).
import { useState, type FormEvent } from "react";
import { Alert, Button, Checkbox, Textfield } from "@digdir/designsystemet-react";
import { translate } from "../i18n";
import { PageHeading } from "../components/PageHeading";
import { useRouter } from "../router";
import { loadDevice, saveDevice } from "../state/storage";
import { useStore } from "../state/store";

export function SignInPage() {
  const { state, signIn } = useStore();
  const { navigate } = useRouter();
  const lang = state.language;
  const [learnerId, setLearnerId] = useState("");
  const [password, setPassword] = useState("");
  const [keep, setKeep] = useState(() => loadDevice().keepSignedIn);
  const [busy, setBusy] = useState(false);
  // The error's code, not its text, so a language switch shows it in the new language.
  const [error, setError] = useState<string | null>(null);

  // Back to where the learner was, when the service had signed them out there (contracts/app.md "Signed in").
  const returnTo = state.endedAt ?? "/";

  const onSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (busy) return;
    setBusy(true);
    saveDevice({ keepSignedIn: keep });
    const failed = await signIn(learnerId, password, keep);
    setBusy(false);
    if (failed === null) {
      navigate(returnTo);
      return;
    }
    setError(failed);
  };

  const errorText = error === null ? null : translate(lang, `profileErrors.${KNOWN_ERRORS.has(error) ? error : "unreachable"}`);

  return (
    <section className="mkx-prose mkx-sign-in" data-testid="sign-in-page">
      <PageHeading>{translate(lang, "signIn.title")}</PageHeading>
      <div role="alert" className="mkx-sign-in__error">
        {errorText ? (
          <Alert data-color="danger" data-size="sm" data-testid="sign-in-error">
            {errorText}
          </Alert>
        ) : null}
      </div>
      <form onSubmit={onSubmit} className="mkx-sign-in__form" noValidate>
        <Textfield
          label={translate(lang, "signIn.learnerId")}
          description={translate(lang, "signIn.learnerIdHint")}
          value={learnerId}
          onChange={(e) => setLearnerId(e.currentTarget.value)}
          autoComplete="username"
          autoCapitalize="characters"
          spellCheck={false}
          data-size="md"
          data-testid="sign-in-id"
        />
        <Textfield
          label={translate(lang, "signIn.password")}
          type="password"
          value={password}
          onChange={(e) => setPassword(e.currentTarget.value)}
          autoComplete="current-password"
          data-size="md"
          data-testid="sign-in-password"
        />
        <Checkbox label={translate(lang, "signIn.keep")} checked={keep} onChange={(e) => setKeep(e.currentTarget.checked)} data-testid="sign-in-keep" />
        <div className="mkx-controls">
          <Button type="submit" variant="primary" data-size="md" className="mkx-target" disabled={busy} data-testid="sign-in-submit">
            {translate(lang, busy ? "signIn.signingIn" : "signIn.submit")}
          </Button>
        </div>
      </form>
    </section>
  );
}

const KNOWN_ERRORS = new Set(["no-match", "too-many-tries", "csrf", "unreachable"]);

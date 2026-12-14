// "I forgot my password" (specs/007 contracts/app.md "Recovery"; US3, FR-013, FR-016, FR-017): a new password with the ID
// and a recovery code, and the plain truth for a learner who has neither. The email ways come with slice 6.
import { useEffect, useRef, useState, type FormEvent } from "react";
import { Alert, Button, Details, Paragraph, Textfield } from "@digdir/designsystemet-react";
import { PageHeading } from "../components/PageHeading";
import { PasswordField, isPasswordRule } from "../components/PasswordField";
import { translate } from "../i18n";
import { Link } from "../router";
import { useStore } from "../state/store";

export function RecoverPage() {
  const { state, resetByCode } = useStore();
  const lang = state.language;
  const [learnerId, setLearnerId] = useState("");
  const [recoveryCode, setRecoveryCode] = useState("");
  const [password, setPassword] = useState("");
  const [busy, setBusy] = useState(false);
  // The error's code, not its text, so a language switch shows it in the new language.
  const [error, setError] = useState<string | null>(null);
  const [done, setDone] = useState(false);
  const passwordField = useRef<HTMLInputElement>(null);
  const doneText = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (done) doneText.current?.focus(); // the pressed button is gone
  }, [done]);

  const onSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (busy) return;
    setBusy(true);
    setError(null);
    const failed = await resetByCode(learnerId, recoveryCode, password);
    setBusy(false);
    if (failed === null) {
      setPassword("");
      setRecoveryCode("");
      setDone(true);
      return;
    }
    setError(failed);
    if (isPasswordRule(failed)) passwordField.current?.focus();
  };

  if (done) {
    return (
      <section className="mkx-prose" data-testid="recover-page">
        <PageHeading>{translate(lang, "recover.title")}</PageHeading>
        <div ref={doneText} tabIndex={-1} data-testid="recover-done">
          <Paragraph>{translate(lang, "recover.done")}</Paragraph>
        </div>
        <Paragraph>
          <Link to="/sign-in" className="mkx-inline-target" data-testid="recover-sign-in">
            {translate(lang, "recover.signIn")}
          </Link>
        </Paragraph>
      </section>
    );
  }

  return (
    <section className="mkx-prose" data-testid="recover-page">
      <PageHeading>{translate(lang, "recover.title")}</PageHeading>
      <Paragraph>{translate(lang, "recover.intro")}</Paragraph>
      <div role="alert">
        {error !== null && !isPasswordRule(error) ? (
          <Alert data-color="danger" data-size="sm" data-testid="recover-error">
            {translate(lang, ERRORS[error] ?? "recover.unanswered")}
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
          data-testid="recover-id"
        />
        <Textfield
          label={translate(lang, "recover.code")}
          description={translate(lang, "recover.codeHint")}
          value={recoveryCode}
          onChange={(e) => setRecoveryCode(e.currentTarget.value)}
          autoComplete="off"
          autoCapitalize="characters"
          spellCheck={false}
          data-size="md"
          data-testid="recover-code"
        />
        <PasswordField
          label={translate(lang, "settings.newPassword")}
          description={translate(lang, "settings.passwordRule")}
          value={password}
          onChange={setPassword}
          autoComplete="new-password"
          error={isPasswordRule(error) ? translate(lang, `profileErrors.${error}`) : undefined}
          inputRef={passwordField}
          data-testid="recover-password"
        />
        <div className="mkx-controls">
          <Button type="submit" variant="primary" data-size="md" className="mkx-target" disabled={busy} data-testid="recover-submit">
            {translate(lang, busy ? "settings.changing" : "recover.submit")}
          </Button>
        </div>
      </form>
      <Details className="mkx-recover__neither">
        <Details.Summary className="mkx-target" data-testid="recover-neither">
          {translate(lang, "recover.neither")}
        </Details.Summary>
        <Details.Content>
          <Paragraph>{translate(lang, "recover.lost")}</Paragraph>
          <Paragraph>{translate(lang, "recover.lostNext")}</Paragraph>
        </Details.Content>
      </Details>
      <Paragraph>
        <Link to="/sign-in" className="mkx-inline-target">
          {translate(lang, "recover.back")}
        </Link>
      </Paragraph>
    </section>
  );
}

/** Any other code, or no answer: the password may have been changed, with only the answer lost. */
const ERRORS: Record<string, string> = {
  "no-match": "recover.noMatch",
  "too-many-tries": "profileErrors.too-many-tries",
  csrf: "profileErrors.csrf",
};

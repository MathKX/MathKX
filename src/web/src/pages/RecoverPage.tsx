// "I forgot my password or ID" (specs/007 contracts/app.md "Recovery"; US3, FR-013 to FR-017): a new password with the ID
// and a recovery code or a code sent by email, the ID itself by email, and the plain truth for a learner who has none of
// these. What an email way says never tells whether a profile or an address exists. Where the service sends no email
// (research R8), the recovery code is the one way.
import { useEffect, useRef, useState, type FormEvent, type ReactNode } from "react";
import { Button, Details, Fieldset, Paragraph, Radio } from "@digdir/designsystemet-react";
import { EmailCodeField } from "../components/EmailCodeField";
import { FormFailure } from "../components/FormFailure";
import { FormField } from "../components/FormField";
import { PageHeading } from "../components/PageHeading";
import { PasswordField, isPasswordRule } from "../components/PasswordField";
import { Said } from "../components/Said";
import { translate, type Lang } from "../i18n";
import { Link } from "../router";
import { useStore } from "../state/store";

const WAYS = ["code", "email", "forgotten"] as const;
type Way = (typeof WAYS)[number];
const WAY_TEXTS: Record<Way, string> = { code: "recover.wayCode", email: "recover.wayEmail", forgotten: "recover.wayForgotten" };

type Busy = "send" | "reset" | null;

/** What is typed in every way, so it is kept when the learner tries another. */
interface Typed {
  lang: Lang;
  learnerId: string;
  onLearnerId: (learnerId: string) => void;
  password: string;
  onPassword: (password: string) => void;
  /** What the page waits for, if anything. One thing at a time, in every way: two resets could leave either password in force. */
  busy: Busy;
  onBusy: (busy: Busy) => void;
  onDone: () => void;
}

export function RecoverPage() {
  const { state } = useStore();
  const lang = state.language;
  const [way, setWay] = useState<Way>("code");
  const [learnerId, setLearnerId] = useState("");
  const [password, setPassword] = useState("");
  const [busy, setBusy] = useState<Busy>(null);
  const [done, setDone] = useState(false);
  const doneText = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (done) doneText.current?.focus(); // the pressed button is gone
  }, [done]);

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

  const typed: Typed = {
    lang,
    learnerId,
    onLearnerId: setLearnerId,
    password,
    onPassword: setPassword,
    busy,
    onBusy: setBusy,
    onDone: () => {
      setPassword("");
      setDone(true);
    },
  };
  return (
    <section className="mkx-prose" data-testid="recover-page">
      <PageHeading>{translate(lang, "recover.title")}</PageHeading>
      {state.emailOffered ? (
        <Fieldset className="mkx-recover__ways">
          <Fieldset.Legend>{translate(lang, "recover.have")}</Fieldset.Legend>
          {WAYS.map((each) => (
            <Radio key={each} name="recover-way" value={each} label={translate(lang, WAY_TEXTS[each])} checked={way === each} disabled={busy !== null} onChange={() => setWay(each)} data-size="md" data-testid={`recover-way-${each}`} />
          ))}
        </Fieldset>
      ) : (
        <Paragraph>{translate(lang, "recover.codeOnly")}</Paragraph>
      )}
      <div className="mkx-recover__way">{way === "code" ? <ByRecoveryCode {...typed} /> : way === "email" ? <ByEmail {...typed} /> : <ByAddress {...typed} />}</div>
      <Details className="mkx-recover__neither">
        <Details.Summary className="mkx-target" data-testid="recover-neither">
          {translate(lang, state.emailOffered ? "recover.neither" : "recover.neitherNoEmail")}
        </Details.Summary>
        <Details.Content>
          <Paragraph>{translate(lang, state.emailOffered ? "recover.lost" : "recover.lostNoEmail")}</Paragraph>
          <Paragraph>{translate(lang, "recover.lostNext")}</Paragraph>
          <Paragraph>
            <Link to="/profile/new" className="mkx-inline-target" data-testid="recover-new">
              {translate(lang, "recover.newProfile")}
            </Link>
          </Paragraph>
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

function ByRecoveryCode(typed: Typed) {
  const { resetByCode } = useStore();
  const [code, setCode] = useState("");
  return (
    <ResetForm {...typed} reset={() => resetByCode(typed.learnerId, code, typed.password)} errors={CODE_ERRORS}>
      <IdField {...typed} />
      <FormField
        label={translate(typed.lang, "recover.code")}
        description={translate(typed.lang, "recover.codeHint")}
        value={code}
        onChange={setCode}
        autoComplete="off"
        autoCapitalize="characters"
        data-testid="recover-code"
      />
    </ResetForm>
  );
}

/** The ID, then a code sent to the profile's address, then the new password. */
function ByEmail(typed: Typed) {
  const { lang, learnerId } = typed;
  const { sendResetCode } = useStore();
  const [open, setOpen] = useState(false); // the code can have come before this page did, with the ID or in another tab
  const [missing, setMissing] = useState(false);
  const sending = useSending(typed, async () => {
    const failed = await sendResetCode(learnerId);
    if (failed === null) setOpen(true);
    return failed;
  });
  return (
    <>
      <Failure text={sending.failure} lang={lang} />
      <form
        onSubmit={(event) => {
          event.preventDefault();
          setMissing(learnerId.trim() === ""); // the service would answer as if a code had been sent
          if (learnerId.trim() !== "") void sending.send();
        }}
        className="mkx-sign-in__form"
        noValidate
      >
        <IdField {...typed} error={missing && learnerId.trim() === "" ? translate(lang, "recover.idMissing") : undefined} />
        <div className="mkx-controls">
          <Button type="submit" variant={open ? "secondary" : "primary"} data-size="md" className="mkx-target" disabled={typed.busy !== null} data-testid="recover-send-code">
            {translate(lang, typed.busy === "send" ? "recover.sending" : open ? "emailCode.again" : "recover.sendCode")}
          </Button>
          {open ? null : (
            <Button type="button" variant="tertiary" data-size="md" className="mkx-target" onClick={() => setOpen(true)} data-testid="recover-have-code">
              {translate(lang, "recover.haveCode")}
            </Button>
          )}
        </div>
      </form>
      {sending.sent ? <Said data-testid="recover-sent">{translate(lang, "recover.codeSent")}</Said> : null}
      {open ? <EmailedCode key={sending.times} {...typed} autoFocus={!sending.sent} /> : null}
    </>
  );
}

/** The address, then the ID and the code from the message, then the new password. */
function ByAddress(typed: Typed) {
  const { lang } = typed;
  const { sendForgottenIds } = useStore();
  const [address, setAddress] = useState("");
  const [open, setOpen] = useState(false);
  const [invalid, setInvalid] = useState(false);
  const sending = useSending(typed, async () => {
    const failed = await sendForgottenIds(address.trim());
    if (failed === null) setOpen(true);
    return failed;
  });
  return (
    <>
      <Failure text={sending.failure} lang={lang} />
      <form
        onSubmit={(event) => {
          event.preventDefault();
          const whole = ADDRESS.test(address.trim()); // the service answers the same to everything, so a slip is said here
          setInvalid(!whole);
          if (whole) void sending.send();
        }}
        className="mkx-sign-in__form"
        noValidate
      >
        <FormField
          label={translate(lang, "recover.address")}
          type="email"
          value={address}
          onChange={(value) => {
            setAddress(value);
            setInvalid(false);
          }}
          autoComplete="email"
          autoCapitalize="none"
          error={invalid ? translate(lang, "settings.emailInvalid") : undefined}
          data-testid="recover-address"
        />
        <div className="mkx-controls">
          <Button type="submit" variant={open ? "secondary" : "primary"} data-size="md" className="mkx-target" disabled={typed.busy !== null} data-testid="recover-send-ids">
            {translate(lang, typed.busy === "send" ? "recover.sending" : open ? "recover.sendIdsAgain" : "recover.sendIds")}
          </Button>
        </div>
      </form>
      {sending.sent ? (
        <Said data-testid="recover-sent">
          <Paragraph>{translate(lang, "recover.idsSent")}</Paragraph>
          <Paragraph>{translate(lang, "recover.idsSentNext")}</Paragraph>
        </Said>
      ) : null}
      {open ? <EmailedCode key={sending.times} {...typed} withId /> : null}
    </>
  );
}

/** The code from a message and the new password; with the ID, too, when the message is where the learner finds it. Made anew for each message, because the code in the last one no longer works. */
function EmailedCode({ withId = false, autoFocus = false, ...typed }: Typed & { withId?: boolean; autoFocus?: boolean }) {
  const { resetByEmail } = useStore();
  const [code, setCode] = useState("");
  return (
    <ResetForm {...typed} reset={() => resetByEmail(typed.learnerId, code, typed.password)} errors={EMAIL_CODE_ERRORS}>
      {/* Otherwise so a password manager knows whose password this is. */}
      {withId ? <IdField {...typed} /> : <input type="text" name="username" autoComplete="username" value={typed.learnerId} readOnly hidden />}
      <EmailCodeField lang={typed.lang} value={code} onChange={setCode} autoFocus={autoFocus} data-testid="recover-email-code" />
    </ResetForm>
  );
}

interface ResetFormProps extends Typed {
  /** Resolves to null, or to the error code. */
  reset: () => Promise<string | null>;
  /** The texts for those codes. Any other, or no answer: the password may have been changed, with only the answer lost. */
  errors: Record<string, string>;
  children: ReactNode;
}

function ResetForm({ lang, password, onPassword, busy, onBusy, onDone, reset, errors, children }: ResetFormProps) {
  // The error's code, not its text, so a language switch shows it in the new language.
  const [error, setError] = useState<string | null>(null);
  const onSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (busy) return;
    onBusy("reset");
    setError(null);
    const failed = await reset();
    onBusy(null);
    if (failed === null) onDone();
    else setError(failed);
  };
  return (
    <>
      <Failure text={error === null || isPasswordRule(error) ? null : (errors[error] ?? "recover.unanswered")} lang={lang} />
      <form onSubmit={onSubmit} className="mkx-sign-in__form" noValidate>
        {children}
        <PasswordField
          label={translate(lang, "settings.newPassword")}
          description={translate(lang, "settings.passwordRule")}
          value={password}
          onChange={onPassword}
          autoComplete="new-password"
          error={isPasswordRule(error) ? translate(lang, `profileErrors.${error}`) : undefined}
          data-testid="recover-password"
        />
        <div className="mkx-controls">
          <Button type="submit" variant="primary" data-size="md" className="mkx-target" disabled={busy !== null} data-testid="recover-submit">
            {translate(lang, busy === "reset" ? "settings.changing" : "recover.submit")}
          </Button>
        </div>
      </form>
    </>
  );
}

const IdField = ({ lang, learnerId, onLearnerId, error }: Typed & { error?: string | undefined }) => (
  <FormField
    label={translate(lang, "signIn.learnerId")}
    description={translate(lang, "signIn.learnerIdHint")}
    value={learnerId}
    onChange={onLearnerId}
    autoComplete="username"
    autoCapitalize="characters"
    error={error}
    data-testid="recover-id"
  />
);

/** Asking for a message: whether the service took the last request, how many it took, or why it failed. */
function useSending({ busy, onBusy }: Typed, call: () => Promise<string | null>) {
  const [times, setTimes] = useState(0);
  const [sent, setSent] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const send = async () => {
    if (busy) return;
    onBusy("send");
    setSent(false);
    setError(null);
    const failed = await call();
    onBusy(null);
    setSent(failed === null);
    if (failed === null) setTimes((before) => before + 1);
    setError(failed);
  };
  return { send, sent, times, failure: error === null ? null : (SEND_ERRORS[error] ?? "profileErrors.unreachable") };
}

const Failure = ({ text, lang }: { text: string | null; lang: Lang }) => <FormFailure data-testid="recover-error">{text ? translate(lang, text) : null}</FormFailure>;

/**
 * Only that it has the parts of an address, never stricter than the service, which decides the rest and does not say what it
 * decided. The part before the last @ can itself have one, in quotes.
 */
const ADDRESS = /^\S+@[^\s@]+\.[^\s@]+$/;

const SEND_ERRORS: Record<string, string> = { csrf: "profileErrors.csrf" };
const SHARED_ERRORS: Record<string, string> = { "too-many-tries": "profileErrors.too-many-tries", csrf: "profileErrors.csrf" };
const CODE_ERRORS: Record<string, string> = { ...SHARED_ERRORS, "no-match": "recover.noMatch" };
const EMAIL_CODE_ERRORS: Record<string, string> = { ...SHARED_ERRORS, "no-match": "recover.noMatchEmail", "code-expired": "emailCode.expired" };

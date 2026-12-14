// In place of the page when the service has not confirmed a sign-out (specs/007 US2): the record stays hidden, and the
// learner is told they are still signed in, so nobody leaves a shared device believing otherwise.
import { Alert, Button, Paragraph } from "@digdir/designsystemet-react";
import { translate } from "../i18n";
import { useRouter } from "../router";
import { useStore } from "../state/store";

export function SignOutFailed() {
  const { state, signOut } = useStore();
  const { navigate } = useRouter();
  const lang = state.language;
  const retry = async () => {
    if (await signOut(false, state.everywhere)) navigate("/");
  };
  return (
    <Alert data-color="danger" role="alert" className="mkx-prose" data-testid="sign-out-failed">
      <Paragraph>{translate(lang, "profile.signOutFailed")}</Paragraph>
      <div className="mkx-controls">
        <Button type="button" data-size="md" className="mkx-target" onClick={() => void retry()} data-testid="sign-out-retry">
          {translate(lang, "profile.tryAgain")}
        </Button>
      </div>
    </Alert>
  );
}

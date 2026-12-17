// In place of the page when the service has not confirmed a sign-out (specs/007 US2): the record stays hidden, and the
// learner is told they are still signed in, so nobody leaves a shared device believing otherwise.
import { translate } from "../i18n";
import { useRouter } from "../router";
import { useStore } from "../state/store";
import { InPlaceOfPage } from "./ProfileNotices";

export function SignOutFailed() {
  const { state, signOut } = useStore();
  const { navigate } = useRouter();
  const lang = state.language;
  const retry = async () => {
    if (await signOut(false, state.everywhere)) navigate("/");
  };
  return (
    <InPlaceOfPage color="danger" text={translate(lang, "profile.signOutFailed")} action={translate(lang, "profile.tryAgain")} onAction={retry} testId="sign-out-failed" actionTestId="sign-out-retry" />
  );
}

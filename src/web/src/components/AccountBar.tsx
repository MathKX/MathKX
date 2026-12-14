// The profile controls in the app bar (specs/007 contracts/app.md "Modes" and "Signed in"). Nothing while the mode is
// unknown or profiles are unavailable; "Sign in" for a guest; "Signed in as …" and "Sign out" for a profile. The ID is
// never put in an address, nor shown on a page whose address can be shared: there, "Signed in" stands alone.
// "Create a profile" joins "Sign in" with the setup screens (T041).
import { Button } from "@digdir/designsystemet-react";
import { translate } from "../i18n";
import { Link, matchRoute, useRouter, type Route } from "../router";
import { useStore } from "../state/store";

/** The learner's own pages, whose addresses show nothing to anyone else. Every other page can be shared. */
const OWN_PAGES = new Set<Route["name"]>(["record", "replay", "session", "checkRun", "settings"]);

export function AccountBar() {
  const { state, signOut } = useStore();
  const { path, navigate } = useRouter();
  const lang = state.language;
  if (state.mode !== "guest" && state.mode !== "profile") return null;

  const onSignOut = async () => {
    if (await signOut()) navigate("/");
  };

  return (
    <div className={state.cover !== null ? "mkx-account mkx-covered" : "mkx-account"} role="group" aria-label={translate(lang, "profile.account")} data-testid="account-bar">
      {state.mode === "guest" ? (
        <Link to="/sign-in" className="mkx-target mkx-account__link" aria-current={matchRoute(path).name === "signIn" ? "page" : undefined}>
          {translate(lang, "profile.signIn")}
        </Link>
      ) : (
        <>
          <span className="mkx-account__who" data-testid="account-learner">
            {OWN_PAGES.has(matchRoute(path).name) ? translate(lang, "profile.signedInAs", { learnerId: state.learnerId ?? "" }) : translate(lang, "profile.signedIn")}
          </span>
          <Button type="button" variant="tertiary" data-size="sm" className="mkx-target" disabled={state.signOut === "working"} onClick={() => void onSignOut()} data-testid="sign-out">
            {translate(lang, "profile.signOut")}
          </Button>
        </>
      )}
    </div>
  );
}

import { useEffect, useLayoutEffect, useRef } from "react";
import { Paragraph } from "@digdir/designsystemet-react";
import type { PracticeApi } from "./api/types";
import { translate } from "./i18n";
import { Link, RouterProvider, matchRoute, useRouter } from "./router";
import { DocumentTitle } from "./documentTitle";
import { StoreProvider, useStore } from "./state/store";
import type { Storage } from "./state/storage";
import type { PersistedState } from "./state/store";
import { AccountBar } from "./components/AccountBar";
import { ImportPrompt, LeftOutStatus } from "./components/ImportPrompt";
import { SignOutFailed } from "./components/SignOutFailed";
import { CoverFailed, DeletionStatus, RecordFailed, SavingStatus, SessionEnded, UnsavedWork } from "./components/ProfileNotices";
import { LanguageSwitch } from "./components/LanguageSwitch";
import { UNKNOWN } from "./components/math/MathExpr";
import { FRESH_VIEW, LessonListPage } from "./pages/LessonListPage";
import { LessonPage } from "./pages/LessonPage";
import { PracticePage } from "./pages/PracticePage";
import { PrivacyPage } from "./pages/PrivacyPage";
import { RecoverPage } from "./pages/RecoverPage";
import { RecordPage } from "./pages/RecordPage";
import { ReplayPage } from "./pages/ReplayPage";
import { SessionPage } from "./pages/SessionPage";
import { CheckStartPage } from "./pages/CheckStartPage";
import { CheckRunPage } from "./pages/CheckRunPage";
import { SettingsPage } from "./pages/SettingsPage";
import { SetupPage } from "./pages/SetupPage";
import { SignInPage } from "./pages/SignInPage";

function Shell({ api }: { api?: PracticeApi }) {
  const { state } = useStore();
  const { path } = useRouter();
  const lang = state.language;
  // The whole document follows the selected language, so MathML and the header are read in it (specs/003 R2).
  useEffect(() => {
    document.documentElement.lang = lang;
  }, [lang]);
  const matched = matchRoute(path);
  // Sign-in is a guest's page, as is a forgotten password, and settings a signed-in learner's: to anyone else, their
  // address shows the lessons. Setup is a guest's too, but its last steps are for the learner it has just signed in. The
  // privacy notice is about profiles, so it comes with them (T102: checked before that).
  const signingIn = matched.name === "signIn" || matched.name === "recover";
  const settingUp = state.mode === "guest" || (state.mode === "profile" && state.created);
  const notTheirs = (signingIn && state.mode !== "guest") || (matched.name === "setup" && !settingUp) || (matched.name === "settings" && state.mode !== "profile" && state.endedAt === null) || (matched.name === "privacy" && state.mode === "unavailable");
  const route = notTheirs ? ({ name: "unknown" } as const) : matched;

  // The lesson list's search and open areas, kept while the learner is on another page; another learner starts afresh, and so does a guest who clears their work.
  const list = useRef(FRESH_VIEW);
  const listLearner = useRef(state.learnerId);
  const forgetList = () => {
    list.current = FRESH_VIEW;
  };
  if (listLearner.current !== state.learnerId) {
    listLearner.current = state.learnerId;
    forgetList();
  }
  const lessonList = <LessonListPage key={state.learnerId ?? "guest"} kept={list} {...(api ? { api } : {})} />;

  // The record is out of sight, not gone, while the service is asked whose session this is: the page keeps its place and
  // what it was doing, and gives the focus back.
  const covered = state.cover !== null;
  const focused = useRef<HTMLElement | null>(null);
  useLayoutEffect(() => {
    if (covered) {
      focused.current = document.activeElement instanceof HTMLElement && document.activeElement !== document.body ? document.activeElement : null;
    } else if (focused.current) {
      if (document.activeElement === document.body) focused.current.focus({ preventScroll: true });
      focused.current = null;
    }
  }, [covered]);
  return (
    <DocumentTitle lang={lang} route={route.name}>
      <a href="#main" className="mkx-skip">
        {translate(lang, "nav.skip")}
      </a>
      <header className="mkx-appbar">
        <div className="mkx-container mkx-header">
          <Link to="/" className="mkx-brand">
            {/* The mark is the unknown's box from the balance, so the name carries the app's own picture of x. */}
            <span className="mkx-brand__mark" aria-hidden="true">
              {UNKNOWN}
            </span>
            MathKX
          </Link>
          <nav aria-label={translate(lang, "nav.app")} className="mkx-nav">
            <Link to="/" aria-current={route.name === "lessons" || route.name === "lesson" ? "page" : undefined}>
              {translate(lang, "nav.home")}
            </Link>
            <Link to="/record" aria-current={route.name === "record" || route.name === "replay" ? "page" : undefined}>
              {translate(lang, "nav.record")}
            </Link>
          </nav>
          <AccountBar />
          <LanguageSwitch />
        </div>
      </header>
      {/* No page before the session says whose record this is (specs/007 contracts/app.md "Modes"), or while signing out. */}
      <main id="main" className="mkx-container" lang={lang} data-testid="app-root">
        {state.mode === "pending" || state.signOut === "working" ? (
          <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>
        ) : state.signOut === "unsaved" ? (
          <UnsavedWork />
        ) : state.signOut === "failed" ? (
          <SignOutFailed />
        ) : state.recordFailed ? (
          <RecordFailed />
        ) : state.endedAt !== null && !signingIn ? (
          <SessionEnded />
        ) : (
          <>
            {state.cover === "failed" ? <CoverFailed /> : null}
            <div className={covered ? "mkx-covered" : undefined} aria-busy={covered} data-testid="page">
              <DeletionStatus />
              {state.guestWork !== null ? (
                <ImportPrompt />
              ) : (
                <>
                  <SavingStatus />
                  <LeftOutStatus />
                  {route.name === "lessons" ? lessonList : null}
                  {route.name === "lesson" ? <LessonPage key={route.id} id={route.id} {...(api ? { api } : {})} /> : null}
                  {route.name === "practice" ? <PracticePage skillId={route.skillId} {...(api ? { api } : {})} /> : null}
                  {route.name === "record" ? <RecordPage onCleared={forgetList} {...(api ? { api } : {})} /> : null}
                  {route.name === "replay" ? <ReplayPage key={route.deliveryId} deliveryId={route.deliveryId} {...(api ? { api } : {})} /> : null}
                  {route.name === "session" ? <SessionPage {...(api ? { api } : {})} /> : null}
                  {route.name === "check" ? <CheckStartPage key={route.checkId} checkId={route.checkId} {...(api ? { api } : {})} /> : null}
                  {route.name === "checkRun" ? <CheckRunPage key={route.runId} checkId={route.checkId} runId={route.runId} {...(api ? { api } : {})} /> : null}
                  {route.name === "setup" ? <SetupPage /> : null}
                  {route.name === "signIn" ? <SignInPage /> : null}
                  {route.name === "recover" ? <RecoverPage /> : null}
                  {route.name === "settings" ? <SettingsPage key={state.learnerId} /> : null}
                  {route.name === "privacy" ? <PrivacyPage /> : null}
                  {route.name === "unknown" ? lessonList : null}
                </>
              )}
            </div>
          </>
        )}
      </main>
      {state.mode === "guest" || state.mode === "profile" ? (
        <footer className="mkx-container mkx-footer" data-testid="footer">
          <Link to="/privacy" aria-current={route.name === "privacy" ? "page" : undefined}>
            {translate(lang, "privacy.title")}
          </Link>
        </footer>
      ) : null}
    </DocumentTitle>
  );
}

export interface AppProps {
  api?: PracticeApi;
  storage?: Storage<PersistedState>;
  initialPath?: string;
}

export function App({ api, storage, initialPath }: AppProps = {}) {
  return (
    <RouterProvider {...(initialPath ? { initialPath } : {})}>
      <StoreProvider {...(api ? { api } : {})} {...(storage ? { storage } : {})}>
        <Shell {...(api ? { api } : {})} />
      </StoreProvider>
    </RouterProvider>
  );
}

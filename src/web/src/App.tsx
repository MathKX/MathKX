import { useEffect } from "react";
import { Paragraph } from "@digdir/designsystemet-react";
import type { PracticeApi } from "./api/types";
import { translate } from "./i18n";
import { Link, RouterProvider, matchRoute, useRouter } from "./router";
import { StoreProvider, useStore } from "./state/store";
import type { Storage } from "./state/storage";
import type { PersistedState } from "./state/store";
import { AccountBar } from "./components/AccountBar";
import { SignOutFailed } from "./components/SignOutFailed";
import { LanguageSwitch } from "./components/LanguageSwitch";
import { UNKNOWN } from "./components/math/MathExpr";
import { LessonListPage } from "./pages/LessonListPage";
import { LessonPage } from "./pages/LessonPage";
import { PracticePage } from "./pages/PracticePage";
import { RecordPage } from "./pages/RecordPage";
import { ReplayPage } from "./pages/ReplayPage";
import { SessionPage } from "./pages/SessionPage";
import { CheckStartPage } from "./pages/CheckStartPage";
import { CheckRunPage } from "./pages/CheckRunPage";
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
  // Sign-in is a guest's page: without profiles, or signed in already, its address shows the lessons.
  const route = matched.name === "signIn" && state.mode !== "guest" ? ({ name: "unknown" } as const) : matched;
  return (
    <>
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
        ) : state.signOut === "failed" ? (
          <SignOutFailed />
        ) : (
          <>
            {route.name === "lessons" ? <LessonListPage {...(api ? { api } : {})} /> : null}
            {route.name === "lesson" ? <LessonPage key={route.id} id={route.id} {...(api ? { api } : {})} /> : null}
            {route.name === "practice" ? <PracticePage skillId={route.skillId} {...(api ? { api } : {})} /> : null}
            {route.name === "record" ? <RecordPage {...(api ? { api } : {})} /> : null}
            {route.name === "replay" ? <ReplayPage key={route.deliveryId} deliveryId={route.deliveryId} {...(api ? { api } : {})} /> : null}
            {route.name === "session" ? <SessionPage {...(api ? { api } : {})} /> : null}
            {route.name === "check" ? <CheckStartPage key={route.checkId} checkId={route.checkId} {...(api ? { api } : {})} /> : null}
            {route.name === "checkRun" ? <CheckRunPage key={route.runId} checkId={route.checkId} runId={route.runId} {...(api ? { api } : {})} /> : null}
            {route.name === "signIn" ? <SignInPage /> : null}
            {route.name === "unknown" ? <LessonListPage {...(api ? { api } : {})} /> : null}
          </>
        )}
      </main>
    </>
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

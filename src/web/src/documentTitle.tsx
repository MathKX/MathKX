// The document's title names the page, then the app, in the selected language (profiles keyboard walkthrough,
// 2026-12-17): a screen reader reads it on arrival, and a tab or the browser's history tells pages apart by it. It is
// built from the route's name and, for a lesson or a check, from that content's own title, never from the address's
// IDs or from anything of the learner's (a learner ID, an email address, an answer, a date): the history keeps titles
// on a shared device after signing out.
import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from "react";
import { translate, type Lang } from "./i18n";
import { useRouter, type Route } from "./router";

/** The dictionary key of each route's page name, used when the page gives no title of its own. */
const PAGE_NAMES: Record<Route["name"], string> = {
  lessons: "lesson.listTitle",
  lesson: "title.lesson",
  practice: "practice.title",
  record: "record.title",
  replay: "title.replay",
  session: "session.title",
  check: "check.entry",
  checkRun: "check.entry",
  setup: "profile.create",
  signIn: "signIn.title",
  recover: "recover.title",
  settings: "settings.title",
  privacy: "privacy.title",
  // An address the app does not know, or a page that is not the learner's, shows the lessons.
  unknown: "lesson.listTitle",
};

/** "Lessons – MathKX": the page's own title when it has one (a lesson's, a check's), otherwise the route's name. */
export function documentTitle(lang: Lang, route: Route["name"], own?: string | null): string {
  return translate(lang, "title.document", { page: own || translate(lang, PAGE_NAMES[route]) });
}

interface Own {
  /** The path the title was given at, so a title never outlives its page. */
  path: string;
  title: string;
}

const OwnTitleContext = createContext<(update: (current: Own | null) => Own | null) => void>(() => undefined);

/** Keeps `document.title` in step with the route, the language, and the page's own title. */
export function DocumentTitle({ lang, route, children }: { lang: Lang; route: Route["name"]; children: ReactNode }) {
  const { path } = useRouter();
  const [own, setOwn] = useState<Own | null>(null);
  const title = documentTitle(lang, route, own?.path === path ? own.title : null);
  useEffect(() => {
    document.title = title;
  }, [title]);
  return <OwnTitleContext.Provider value={setOwn}>{children}</OwnTitleContext.Provider>;
}

/**
 * Gives the page's own title (a lesson's, a check's), in the selected language, while the page is shown. Content only:
 * never learner data. `null` while it is loading leaves the route's name.
 */
export function usePageTitle(title: string | null) {
  const setOwn = useContext(OwnTitleContext);
  const { path } = useRouter();
  const clear = useCallback((mine: Own) => setOwn((current) => (current === mine ? null : current)), [setOwn]);
  useEffect(() => {
    if (!title) return;
    const mine = { path, title };
    setOwn(() => mine);
    return () => clear(mine);
  }, [title, path, setOwn, clear]);
}

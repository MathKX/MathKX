// The front page (specs/105): where the learner left off, a search, and the lessons under their areas in learning order.
import { useEffect, useId, useMemo, useRef, useState, useSyncExternalStore } from "react";
import { Button, Heading, Paragraph, Textfield } from "@digdir/designsystemet-react";
import type { LessonSummary, PracticeApi } from "../api/types";
import { practiceApi } from "../api/client";
import { PageHeading } from "../components/PageHeading";
import { translate, type Lang } from "../i18n";
import { Link } from "../router";
import { byArea, leftOff, marks, search, type Mark } from "../state/lessonList";
import { useStore } from "../state/store";

/** The list as the learner left it. The app keeps it while they are in a lesson. */
export interface ListView {
  query: string;
  /** The areas they opened or closed themselves, by ID; the others follow the width of the screen. */
  open: ReadonlyMap<string, boolean>;
  /** The areas they closed in this search: a search opens them all, and leaves their choices for after it. */
  closed: ReadonlySet<string>;
}
export const FRESH_VIEW: ListView = { query: "", open: new Map(), closed: new Set() };

/** Wide enough for the areas to stand open side by side in columns: iPad landscape and desktop (`--breakpoint-lg`). */
const wideQuery = () => (typeof window !== "undefined" && typeof window.matchMedia === "function" ? window.matchMedia("(min-width: 62rem)") : null);
const isWide = () => wideQuery()?.matches ?? true;
/** Turning the tablet moves the areas the learner has not touched; one they opened or closed stays so. */
function onWidth(changed: () => void) {
  const query = wideQuery();
  query?.addEventListener("change", changed);
  return () => query?.removeEventListener("change", changed);
}

function LessonRows({ lessons, marked, lang }: { lessons: LessonSummary[]; marked: Map<string, Mark>; lang: Lang }) {
  return (
    // list-style: none takes the list's role away in Safari; the order is the learning order.
    <ol role="list" className="mkx-lesson-rows">
      {lessons.map((lesson) => {
        const mark = marked.get(lesson.id);
        return (
          // The title is the link; the whole row answers to it, and the marks stay outside the link's name.
          <li key={lesson.id} className="mkx-lesson-row" data-testid="lesson-row" data-lesson={lesson.id}>
            <Link to={`/lessons/${encodeURIComponent(lesson.id)}`} className="mkx-lesson-row__link">
              {lesson.titles[lang]}
            </Link>{" "}
            {mark ? (
              <span className="mkx-mark" data-mark={mark} data-testid="lesson-mark">
                {translate(lang, `lessonList.${mark}`)}
              </span>
            ) : null}{" "}
            {lesson.status !== "draft" ? (
              <span className="mkx-status" data-status={lesson.status}>
                {translate(lang, `lesson.status.${lesson.status}`)}
              </span>
            ) : null}
          </li>
        );
      })}
    </ol>
  );
}

export function LessonListPage({ api = practiceApi, kept }: { api?: PracticeApi; kept?: { current: ListView } }) {
  const { state } = useStore();
  const lang = state.language;
  const [lessons, setLessons] = useState<LessonSummary[] | "failed" | null>(null);
  const [attempt, setAttempt] = useState(0);
  const [view, setView] = useState(kept?.current ?? FRESH_VIEW);
  const { query, open, closed } = view;
  const field = useRef<HTMLInputElement>(null);
  const startOpen = useSyncExternalStore(onWidth, isWide);
  const baseId = useId();
  useEffect(() => {
    let cancelled = false;
    setLessons(null);
    api.getLessons().then(
      (list) => !cancelled && setLessons(list),
      () => !cancelled && setLessons("failed"),
    );
    return () => {
      cancelled = true;
    };
  }, [api, attempt]);

  const known = useMemo(() => (Array.isArray(lessons) ? lessons : []), [lessons]);
  const { deliveries, lessonViews, skillId, currentDeliveryId, resumable } = state;
  const marked = useMemo(() => marks(known, deliveries, lessonViews), [known, deliveries, lessonViews]);
  const back = useMemo(() => leftOff(known, { deliveries, lessonViews, skillId, currentDeliveryId, resumable }), [known, deliveries, lessonViews, skillId, currentDeliveryId, resumable]);
  const searching = query.trim() !== "";
  const found = useMemo(() => (searching ? search(known, query, lang) : known), [known, query, lang, searching]);
  const areas = useMemo(() => byArea(found), [found]);

  const show = (next: ListView) => {
    setView(next);
    if (kept) kept.current = next;
  };
  const find = (next: string) => show({ ...view, query: next, closed: new Set() });
  const toggle = (id: string, isOpen: boolean) => {
    if (!searching) return show({ ...view, open: new Map(open).set(id, !isOpen) });
    const next = new Set(closed);
    if (isOpen) next.add(id);
    else next.delete(id);
    show({ ...view, closed: next });
  };

  return (
    <section className="mkx-lesson-list" data-testid="lesson-list">
      <PageHeading waits={state.deletion === "requested"}>{translate(lang, "lesson.listTitle")}</PageHeading>
      <Paragraph data-testid="lesson-list-intro">{translate(lang, "lessonList.intro")}</Paragraph>
      {lessons === null ? <Paragraph>{translate(lang, "lesson.loading")}</Paragraph> : null}
      {lessons === "failed" ? (
        <div role="alert" data-testid="lesson-list-failed">
          <Paragraph>{translate(lang, "lessonList.failed")}</Paragraph>
          <Button variant="secondary" data-size="md" className="mkx-target" onClick={() => setAttempt(attempt + 1)}>
            {translate(lang, "lesson.retry")}
          </Button>
        </div>
      ) : null}
      {known.length > 0 ? (
        <>
          {back ? (
            <section className="mkx-left-off" aria-labelledby={`${baseId}-back`} data-testid="left-off">
              <Heading level={2} data-size="xs" id={`${baseId}-back`}>
                {translate(lang, "lessonList.leftOff")}
              </Heading>
              <Link to={back.to} className="mkx-inline-target" data-testid="left-off-link">
                {translate(lang, back.kind === "practice" ? "lessonList.leftOffPractice" : "lessonList.leftOffLesson", { title: back.lesson.titles[lang] })}
              </Link>
            </section>
          ) : null}
          <search className="mkx-lesson-search">
            <Textfield type="search" label={translate(lang, "lessonList.search")} value={query} ref={field} onChange={(e) => find(e.currentTarget.value)} autoComplete="off" spellCheck={false} data-size="md" data-testid="lesson-search" />
            {searching ? (
              <Button variant="secondary" data-size="md" className="mkx-target" onClick={() => { find(""); field.current?.focus(); }} data-testid="lesson-search-clear">
                {translate(lang, "lessonList.clear")}
              </Button>
            ) : null}
          </search>
          <Paragraph role="status" className="mkx-lesson-found" data-testid="lesson-found">
            {!searching ? "" : found.length === 0 ? translate(lang, "lessonList.foundNone", { query: query.trim() }) : translate(lang, found.length === 1 ? "lessonList.foundOne" : "lessonList.found", { n: found.length })}
          </Paragraph>
          {/* Most lessons are drafts: said once here, so a row says its status only when it is another. */}
          {known.some((l) => l.status === "draft") ? (
            <Paragraph data-size="sm" data-testid="lesson-list-drafts">
              {translate(lang, "lessonList.drafts")}
            </Paragraph>
          ) : null}
          {areas.map((area) => {
            const isOpen = searching ? !closed.has(area.id) : (open.get(area.id) ?? startOpen);
            const count = translate(lang, area.lessons.length === 1 ? "lessonList.countOne" : "lessonList.count", { n: area.lessons.length });
            const headingId = `${baseId}-${area.id}`;
            return (
              <section key={area.id} className="mkx-area" aria-labelledby={headingId} data-testid="lesson-area" data-area={area.id}>
                <Heading level={2} data-size="xs" className="mkx-area__heading" id={headingId}>
                  <button type="button" className="mkx-area__toggle" aria-expanded={isOpen} aria-controls={`${headingId}-lessons`} onClick={() => toggle(area.id, isOpen)}>
                    <span className="mkx-area__name">{area.name[lang]}</span> <span className="mkx-area__count">{count}</span>
                  </button>
                </Heading>
                <div id={`${headingId}-lessons`} hidden={!isOpen}>
                  <LessonRows lessons={area.lessons} marked={marked} lang={lang} />
                </div>
              </section>
            );
          })}
        </>
      ) : null}
    </section>
  );
}

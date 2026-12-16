import { useEffect, useState } from "react";
import { Paragraph } from "@digdir/designsystemet-react";
import type { LessonSummary, PracticeApi } from "../api/types";
import { practiceApi } from "../api/client";
import { PageHeading } from "../components/PageHeading";
import { translate } from "../i18n";
import { Link } from "../router";
import { useStore } from "../state/store";

export function LessonListPage({ api = practiceApi }: { api?: PracticeApi }) {
  const { state } = useStore();
  const lang = state.language;
  const [lessons, setLessons] = useState<LessonSummary[] | null>(null);
  useEffect(() => {
    let cancelled = false;
    api.getLessons().then((list) => {
      if (!cancelled) setLessons(list);
    }).catch(() => {
      if (!cancelled) setLessons([]);
    });
    return () => {
      cancelled = true;
    };
  }, [api]);
  return (
    <section className="mkx-lesson-list" data-testid="lesson-list">
      <PageHeading waits={state.deletion === "requested"}>{translate(lang, "lesson.listTitle")}</PageHeading>
      {lessons === null ? <Paragraph>{translate(lang, "lesson.loading")}</Paragraph> : null}
      <ul className="mkx-lesson-cards">
        {lessons?.map((lesson) => (
          // The title is the link; the whole card answers to it, and the status stays outside the link's name.
          <li key={lesson.id} className="mkx-lesson-card">
            <Link to={`/lessons/${encodeURIComponent(lesson.id)}`} className="mkx-lesson-card__link">
              {lesson.titles[lang]}
            </Link>{" "}
            <span className="mkx-status" data-status={lesson.status}>
              {translate(lang, `lesson.status.${lesson.status}`)}
            </span>
          </li>
        ))}
      </ul>
    </section>
  );
}

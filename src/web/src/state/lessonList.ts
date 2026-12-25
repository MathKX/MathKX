// What the lesson list shows (specs/105): the areas, the search, what the learner has done in a lesson, and where they
// left off. Pure functions over the lesson list and the record; nothing here says how well anything went.
import type { LessonSummary, Localized } from "../api/types";
import type { Lang } from "../i18n";
import { hasSubmission, type Delivery } from "./observations";
import type { LessonView } from "./store";

export interface Area {
  id: string;
  name: Localized;
  lessons: LessonSummary[];
}

/** The lessons under their areas, both in the order the service gives them. */
export function byArea(lessons: readonly LessonSummary[]): Area[] {
  const areas = new Map<string, Area>();
  for (const lesson of lessons) {
    const area = areas.get(lesson.area.id);
    if (area) area.lessons.push(lesson);
    else areas.set(lesson.area.id, { ...lesson.area, lessons: [lesson] });
  }
  return [...areas.values()];
}

const words = (text: string, lang: Lang) => text.toLocaleLowerCase(lang).normalize("NFC").split(/\s+/).filter(Boolean);

/** The lessons whose title or area, in the shown language, holds every word of the query, whole or as a part of a word. */
export function search(lessons: readonly LessonSummary[], query: string, lang: Lang): LessonSummary[] {
  const wanted = words(query, lang);
  return lessons.filter((lesson) => {
    const text = words(`${lesson.titles[lang]} ${lesson.area.name[lang]}`, lang).join(" ");
    return wanted.every((word) => text.includes(word));
  });
}

export type Mark = "practised" | "opened";

const teaches = (lesson: LessonSummary, d: Delivery) => lesson.practice.some((p) => p.definition === d.instance.definitionId && p.version === d.instance.version);

/** Lesson ID → what the learner has done there: answered one of its questions, or else only opened the lesson. */
export function marks(lessons: readonly LessonSummary[], deliveries: readonly Delivery[], views: readonly LessonView[]): Map<string, Mark> {
  const answered = new Set(deliveries.filter(hasSubmission).map((d) => `${d.instance.definitionId}@${d.instance.version}`));
  const opened = new Set(views.map((v) => v.lessonId));
  const result = new Map<string, Mark>();
  for (const lesson of lessons) {
    if (lesson.practice.some((p) => answered.has(`${p.definition}@${p.version}`))) result.set(lesson.id, "practised");
    else if (opened.has(lesson.id)) result.set(lesson.id, "opened");
  }
  return result;
}

export interface LeftOff {
  kind: "practice" | "lesson";
  to: string;
  lesson: LessonSummary;
}

export interface LeftOffRecord {
  skillId: string | null;
  currentDeliveryId: string | null;
  resumable: { deliveryId: string } | null;
  deliveries: readonly Delivery[];
  lessonViews: readonly LessonView[];
}

/**
 * Where the learner left off: the practice that is still open, or else the lesson of the latest question or view. Null
 * for a new learner, and when the list no longer has the lesson.
 */
export function leftOff(lessons: readonly LessonSummary[], record: LeftOffRecord): LeftOff | null {
  const lessonOf = (d: Delivery) => {
    const listed = lessons.filter((l) => teaches(l, d));
    return listed.find((l) => l.id === d.originLessonId) ?? listed[0];
  };
  const openId = record.resumable?.deliveryId ?? record.currentDeliveryId;
  const open = openId ? record.deliveries.find((d) => d.id === openId) : undefined;
  const openLesson = open && lessonOf(open);
  if (open && openLesson && record.skillId !== null) {
    const entry = openLesson.practice.find((p) => p.definition === open.instance.definitionId && p.version === open.instance.version);
    if (entry?.skill === record.skillId) return { kind: "practice", to: `/practice/${encodeURIComponent(record.skillId)}`, lesson: openLesson };
  }

  let latest: { at: string; lesson: LessonSummary } | null = null;
  const consider = (at: string, lesson: LessonSummary | undefined) => {
    if (lesson && (latest === null || at >= latest.at)) latest = { at, lesson };
  };
  for (const d of record.deliveries) consider(d.startedAt, lessonOf(d));
  for (const v of record.lessonViews) consider(v.at, lessons.find((l) => l.id === v.lessonId));
  const found = latest as { at: string; lesson: LessonSummary } | null;
  return found && { kind: "lesson", to: `/lessons/${encodeURIComponent(found.lesson.id)}`, lesson: found.lesson };
}

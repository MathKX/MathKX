// The lesson page (specs/003): title and objective from the lesson metadata, then the translation's Markdown
// rendered by the lesson chunk, with the practice entries where the lesson places them. While the current
// question is unanswered and this lesson practises its definition, the visit is a detour: a lesson that shows the
// question's answer stays behind the notice (and is not even requested) until the learner chooses, the visit is
// recorded once the lesson is shown, and "Back to your question" is offered (contracts/detour.md). A visit whose
// address names a check question (`checkQuestion`) is about that supported check question instead, while it is on
// screen in its run, with the same rules and the way back to that run (specs/006 research R10).
import { lazy, Suspense, useCallback, useEffect, useMemo, useRef, useState } from "react";
import { Button, Paragraph } from "@digdir/designsystemet-react";
import type { InstanceDto, LessonDetail, PracticeApi, SkillDto } from "../api/types";
import { practiceApi } from "../api/client";
import { translate, type Lang } from "../i18n";
import type { QuestionForm } from "../api/types";
import { accessibleQuestion, formOf, isPicture, isSaidApart, writtenQuestion } from "../components/math/MathExpr";
import { useRouter } from "../router";
import { PageHeading } from "../components/PageHeading";
import { usePageTitle } from "../documentTitle";
import { useStore } from "../state/store";
import { currentQuestion, hasCorrect, identityOf, sameQuestion } from "../state/observations";
import { checkDetourOf } from "../state/checks";
import { PracticeEntry } from "../lesson/PracticeEntry";
import { CheckEntry } from "../components/CheckEntry";
import { Placeholder } from "../lesson/Placeholder";
import { editUrl, issueUrl } from "../lesson/contribute";
import type { LessonComponents } from "../lesson/render";
import { LessonGate } from "../components/LessonGate";
import { ReturnBanner } from "../components/ReturnBanner";
import { BalanceExplorer } from "../components/math/BalanceExplorer";
import { EqualFractionsExplorer, FractionExplorer } from "../components/math/FractionExplorers";
import { PercentBarExplorer, PercentExplorer } from "../components/math/PercentExplorers";
import { RectangleExplorer } from "../components/math/RectangleExplorer";
import { SquareExplorer } from "../components/math/SquareExplorer";
import { NumberLineExplorer } from "../components/math/NumberLineExplorer";
import { SharingExplorer } from "../components/math/SharingExplorer";
import { TwoStepExplorer } from "../components/math/TwoStepExplorer";
import { BothSidesExplorer } from "../components/math/BothSidesExplorer";
import { StepVisual } from "../components/math/StepVisual";
import { TenFrameExplorer } from "../components/math/TenFrameExplorer";

const LessonView = lazy(() => import("../lesson/LessonView"));

/** The query naming the supported check question a lesson visit is about (specs/006 research R10). */
export const CHECK_QUESTION = "checkQuestion";

/** A visit to this lesson, decided once when the page has what it needs (contracts/detour.md "Terms"). */
interface Visit {
  deliveryId: string | null;
  detour: boolean;
  discloses: boolean;
  fromQuestion: boolean;
  gateOpen: boolean;
  question: { form: QuestionForm; a: number; b: number; c?: number | undefined; d?: number | undefined; hasHelp: boolean } | null;
  /** Where "Back to your question" and the notice's other choices lead; null without a question to return to. */
  back: string | null;
  /** The check run of a supported check question, for "Show visual help instead"; null for practice. */
  checkRunId: string | null;
}

/** A supported check question resolved again for the notice: its lessons, prompt, and help; "failed" keeps the gate shut. */
type CheckQuestion = { kind: "loading" } | { kind: "done"; instance: InstanceDto } | { kind: "failed" };

export function LessonPage({ id, api = practiceApi }: { id: string; api?: PracticeApi }) {
  const store = useStore();
  const { state } = store;
  const { path, search, navigate, replace } = useRouter();
  const lang = state.language;
  const [lesson, setLesson] = useState<LessonDetail | null>(null);
  const [skills, setSkills] = useState<Record<string, SkillDto>>({});
  const [failed, setFailed] = useState(false);
  const [contents, setContents] = useState<Partial<Record<Lang, string>>>({});
  const [contentFailed, setContentFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const [visit, setVisit] = useState<Visit | null>(null);
  const [lessonsCheck, setLessonsCheck] = useState<"none" | "pending" | "done" | "failed">("none");
  const [from] = useState(() => new URLSearchParams(search).get("from"));
  const fromQuestion = from === "question";
  // `checkQuestion`: the supported check question this visit is about, found once; none makes it spec 003's visit.
  // It stays in the address, so a reload or a history visit is about the same question while it is on screen.
  const [checkQuestionId] = useState(() => new URLSearchParams(search).get(CHECK_QUESTION));
  const [checkDetour] = useState(() => (checkQuestionId ? checkDetourOf(state.checkRuns, checkQuestionId) : null));
  const [checkQuestion, setCheckQuestion] = useState<CheckQuestion>({ kind: "loading" });
  const recorded = useRef(false);

  useEffect(() => {
    if (!checkDetour) return;
    let live = true;
    const { definitionId, version, seed } = identityOf(checkDetour.delivery);
    const recorded = checkDetour.delivery.instance;
    // Only the recorded question: an identity that now resolves to another form or other numbers keeps the gate shut.
    api.getInstance(definitionId, version, seed ?? null).then(
      (instance) => live && setCheckQuestion(sameQuestion(instance, recorded) ? { kind: "done", instance } : { kind: "failed" }),
      () => live && setCheckQuestion({ kind: "failed" }),
    );
    return () => {
      live = false;
    };
  }, [api, checkDetour]);

  // The origin is read once; dropping it means a reload or a later history visit is not a visit from the question.
  // The check question it names stays: the notice must survive a reload as practice's does (PR 53 review).
  useEffect(() => {
    if (!new URLSearchParams(search).has("from")) return;
    const kept = checkQuestionId ? `?${CHECK_QUESTION}=${encodeURIComponent(checkQuestionId)}` : "";
    // Keep a section fragment (#why) when dropping the query, so a direct section link still lands there.
    replace(`${path}${kept}${window.location.hash}`);
  }, [path, search, replace, checkQuestionId]);

  useEffect(() => {
    let cancelled = false;
    setFailed(false);
    api
      .getLesson(id)
      .then(async (detail) => {
        if (cancelled) return;
        setLesson(detail);
        const ids = [...new Set(detail.practice.map((p) => p.skill).filter(Boolean))];
        const loaded = await Promise.all(ids.map((s) => api.getSkill(s)));
        if (!cancelled) setSkills(Object.fromEntries(loaded.map((s) => [s.id, s])));
      })
      .catch(() => {
        if (!cancelled) setFailed(true);
      });
    return () => {
      cancelled = true;
    };
  }, [api, id]);

  // Decide the visit once, from the store as it is now.
  useEffect(() => {
    if (!lesson || visit) return;
    if (checkDetour) {
      const { run, delivery } = checkDetour;
      const { definitionId, version, a, b, c, d } = delivery.instance;
      const form = formOf(delivery.instance);
      const listed = lesson.practice.some((p) => p.definition === definitionId && p.version === version);
      const detour = listed && !hasCorrect(delivery) && !delivery.events.some((e) => e.type === "skipped");
      if (detour && checkQuestion.kind === "loading") return;
      const instance = checkQuestion.kind === "done" ? checkQuestion.instance : null;
      const entry = instance?.lessons?.find((l) => l.id === lesson.id);
      // As for practice: without a decision from the service, the gate stays shut.
      const discloses = detour && (entry ? entry.discloses : !instance?.lessons);
      setVisit({
        deliveryId: delivery.id,
        detour,
        discloses,
        fromQuestion: from === "check", // the link itself; a reload or a history visit is not
        gateOpen: !discloses,
        // The recorded question in its own form, with every number (PR 68 review).
        question: detour ? { form, a, b, c, d, hasHelp: (instance?.representations.help.length ?? 0) > 0 } : null,
        back: `/checks/${encodeURIComponent(run.checkId)}/${encodeURIComponent(run.id)}`,
        checkRunId: run.id,
      });
      return;
    }
    const question = currentQuestion(state.deliveries, state.currentDeliveryId);
    const listed = Boolean(question && lesson.practice.some((p) => p.definition === question.instance.definitionId && p.version === question.instance.version));
    if (listed && !state.instance?.lessons && lessonsCheck !== "done" && lessonsCheck !== "failed") {
      if (lessonsCheck === "none") {
        setLessonsCheck("pending");
        void store.ensureInstanceLessons().then((ok) => setLessonsCheck(ok ? "done" : "failed"));
      }
      return;
    }
    const entry = state.instance?.lessons?.find((l) => l.id === lesson.id);
    // Without a decision from the service, keep the gate closed: an unrecorded reveal is worse than one more click.
    const discloses = listed && (entry ? entry.discloses : lessonsCheck === "failed");
    const instance = state.instance;
    setVisit({
      deliveryId: state.currentDeliveryId,
      detour: listed,
      discloses,
      fromQuestion,
      gateOpen: !discloses,
      question: listed && instance ? { form: formOf(instance), a: instance.a, b: instance.b, c: instance.c, d: instance.d, hasHelp: instance.representations.help.length > 0 } : null,
      back: state.skillId ? `/practice/${encodeURIComponent(state.skillId)}` : null,
      checkRunId: null,
    });
  }, [lesson, visit, state, lessonsCheck, fromQuestion, store, checkDetour, checkQuestion, lang]);

  const gateOpen = visit?.gateOpen ?? false;
  const cached = contents[lang];
  useEffect(() => {
    if (!gateOpen || cached !== undefined) return;
    let cancelled = false;
    setContentFailed(false);
    api
      .getLessonContent(id, lang)
      .then((content) => {
        if (!cancelled) setContents((prev) => ({ ...prev, [lang]: content.markdown }));
      })
      .catch(() => {
        if (!cancelled) setContentFailed(true);
      });
    return () => {
      cancelled = true;
    };
  }, [api, id, lang, cached, attempt, gateOpen]);

  // While the selected language loads, keep showing the other one, so the section can be restored after.
  const shown: { lang: Lang; markdown: string } | null = useMemo(() => {
    if (cached !== undefined) return { lang, markdown: cached };
    const other = (Object.entries(contents) as [Lang, string][])[0];
    return other ? { lang: other[0], markdown: other[1] } : null;
  }, [contents, lang, cached]);

  // The language on screen when the content first renders is the language of the view (specs/004).
  const shownLanguage = useRef<Lang>(lang);
  shownLanguage.current = shown?.lang ?? lang;
  const onShown = useCallback(() => {
    if (!visit || recorded.current) return;
    recorded.current = true; // once per visit: the lesson event and the lesson view alike
    store.lessonShown({ deliveryId: visit.deliveryId, detour: visit.detour, discloses: visit.discloses, fromQuestion: visit.fromQuestion });
    store.lessonViewed(id, shownLanguage.current);
  }, [visit, store, id]);

  const practiceEntry = useCallback(
    (attributes: Record<string, string>, key: string) => {
      const entry = lesson?.practice.find((p) => p.definition === attributes.definition && String(p.version) === attributes.version);
      if (!entry) return <Placeholder key={key} lang={lang} />;
      const ladder = skills[entry.skill]?.ladder.find((l) => l.definition === entry.definition && l.version === entry.version);
      return <PracticeEntry key={key} lessonId={id} definition={entry.definition} version={entry.version} skill={entry.skill} description={ladder?.description[lang] ?? entry.definition} lang={lang} />;
    },
    [lesson, skills, lang],
  );
  // Visuals load their models only here, inside the rendered lesson, so nothing is requested behind the notice.
  const visual = useCallback(
    (attributes: Record<string, string>, key: string) => {
      const n = (name: string) => Number.parseInt(attributes[name] ?? "", 10);
      switch (attributes.type) {
        case "ten-frame-explorer":
          return <TenFrameExplorer key={key} start={Number.isNaN(n("start")) ? 0 : n("start")} lang={lang} api={api} />;
        case "number-line-explorer":
          return Number.isNaN(n("start")) ? <Placeholder key={key} lang={lang} /> : <NumberLineExplorer key={key} start={n("start")} lang={lang} api={api} />;
        case "balance-explorer":
          return Number.isNaN(n("a")) || Number.isNaN(n("b")) ? <Placeholder key={key} lang={lang} /> : <BalanceExplorer key={key} a={n("a")} b={n("b")} lang={lang} api={api} />;
        case "balance-sharing-explorer":
          return Number.isNaN(n("a")) || Number.isNaN(n("b")) ? <Placeholder key={key} lang={lang} /> : <SharingExplorer key={key} a={n("a")} b={n("b")} lang={lang} api={api} />;
        case "balance-two-step-explorer":
          return [n("a"), n("c"), n("b")].some(Number.isNaN) ? <Placeholder key={key} lang={lang} /> : <TwoStepExplorer key={key} a={n("a")} c={n("c")} b={n("b")} lang={lang} api={api} />;
        case "balance-both-sides-explorer":
          return [n("a"), n("c"), n("d"), n("b")].some(Number.isNaN) ? <Placeholder key={key} lang={lang} /> : <BothSidesExplorer key={key} a={n("a")} c={n("c")} d={n("d")} b={n("b")} lang={lang} api={api} />;
        case "fraction-explorer":
          return Number.isNaN(n("parts")) ? <Placeholder key={key} lang={lang} /> : <FractionExplorer key={key} parts={n("parts")} lang={lang} api={api} />;
        case "equal-fractions-explorer":
          return Number.isNaN(n("a")) || Number.isNaN(n("b")) ? <Placeholder key={key} lang={lang} /> : <EqualFractionsExplorer key={key} a={n("a")} b={n("b")} lang={lang} api={api} />;
        case "percent-explorer":
          return Number.isNaN(n("coloured")) ? <Placeholder key={key} lang={lang} /> : <PercentExplorer key={key} coloured={n("coloured")} lang={lang} api={api} />;
        case "percent-bar-explorer":
          return Number.isNaN(n("whole")) ? <Placeholder key={key} lang={lang} /> : <PercentBarExplorer key={key} whole={n("whole")} lang={lang} api={api} />;
        case "perimeter-explorer":
        case "area-explorer":
        case "times-explorer":
          return Number.isNaN(n("width")) || Number.isNaN(n("height")) ? <Placeholder key={key} lang={lang} /> : <RectangleExplorer key={key} measure={attributes.type === "area-explorer" ? "area" : attributes.type === "times-explorer" ? "times" : "perimeter"} width={n("width")} height={n("height")} lang={lang} api={api} />;
        case "square-explorer":
          return Number.isNaN(n("side")) ? <Placeholder key={key} lang={lang} /> : <SquareExplorer key={key} side={n("side")} lang={lang} api={api} />;
        case "l-area":
        case "l-perimeter":
        // specs/053: the line through the points (a, b) and (c, d).
        case "slope":
        // specs/055: the line through the points (a, b) and (c, d), back to the y axis.
        case "intercept":
        // specs/054: the four numbers on a number line.
        case "range":
        // specs/058: three terms and the number of the one asked for.
        case "sequence":
        // specs/056: the four numbers on a number line.
        case "median":
          return [n("a"), n("b"), n("c"), n("d")].some(Number.isNaN) ? <Placeholder key={key} lang={lang} /> : <StepVisual key={key} type={attributes.type} a={n("a")} b={n("b")} c={n("c")} d={n("d")} lang={lang} api={api} />;
        case "equal-fraction":
        case "fraction-sum":
        case "fraction-difference":
        case "fraction-of":
          return [n("a"), n("b"), n("c")].some(Number.isNaN) ? <Placeholder key={key} lang={lang} /> : <StepVisual key={key} type={attributes.type} a={n("a")} b={n("b")} c={n("c")} lang={lang} api={api} />;
        case "plus-times":
        case "minus-times":
        case "brackets-times":
          // specs/024: a + b · c, a − b · c, and (a + b) · c.
        case "signed-equation":
          // specs/023: ax + c = b.
        case "length-unit":
          // specs/028: a in the unit b, written in the unit c.
        case "time-unit":
          // specs/029: the same for time.
        case "volume-unit":
          // specs/030: and for volume.
        case "mass-unit":
          // specs/031: and for mass.
        case "missing-angle":
          // specs/032: the angles a and b of the figure c.
        case "mean":
          // specs/033: the three numbers a, b, and c.
        case "mean-missing":
          // specs/043: the mean a, and two numbers b and c of three.
        case "trapezoid-area":
          // specs/050: a trapezoid with parallel sides a and b and height c.
        case "mixed-fraction":
          // specs/070: a wholes and b/c as one fraction.
        case "fraction-times":
          // specs/073: a times the fraction b/c.
        case "fraction-share":
          // specs/074: a/b divided by c.
        case "whole-by-fraction":
          // specs/075: a divided by the fraction b/c.
        case "substitution":
          // specs/051: the value of a · x + b when x = c.
        case "cuboid-volume":
          // specs/034: a box a long, b wide, and c high.
        case "cuboid-surface":
          // specs/035: and its surface area.
        case "box-height":
          // specs/042: a box with volume a and a bottom b by c.
        case "combinations":
          // specs/084: a things of one kind, b of another, and c of a third, or 1 when there are two kinds.
        case "expand-brackets":
          // specs/088: the number in front of the brackets, and in them the number before x and the one without, negative when subtracted.
        case "like-terms":
          // specs/087: the numbers before x in the first and the last term, which is negative when subtracted, with the number without x between.
        case "standard-form":
          // specs/086: the tenths in front, the exponent, and 1 to write the number out or 2 to find the exponent.
        case "power-rule":
          // specs/085: the base, the first exponent, and the second, negative when the powers are divided.
        case "repeated-growth":
          // specs/091: an amount a that changes by b percent a year, below 0 for a fall, for c years.
        case "similar-triangles":
          // specs/099: two sides a and b of a triangle, and the side c of a similar one that matches a.
        case "expected-count":
          // specs/101: a red and b blue balls, and c draws.
        case "area-unit":
          // specs/106: an area a in the unit b, written in the unit c.
        case "pyramid-volume":
          // specs/107: a pyramid c high on a rectangle a long and b wide.
        case "simple-interest":
          // specs/083: an amount a at b percent a year for c months.
        case "map-scale":
          // specs/082: a length a on paper (c = 1) or in reality (c = 2), in the scale 1 : b.
        case "cylinder-volume":
          // specs/079: a cylinder b high, a across (c = 1) or with a radius of a (c = 2).
        case "unit-rate":
          // specs/037: a things for b kr, and c things to price.
        case "ratio-share":
          // specs/038: c kr shared in the ratio a : b.
          return [n("a"), n("b"), n("c")].some(Number.isNaN) ? <Placeholder key={key} lang={lang} /> : <StepVisual key={key} type={attributes.type} a={n("a")} b={n("b")} c={n("c")} lang={lang} api={api} />;
        case "unlike-fraction-sum":
        case "unlike-fraction-difference":
          // specs/022: two fractions, a/b and c/d.
        case "equation-pair":
          // specs/092: ax + y = c and bx + y = d, with b below 0 when y is subtracted in the second.
        case "fraction-product":
          // specs/059: and two to multiply.
        case "fraction-quotient":
          // specs/060: and two to divide.
          return [n("a"), n("b"), n("c"), n("d")].some(Number.isNaN) ? <Placeholder key={key} lang={lang} /> : <StepVisual key={key} type={attributes.type} a={n("a")} b={n("b")} c={n("c")} d={n("d")} lang={lang} api={api} />;
        case "make-ten":
        case "groups":
        case "number-line-sum":
        case "number-line-difference":
        case "fraction-percent":
        case "fraction-decimal":
          // specs/065: a/b as a decimal.
        case "decimal-fraction":
          // specs/066: a tenths or hundredths, a decimal, as a fraction.
        case "fraction-mixed":
          // specs/071: a/b, above 1, as a mixed number.
        case "simplify-fraction":
          // specs/072: a/b, below 1, in lowest terms.
        case "percent-of":
        case "grid-perimeter":
        case "side-perimeter":
        case "grid-area":
        case "side-area":
        case "square-number":
        case "power":
        case "square-root":
        case "hypotenuse":
        case "leg":
        case "groups-of":
        case "times":
        case "quotient":
        case "signed-product":
        case "signed-quotient":
        case "common-factor":
        case "common-multiple":
        case "round":
        case "place-value":
        case "triangle-area":
        case "parallelogram-area":
        case "discount":
        case "markup":
        case "distance":
        case "find-percent":
        case "probability":
        case "percent-whole":
        case "cut-percent":
        case "rise-percent":
        case "perimeter-side":
        case "area-side":
        case "decimal-sum":
        case "decimal-difference":
        case "decimal-product":
        case "decimal-quotient":
        case "decimal-shift":
        case "place-quotient":
        case "decimal-round":
        case "circle-circumference":
        case "line-zero":
        case "speed-unit":
        case "polygon-angles":
        case "long-product":
        case "two-digit-quotient":
        case "division-remainder":
        case "two-digit-product":
        case "two-digit-difference":
        case "two-digit-sum":
        case "take-away":
        case "growth-factor":
        case "factor-out":
        case "travel-speed":
        case "travel-time":
        case "circle-diameter":
        case "circle-area":
          // specs/061, specs/062, specs/063, specs/064, specs/067, specs/068, specs/069: two numbers a and b in hundredths; specs/025, specs/026, specs/027: the greatest common factor and the least common multiple of a and b;
          // specs/077: a circle's diameter, b = 1, or radius, b = 2, a; specs/078: a circumference a in hundredths, with b = 1 for the diameter and b = 2 for the radius; specs/079: a cylinder's diameter, c = 1, or radius, c = 2, and its height b; specs/080: a distance a in km and a speed b in km/h; specs/081: a distance a in km and a time b in half hours; specs/089: the number before x, and the one without, negative when subtracted; specs/090: a change of a percent, up when b is 1 and down when it is 2; specs/093: a first number and a number to take away; specs/094: two two-digit numbers to add; specs/095: a first number and a two-digit number to take away; specs/096: a two-digit number and a one-digit number to multiply; specs/097: a number and what to divide it by; specs/098: a larger number and what to divide it by; specs/100: two two-digit numbers to multiply; specs/102: the number of sides, and what is asked for or known; specs/103: a speed, to km/h when b is 1 and to m/s when it is 2; specs/104: the slope of the line and its constant; specs/076: a circle's diameter, b = 1, or radius, b = 2, a; specs/036, specs/049: a triangle's or a parallelogram's base a and height b; specs/039, specs/044: a price a cut or raised by b %; specs/052: a speed a for b hours; specs/045: a part a of a whole b; specs/046: a part a that is b % of the whole; specs/047, specs/048: an old price a and a new price b; specs/040: a perimeter a and a side b; specs/041: an area a and a side b.
          return Number.isNaN(n("a")) || Number.isNaN(n("b")) ? <Placeholder key={key} lang={lang} /> : <StepVisual key={key} type={attributes.type} a={n("a")} b={n("b")} lang={lang} api={api} />;
        default:
          return <Placeholder key={key} lang={lang} />;
      }
    },
    [api, lang],
  );
  const components: LessonComponents = useMemo(() => ({ visual, practice: practiceEntry }), [visual, practiceEntry]);

  usePageTitle(lesson ? lesson.titles[lang] : null);
  // A link to a section (/lessons/x#why) lands on that section (LessonView), so the heading leaves the focus alone then.
  const [toSection] = useState(() => typeof window !== "undefined" && window.location.hash.length > 1);

  if (failed) return <Paragraph>{translate(lang, "lesson.notFound")}</Paragraph>;
  if (!lesson || !visit) return <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>;

  const practiceHref = `/practice/${encodeURIComponent(state.skillId ?? "")}`;
  const loading = <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>;
  return (
    <article className="mkx-prose mkx-lesson" data-testid="lesson-page">
      {visit.detour && visit.question && visit.back ? <ReturnBanner form={visit.question.form} a={visit.question.a} b={visit.question.b} c={visit.question.c} d={visit.question.d} href={visit.back} lang={lang} /> : null}
      <PageHeading stays={toSection}>{lesson.titles[lang]}</PageHeading>
      <p>
        <span className="mkx-status" data-status={lesson.status} data-testid="lesson-status">
          {translate(lang, `lesson.status.${lesson.status}`)}
        </span>
      </p>
      <Paragraph data-size="lg">{lesson.objectives[lang]}</Paragraph>
      {!visit.gateOpen && visit.question ? (
        <LessonGate
          prompt={isPicture(visit.question.form) ? null : writtenQuestion(lang, visit.question.form, visit.question.a, visit.question.b, visit.question.c, visit.question.d)}
          spoken={isSaidApart(visit.question.form) ? accessibleQuestion(lang, visit.question.form, visit.question.a, visit.question.b, visit.question.c, visit.question.d) : undefined}
          hasHelp={visit.question.hasHelp}
          lang={lang}
          onOpen={() => setVisit({ ...visit, gateOpen: true })}
          onHelp={() => {
            if (visit.checkRunId) store.showCheckHelpInstead(visit.checkRunId);
            else store.showHelpInstead();
            navigate(visit.back ?? practiceHref);
          }}
          onCancel={() => navigate(visit.back ?? practiceHref)}
        />
      ) : contentFailed && cached === undefined ? (
        // The selected language failed: say so, even when another language is cached, rather than keep showing it.
        <div role="alert" className="mkx-placeholder" data-testid="lesson-content-failed">
          <Paragraph>{translate(lang, "lesson.contentFailed")}</Paragraph>
          <Button variant="secondary" data-size="md" className="mkx-target" onClick={() => setAttempt((n) => n + 1)}>
            {translate(lang, "lesson.retry")}
          </Button>
        </div>
      ) : shown ? (
        <Suspense fallback={loading}>
          {/* The contribution links render inside the lesson, after it: never before the lesson is shown (the source on
              GitHub would otherwise get round the notice), and always for the translation on screen. */}
          <LessonView
            lessonId={lesson.id}
            lang={shown.lang}
            markdown={shown.markdown}
            components={components}
            onShown={onShown}
            footer={(displayed, section) => (
              <footer className="mkx-lesson-footer" data-testid="lesson-contribute">
                <a href={editUrl(lesson.id, lesson.translations[displayed])} target="_blank" rel="noopener noreferrer">
                  {translate(lang, "lesson.edit")}
                </a>
                <a
                  href={issueUrl(
                    translate(lang, "lesson.issueTitle", { id: lesson.id }),
                    translate(lang, "lesson.issueBody", { id: lesson.id, version: lesson.version, lang: displayed, section: section ?? translate(lang, "lesson.issueTop") }),
                  )}
                  target="_blank"
                  rel="noopener noreferrer"
                >
                  {translate(lang, "lesson.suggest")}
                </a>
              </footer>
            )}
          />
        </Suspense>
      ) : (
        loading
      )}
      <CheckEntry skills={lesson.skills} lang={lang} api={api} />
    </article>
  );
}

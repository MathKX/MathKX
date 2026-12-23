// A check's summary (specs/006 contracts/summary.md "The summary"): the independent part in three groups, each
// question with the learner's answer, the correct answer, and its explanation; then, after a switch, the supported
// part, each question with its practice outcome and never the tag "Worth revisiting"; then, for a run ended by a new
// check, the questions not answered. It is derived from the recorded run, so later content changes never change it,
// and it records nothing: answers and explanations are fetched here, never through the store. No score, fraction,
// percentage, streak, time, or mastery word.
import { useEffect, useRef, useState } from "react";
import { Button, Heading, Paragraph } from "@digdir/designsystemet-react";
import type { AnswerDto, Identity, InstanceDto, PracticeApi, StepDto } from "../api/types";
import { StepPanel } from "../components/StepPanel";
import { FractionText, mixedText, typedMixed } from "../components/math/Fraction";
import { accessibleQuestion, formOf, writtenQuestion } from "../components/math/MathExpr";
import { isOrderForm } from "../components/math/OrderSteps";
import { formatDate, translate, translateCode, type Lang } from "../i18n";
import { Link, hasNavigatedInApp } from "../router";
import { summarizeRun, type CheckQuestionRef, type CheckRun } from "../state/checks";
import { decimalText } from "../components/math/Decimals";
import { answerKindOf, identityOf, listAnswers, sameQuestion, type AnswerValue, type Delivery, type ShownQuestion } from "../state/observations";
import { derive } from "../state/outcomes";

type Group = "correct" | "revisit" | "skipped";
const GROUPS: { group: Group; key: string }[] = [
  { group: "correct", key: "check.groupCorrect" },
  { group: "revisit", key: "check.groupRevisit" },
  { group: "skipped", key: "check.groupSkipped" },
];

/** A fetched value: still loading, the confirmed value, or unavailable (failed, or for other operands). */
type Fetched<T> = { kind: "loading" } | { kind: "matched"; value: T } | { kind: "unavailable" };

/** The service's answer, as a learner's answer is recorded: a fraction is "3/4" (specs/016), and a mixed number "2 3/4" (specs/071). */
const answerOf = ({ answer }: AnswerDto): AnswerValue =>
  answer.kind === "decimal" ? decimalText(answer.value, answer.denominator) : answer.denominator === undefined ? answer.value : answer.kind === "mixed" ? mixedText(answer.wholes ?? 0, answer.value, answer.denominator) : `${answer.value}/${answer.denominator}`;

/** The question as My work writes it, in its own form (specs/013 FR-001). */
function Expression({ question, lang }: { question: ShownQuestion; lang: Lang }) {
  const form = formOf(question);
  const written = writtenQuestion(lang, form, question.a, question.b, question.c, question.d);
  if (isOrderForm(form) || form === "length-unit" || form === "volume-unit" || form === "mass-unit" || form === "ratio-share" || form === "discount" || form === "markup" || form === "distance" || form === "slope" || form === "intercept" || form === "range" || form === "sequence" || form === "median" || form === "find-percent" || form === "probability" || form === "percent-whole" || form === "cut-percent" || form === "rise-percent" || form === "area-side" || form === "box-height" || form === "travel-time" || form === "travel-speed" || form === "map-scale" || form === "simple-interest") {
    // The brackets said, not left to punctuation (specs/024, PR 105 review); the units said in words (specs/028); the
    // ratio's and the scale's colon said as "til" / "to" (specs/038, PR 119 review; specs/082).
    return (
      <strong data-testid="check-expression">
        <span aria-hidden="true">{written}</span>
        <span className="mkx-visually-hidden">{accessibleQuestion(lang, form, question.a, question.b, question.c, question.d)}</span>
      </strong>
    );
  }
  return <strong data-testid="check-expression"><FractionText text={written} lang={lang} /></strong>;
}

/**
 * The explanation of one question: offered only when its identity still resolves to the question it is shown as, the
 * same form and numbers: the recorded ones for a reached question, or its answer response's for an unreached one
 * (research R11; PR 68 review).
 */
function Explanation({ identity, question, lang, api }: { identity: Identity; question: ShownQuestion; lang: Lang; api: PracticeApi }) {
  const [instance, setInstance] = useState<Fetched<InstanceDto>>({ kind: "loading" });
  const [open, setOpen] = useState(false);
  const [steps, setSteps] = useState<StepDto[]>([]);
  const [failed, setFailed] = useState(false);
  const { definitionId, version, seed } = identity;

  useEffect(() => {
    let live = true;
    api.getInstance(definitionId, version, seed ?? null).then(
      (resolved) => live && setInstance(sameQuestion(resolved, question) ? { kind: "matched", value: resolved } : { kind: "unavailable" }),
      () => live && setInstance({ kind: "unavailable" }),
    );
    return () => {
      live = false;
    };
    // The question is compared by value: a new object for the same question fetches nothing again.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [api, definitionId, version, seed, formOf(question), question.a, question.b, question.c, question.d]);

  const fetchStep = async (resolved: InstanceDto, index: number) => {
    try {
      const step = await api.getStep(resolved.identity, "explanation", index);
      setSteps((shown) => [...shown.slice(0, index), step]);
    } catch {
      setFailed(true);
    }
  };

  if (instance.kind === "loading") return null;
  if (instance.kind === "unavailable" || failed) {
    return <Paragraph data-testid="check-explanation-unavailable">{translate(lang, "check.explanationUnavailable")}</Paragraph>;
  }
  const resolved = instance.value;
  const toggle = () => {
    const next = !open;
    setOpen(next);
    if (next && steps.length === 0) void fetchStep(resolved, 0);
  };
  return (
    <div className="mkx-explanation">
      <Button type="button" variant="tertiary" data-size="md" className="mkx-target" aria-expanded={open} onClick={toggle} data-testid="check-explanation-toggle">
        {translate(lang, open ? "practice.hideExplanation" : "practice.showExplanation")}
      </Button>
      {open ? <StepPanel kind="explanation" instance={resolved} steps={steps} currentIndex={steps.length - 1} lang={lang} onNext={() => void fetchStep(resolved, steps.length)} /> : null}
    </div>
  );
}

/**
 * The correct answer of a reached question: a correct submission's value, or else the service's answer, shown only
 * when it names the recorded question, its form and every number. While it loads nothing is shown; a missing answer never reads as a wrong one.
 */
function CorrectAnswer({ delivery, lang, api }: { delivery: Delivery; lang: Lang; api: PracticeApi }) {
  const correct = delivery.events.find((e) => e.type === "submission" && e.status === "correct");
  const known = correct?.type === "submission" ? correct.value : null;
  const [answer, setAnswer] = useState<Fetched<AnswerValue>>(known === null ? { kind: "loading" } : { kind: "matched", value: known });

  useEffect(() => {
    if (known !== null) return;
    let live = true;
    api.getAnswer(identityOf(delivery)).then(
      (response) => live && setAnswer(sameQuestion(response, delivery.instance) ? { kind: "matched", value: answerOf(response) } : { kind: "unavailable" }),
      () => live && setAnswer({ kind: "unavailable" }),
    );
    return () => {
      live = false;
    };
  }, [api, delivery, known]);

  if (answer.kind === "loading") return null;
  if (answer.kind === "unavailable") return <Paragraph data-testid="check-answer-unavailable">{translate(lang, "check.answerUnavailable")}</Paragraph>;
  return <Paragraph data-testid="check-correct-answer"><FractionText text={translate(lang, "check.correctAnswer", { a: answer.value })} lang={lang} /></Paragraph>;
}

/** The learner's answers: every submission in order (a supported question can have several), the skip, or none. */
function yourAnswer(delivery: Delivery, lang: Lang): string {
  const answers = delivery.events.flatMap((e) => (e.type === "submission" ? [e.originalText.trim()] : []));
  const form = formOf(delivery.instance);
  if (answers.length > 0) return translate(lang, "check.yourAnswer", { text: listAnswers(form, answerKindOf(form) === "mixed" ? answers.map(typedMixed) : answers) });
  return translate(lang, delivery.events.some((e) => e.type === "skipped") ? "check.skippedAnswer" : "check.noAnswer");
}

function SummaryQuestion({ delivery, position, group, lang, api }: { delivery: Delivery; position: number; group: Group | "supported" | "notAnswered"; lang: Lang; api: PracticeApi }) {
  const { instance } = delivery;
  return (
    <li className="mkx-check-question" data-testid="check-question" data-position={position}>
      <Paragraph>
        <Expression question={instance} lang={lang} />
        {group === "revisit" ? (
          <>
            {" "}
            <span className="mkx-tag" data-testid="check-revisit-tag">
              {translate(lang, "check.groupRevisit")}
            </span>
          </>
        ) : null}
      </Paragraph>
      {/* A supported question is practice: spec 002's outcome, derived from its events. */}
      {group === "supported" ? <Paragraph data-testid="check-outcome">{translateCode(lang, "outcome", derive(delivery).outcome)}</Paragraph> : null}
      <Paragraph data-testid="check-your-answer">
        <FractionText text={yourAnswer(delivery, lang)} lang={lang} />
      </Paragraph>
      <CorrectAnswer delivery={delivery} lang={lang} api={api} />
      <Explanation identity={identityOf(delivery)} question={instance} lang={lang} api={api} />
    </li>
  );
}

/**
 * A question the run never reached: it has an identity and no recorded operands, so its expression and answer both
 * come from one answer response, which names the operands it answers. If that fails, the question is still listed,
 * by its position only. While it loads nothing is shown.
 */
function UnreachedQuestion({ question, position, lang, api }: { question: CheckQuestionRef; position: number; lang: Lang; api: PracticeApi }) {
  const [answer, setAnswer] = useState<Fetched<{ question: ShownQuestion; value: AnswerValue }>>({ kind: "loading" });
  const { definitionId, version, seed } = question;

  useEffect(() => {
    let live = true;
    const identity: Identity = { definitionId, version };
    if (seed !== undefined) identity.seed = seed;
    api.getAnswer(identity).then(
      (response) =>
        live && setAnswer({ kind: "matched", value: { question: { form: formOf(response), a: response.a, b: response.b, c: response.c, d: response.d }, value: answerOf(response) } }),
      () => live && setAnswer({ kind: "unavailable" }),
    );
    return () => {
      live = false;
    };
  }, [api, definitionId, version, seed]);

  if (answer.kind === "loading") return <li className="mkx-check-question" data-testid="check-question" data-position={position} />;
  if (answer.kind === "unavailable") {
    return (
      <li className="mkx-check-question" data-testid="check-question" data-position={position}>
        <Paragraph data-testid="check-unreached-unavailable">{translate(lang, "check.unreachedUnavailable", { n: position })}</Paragraph>
      </li>
    );
  }
  const { question: shown, value } = answer.value;
  return (
    <li className="mkx-check-question" data-testid="check-question" data-position={position}>
      <Paragraph>
        <Expression question={shown} lang={lang} />
      </Paragraph>
      <Paragraph data-testid="check-your-answer">{translate(lang, "check.noAnswer")}</Paragraph>
      <Paragraph data-testid="check-correct-answer"><FractionText text={translate(lang, "check.correctAnswer", { a: value })} lang={lang} /></Paragraph>
      <Explanation identity={question} question={shown} lang={lang} api={api} />
    </li>
  );
}

export interface CheckSummaryProps {
  run: CheckRun;
  lang: Lang;
  api: PracticeApi;
  /** The run ended by an action on this page: the heading takes focus, as it does after an in-app navigation. */
  takeFocus: boolean;
}

export function CheckSummary({ run, lang, api, takeFocus }: CheckSummaryProps) {
  const summary = summarizeRun(run);
  const headingRef = useRef<HTMLHeadingElement>(null);
  const [title, setTitle] = useState<{ nb: string; en: string } | null>(null);

  useEffect(() => {
    if (takeFocus || hasNavigatedInApp()) headingRef.current?.focus();
    // On arrival only.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    let live = true;
    api.getCheck(run.checkId, run.checkVersion).then(
      (check) => live && setTitle(check.title),
      () => undefined, // omitted when it cannot be loaded
    );
    return () => {
      live = false;
    };
  }, [api, run.checkId, run.checkVersion]);

  return (
    <section className="mkx-prose" data-testid="check-summary">
      <Heading level={1} data-size="lg" ref={headingRef} tabIndex={-1} className="mkx-page-heading" data-testid="check-summary-heading">
        {translate(lang, "check.summaryTitle")}
      </Heading>
      {title ? <Paragraph data-testid="check-title">{title[lang]}</Paragraph> : null}
      <Paragraph data-testid="check-date">{formatDate(lang, run.startedAt)}</Paragraph>
      <Paragraph data-testid="check-snapshot">{translate(lang, "check.policySnapshot")}</Paragraph>

      <section aria-labelledby={`${run.id}-independent`}>
        <Heading level={2} data-size="md" id={`${run.id}-independent`}>
          {translate(lang, "check.independentTitle")}
        </Heading>
        {run.switchAt === 1 ? <Paragraph data-testid="check-no-independent">{translate(lang, "check.noIndependent")}</Paragraph> : null}
        {run.switchAt === 1 ? null : GROUPS.map(({ group, key }) => {
          const positions = summary[group];
          const id = `${run.id}-${group}`;
          return (
            <section key={group} aria-labelledby={id} data-testid={`check-group-${group}`}>
              <Heading level={3} data-size="sm" id={id}>
                {translate(lang, key)}
              </Heading>
              <Paragraph data-testid="check-group-count">{translate(lang, positions.length === 1 ? "check.groupCountOne" : "check.groupCount", { n: positions.length })}</Paragraph>
              {positions.length === 0 ? (
                <Paragraph>{translate(lang, "check.groupNone")}</Paragraph>
              ) : (
                <ol className="mkx-check-questions">
                  {positions.map((position) => {
                    const delivery = run.deliveries[position - 1];
                    return delivery ? <SummaryQuestion key={position} delivery={delivery} position={position} group={group} lang={lang} api={api} /> : null;
                  })}
                </ol>
              )}
            </section>
          );
        })}
      </section>

      {run.switchAt !== null ? (
        <section aria-labelledby={`${run.id}-supported`} data-testid="check-supported">
          <Heading level={2} data-size="md" id={`${run.id}-supported`}>
            {translate(lang, "check.supportedTitle", { i: run.switchAt })}
          </Heading>
          <Paragraph data-testid="check-supported-note">{translate(lang, "check.supportedNote")}</Paragraph>
          {summary.supported.length > 0 ? (
            <ol className="mkx-check-questions">
              {summary.supported.map((position) => {
                const delivery = run.deliveries[position - 1];
                return delivery ? <SummaryQuestion key={position} delivery={delivery} position={position} group="supported" lang={lang} api={api} /> : null;
              })}
            </ol>
          ) : (
            <Paragraph>{translate(lang, "check.groupNone")}</Paragraph>
          )}
        </section>
      ) : null}

      {summary.notAnswered.length > 0 ? (
        <section aria-labelledby={`${run.id}-not-answered`} data-testid="check-not-answered">
          <Heading level={2} data-size="md" id={`${run.id}-not-answered`}>
            {translate(lang, "check.notAnsweredTitle")}
          </Heading>
          <Paragraph data-testid="check-not-answered-note">{translate(lang, "check.notAnsweredNote")}</Paragraph>
          <ol className="mkx-check-questions">
            {summary.notAnswered.map((position) => {
              const delivery = run.deliveries[position - 1];
              const question = run.questions[position - 1]!;
              return delivery ? (
                <SummaryQuestion key={position} delivery={delivery} position={position} group="notAnswered" lang={lang} api={api} />
              ) : (
                <UnreachedQuestion key={position} question={question} position={position} lang={lang} api={api} />
              );
            })}
          </ol>
        </section>
      ) : null}

      <Paragraph data-testid="check-summary-note">{translate(lang, "check.summaryNote")}</Paragraph>
      <Paragraph>
        <Link to={`/practice/${encodeURIComponent(run.skillId)}`} className="mkx-inline-target" data-testid="check-practise-more">
          {translate(lang, "check.practiseMore")}
        </Link>{" "}
        <span data-testid="check-practise-more-note">{translate(lang, "check.practiseMoreNote")}</span>
      </Paragraph>
      <Paragraph>
        <Link to={`/checks/${encodeURIComponent(run.checkId)}`} className="mkx-inline-target" data-testid="check-again">
          {translate(lang, "check.again")}
        </Link>
      </Paragraph>
      <Paragraph>
        <Link to="/record" className="mkx-inline-target" data-testid="check-to-record">
          {translate(lang, "check.toRecord")}
        </Link>
      </Paragraph>
    </section>
  );
}

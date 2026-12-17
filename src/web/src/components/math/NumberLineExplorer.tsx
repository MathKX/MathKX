// The lesson's number-line explorer (specs/015 FR-003): the learner moves one step at a time from a start, and the
// calculation so far is written below. Every place, with its distance from the start, comes from the service, so the app
// computes no mathematics.
import { useEffect, useState } from "react";
import { Button, Paragraph } from "@digdir/designsystemet-react";
import type { NumberLineExplorerDto, PracticeApi } from "../../api/types";
import { translate, type Lang } from "../../i18n";
import { describeLine, NumberLine, type NumberLineState } from "./NumberLine";
import { Signed, spokenNumber } from "./MathExpr";

export function NumberLineExplorer({ start, lang, api }: { start: number; lang: Lang; api: PracticeApi }) {
  const [model, setModel] = useState<NumberLineExplorerDto | null>(null);
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const [index, setIndex] = useState(0);
  const [announced, setAnnounced] = useState(false);

  useEffect(() => {
    let cancelled = false;
    setFailed(false);
    api
      .getNumberLineExplorer(start)
      .then((m) => {
        if (cancelled) return;
        setModel(m);
        setIndex(m.states.findIndex((s) => s.direction === "none"));
      })
      .catch(() => !cancelled && setFailed(true));
    return () => {
      cancelled = true;
    };
  }, [api, start, attempt]);

  if (failed) {
    return (
      <div className="mkx-placeholder" role="alert" data-testid="visual-failed">
        <Paragraph>{translate(lang, "lesson.visualFailed")}</Paragraph>
        <Button variant="secondary" data-size="sm" className="mkx-target" onClick={() => setAttempt((n) => n + 1)}>
          {translate(lang, "lesson.retry")}
        </Button>
      </div>
    );
  }
  const state = model?.states[index];
  if (!model || !state) return <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>;

  const origin = model.states.findIndex((s) => s.direction === "none");
  const left = state.direction === "left";
  const moved = state.direction !== "none";
  // The places passed on the way, in walking order.
  const passed = model.states.slice(Math.min(origin, index), Math.max(origin, index) + 1).map((s) => s.position);
  const line: NumberLineState = { stops: left ? passed.reverse() : passed, ...(moved ? { direction: left ? ("left" as const) : ("right" as const), x: state.position } : {}) };
  const sentence = (number: (n: number) => string | number) =>
    translate(lang, moved ? (left ? "lesson.lineLeft" : "lesson.lineRight") : "lesson.lineStart", { start: number(model.start), steps: state.steps, position: number(state.position) });
  const go = (next: number) => {
    setIndex(next);
    setAnnounced(true);
  };
  return (
    <figure className="mkx-balance" data-testid="number-line-explorer" data-position={state.position}>
      <NumberLine stops={line.stops ?? []} landing={line.x} label={describeLine(model.start, line, lang)} />
      <p className="mkx-expr mkx-balance__equation" aria-hidden="true" data-testid="line-equation">
        <math display="inline">
          <mrow>
            <Signed n={model.start} />
            {moved ? (
              <>
                <mo>{left ? "−" : "+"}</mo>
                <mn>{state.steps}</mn>
                <mo>=</mo>
                <Signed n={state.position} />
              </>
            ) : null}
          </mrow>
        </math>
      </p>
      <figcaption>
        <Paragraph data-testid="line-sentence" aria-hidden="true">
          {sentence((n) => n)}
        </Paragraph>
      </figcaption>
      <div className="mkx-balance__controls" role="group" aria-label={translate(lang, "lesson.lineControls")}>
        <Button variant="secondary" data-size="sm" className="mkx-target" disabled={index === 0} onClick={() => go(index - 1)} data-testid="line-left">
          <span aria-hidden="true">←</span> {translate(lang, "lesson.lineGoLeft")}
        </Button>
        <Button variant="secondary" data-size="sm" className="mkx-target" disabled={index === model.states.length - 1} onClick={() => go(index + 1)} data-testid="line-right">
          {translate(lang, "lesson.lineGoRight")} <span aria-hidden="true">→</span>
        </Button>
        <Button variant="tertiary" data-size="sm" className="mkx-target" disabled={!moved} onClick={() => go(origin)} data-testid="line-reset">
          {translate(lang, "lesson.balanceReset")}
        </Button>
      </div>
      <p className="mkx-visually-hidden" aria-live="polite" data-testid="line-live">
        {announced ? sentence((n) => spokenNumber(lang, n)) : ""}
      </p>
    </figure>
  );
}

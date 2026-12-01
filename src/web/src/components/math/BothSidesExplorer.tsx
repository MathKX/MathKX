// The lesson's both-sides explorer (specs/012): ax + c = dx + b on a balance scale. The learner takes one box off both
// pans at a time and one loose weight off both pans at a time, in either order, until the boxes stand alone on the
// left; then gives each group one weight at a time, then keeps one box and one group. Every state, the number of
// groups, the weight of each side, and whether x is found come from the service, so the app computes no mathematics;
// it only draws the state it is given, and offers sharing only once the service's state has no box on the right and
// no loose weight on the left.
import { useEffect, useState } from "react";
import { Button, Paragraph } from "@digdir/designsystemet-react";
import type { BothSidesExplorerDto, BothSidesState, PracticeApi } from "../../api/types";
import { translate, type Lang } from "../../i18n";
import { SharingScale } from "./BalanceScale";
import { UNKNOWN } from "./MathExpr";

export function BothSidesExplorer({ a, c, d, b, lang, api }: { a: number; c: number; d: number; b: number; lang: Lang; api: PracticeApi }) {
  const [model, setModel] = useState<BothSidesExplorerDto | null>(null);
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const [history, setHistory] = useState<number[]>([]);
  const [index, setIndex] = useState(0);
  const [announced, setAnnounced] = useState("");

  useEffect(() => {
    let cancelled = false;
    setFailed(false);
    api
      .getBothSidesExplorer(a, c, d, b)
      .then((m) => !cancelled && setModel(m))
      .catch(() => !cancelled && setFailed(true));
    return () => {
      cancelled = true;
    };
  }, [api, a, c, d, b, attempt]);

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

  // The next states are found among the service's states, never computed: one box fewer on each pan, one loose weight
  // fewer, one more round shared once the boxes stand alone, or the kept state.
  const alone = state.rightBoxes === 0 && state.left === 0;
  const box = state.rightBoxes > 0 ? model.states.findIndex((s) => !s.kept && s.each === 0 && s.rightBoxes === state.rightBoxes - 1 && s.left === state.left) : -1;
  const weight = state.left > 0 ? model.states.findIndex((s) => !s.kept && s.each === 0 && s.left === state.left - 1 && s.rightBoxes === state.rightBoxes) : -1;
  const dealt = alone && !state.kept ? model.states.findIndex((s) => !s.kept && s.rightBoxes === 0 && s.left === 0 && s.each === state.each + 1) : -1;
  const keep = alone && !state.kept ? model.states.findIndex((s) => s.kept && s.each === state.each && s.loose === state.loose) : -1;
  const go = (next: number) => {
    const target = model.states[next];
    if (!target) return;
    setHistory((h) => [...h, index]);
    setIndex(next);
    setAnnounced(describeBothSides(target, model, lang).spoken);
  };
  const undo = () => {
    const previous = history.at(-1);
    if (previous === undefined) return;
    setHistory((h) => h.slice(0, -1));
    setIndex(previous);
    const target = model.states[previous];
    if (target) setAnnounced(describeBothSides(target, model, lang).spoken);
  };
  const reset = () => {
    setHistory([]);
    setIndex(0);
    const start = model.states[0];
    if (start) setAnnounced(describeBothSides(start, model, lang).spoken);
  };

  const described = describeBothSides(state, model, lang);
  return (
    <figure
      className="mkx-balance"
      data-testid="both-sides-explorer"
      data-right-boxes={state.rightBoxes}
      data-left={state.left}
      data-each={state.each}
      data-loose={state.loose}
      data-solved={state.solved}
    >
      <SharingScale
        a={model.groups}
        b={model.b}
        each={state.each}
        loose={state.loose}
        kept={state.kept}
        groups={alone}
        addend={{ total: model.c, remaining: state.left }}
        moved={{ total: model.d, remaining: state.rightBoxes }}
        label={described.spoken}
      />
      <p className="mkx-expr mkx-balance__equation" aria-hidden="true" data-testid="both-sides-equation">
        <math display="inline">
          {state.kept ? (
            <mrow>
              <mi>{UNKNOWN}</mi>
              <mo>=</mo>
              <mn>{state.each}</mn>
            </mrow>
          ) : (
            <mrow>
              <mn>{state.leftBoxes}</mn>
              <mi>{UNKNOWN}</mi>
              {state.left > 0 ? (
                <>
                  <mo>+</mo>
                  <mn>{state.left}</mn>
                </>
              ) : null}
              <mo>=</mo>
              {state.rightBoxes > 0 ? (
                <>
                  {state.rightBoxes === 1 ? null : <mn>{state.rightBoxes}</mn>}
                  <mi>{UNKNOWN}</mi>
                  <mo>+</mo>
                </>
              ) : null}
              <mn>{state.right}</mn>
            </mrow>
          )}
        </math>
      </p>
      <figcaption>
        <Paragraph data-testid="both-sides-sentence" aria-hidden="true" className={state.solved ? "mkx-balance__solved" : undefined}>
          {described.sentence}
        </Paragraph>
      </figcaption>
      <div className="mkx-balance__controls" role="group" aria-label={translate(lang, "lesson.bothSidesControls")}>
        <Button data-size="sm" className="mkx-target" disabled={box < 0} onClick={() => go(box)} data-testid="both-sides-take-box">
          {translate(lang, "lesson.bothSidesTakeBox")}
        </Button>
        <Button data-size="sm" className="mkx-target" disabled={weight < 0} onClick={() => go(weight)} data-testid="both-sides-take-weight">
          {translate(lang, "lesson.twoStepTake")}
        </Button>
        <Button data-size="sm" className="mkx-target" disabled={dealt < 0} onClick={() => go(dealt)} data-testid="both-sides-deal">
          {translate(lang, "lesson.sharingDeal")}
        </Button>
        <Button variant="secondary" data-size="sm" className="mkx-target" disabled={keep < 0} onClick={() => go(keep)} data-testid="both-sides-keep">
          {translate(lang, "lesson.sharingKeep")}
        </Button>
        <Button variant="tertiary" data-size="sm" className="mkx-target" disabled={history.length === 0} onClick={undo} data-testid="both-sides-undo">
          {translate(lang, "lesson.balanceUndo")}
        </Button>
        <Button variant="tertiary" data-size="sm" className="mkx-target" disabled={index === 0} onClick={reset} data-testid="both-sides-reset">
          {translate(lang, "lesson.balanceReset")}
        </Button>
      </div>
      <p className="mkx-visually-hidden" aria-live="polite" data-testid="both-sides-live">
        {announced}
      </p>
    </figure>
  );
}

/**
 * The pans in words, the sentence under the drawing, and what is announced: the pans and the level scale, then the
 * next action (take the boxes or the loose weights off, share, or keep one box and one group), or x once it is found.
 * The caption is hidden from screen readers, so the announcement carries every instruction it gives. The check's
 * weight of each side comes from the service.
 */
export function describeBothSides(
  state: Omit<BothSidesState, "solved"> & { solved?: boolean },
  model: { a: number; c: number; d: number; b: number; sides?: number },
  lang: Lang,
) {
  const { a, c, d, b } = model;
  const level = translate(lang, "lesson.balanceLevel");
  const alone = state.rightBoxes === 0 && state.left === 0;
  const left = state.left > 0 ? translate(lang, "lesson.bothSidesLeft", { boxes: state.leftBoxes, left: state.left }) : translate(lang, "lesson.bothSidesLeftAlone", { boxes: state.leftBoxes });
  const right = state.rightBoxes === 1 ? translate(lang, "lesson.bothSidesRightOne", { right: state.right }) : translate(lang, "lesson.bothSidesRight", { boxes: state.rightBoxes, right: state.right });
  const pans = state.kept
    ? translate(lang, "lesson.sharingKeptPans", { each: state.each })
    : state.rightBoxes > 0
      ? `${left} ${right}`
      : state.left > 0
        ? translate(lang, "lesson.twoStepPans", { a: state.leftBoxes, left: state.left, right: state.right })
        : translate(lang, "lesson.sharingPans", { a: state.leftBoxes, each: state.each, loose: state.loose });
  const sentence = state.solved
    ? `${translate(lang, "lesson.sharingSolved", { x: state.each })} ${translate(lang, "lesson.bothSidesCheck", { a, x: state.each, c, d, b, sides: model.sides ?? "" })}`
    : state.kept
      ? pans
      : state.rightBoxes > 0 && state.left > 0
        ? translate(lang, "lesson.bothSidesTakeBoth")
        : state.rightBoxes > 0
          ? translate(lang, "lesson.bothSidesTakeBoxes")
          : state.left > 0
            ? translate(lang, "lesson.twoStepTakeFirst", { left: state.left })
            : state.each === 0
              ? translate(lang, "lesson.twoStepAlone", { a: state.leftBoxes, right: state.right })
              : state.loose === 0
                ? translate(lang, "lesson.sharingAllShared", { each: state.each })
                : translate(lang, "lesson.sharingProgress", { each: state.each, loose: state.loose });
  const next = state.kept ? sentence : !alone || state.each === 0 ? sentence : state.loose === 0 ? translate(lang, "lesson.sharingNext") : "";
  return { pans, sentence, spoken: next ? `${pans} ${level} ${next}` : `${pans} ${level}` };
}

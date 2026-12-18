// The lessons' percent explorers (specs/017 FR-007). In the first the learner colours squares in a grid of 100, one or ten
// at a time, and sees the percentage and the fraction. In the second they colour a bar that stands for a number, 10 % at a
// time, and the service gives how much each percentage is.
import { useEffect, useState } from "react";
import { Button, Paragraph } from "@digdir/designsystemet-react";
import type { PercentBarExplorerDto, PercentExplorerDto, PracticeApi } from "../../api/types";
import { translate, type Lang } from "../../i18n";
import { Stacked } from "./Fraction";
import { Failed, Sentence } from "./FractionExplorers";
import { HundredGrid, ShareBar, describeGrid, describeShareBar, percent } from "./PercentFigures";

/** Loads a model, and again when the learner asks for it after a failure. */
function useModel<T>(load: () => Promise<T>, key: unknown): { model: T | null; failed: boolean; retry(): void } {
  const [model, setModel] = useState<T | null>(null);
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);
  useEffect(() => {
    let cancelled = false;
    setFailed(false);
    load()
      .then((m) => !cancelled && setModel(m))
      .catch(() => !cancelled && setFailed(true));
    return () => {
      cancelled = true;
    };
    // `load` is a new function in every render; `key` says when it asks for something else.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key, attempt]);
  return { model, failed, retry: () => setAttempt((n) => n + 1) };
}

function Step({ text, disabled, onClick, testid }: { text: string; disabled: boolean; onClick(): void; testid: string }) {
  return (
    <Button variant="secondary" data-size="sm" className="mkx-target" disabled={disabled} onClick={onClick} data-testid={testid}>
      {text}
    </Button>
  );
}

export function PercentExplorer({ coloured: start, lang, api }: { coloured: number; lang: Lang; api: PracticeApi }) {
  const { model, failed, retry } = useModel<PercentExplorerDto>(() => api.getPercentExplorer(start), start);
  const [chosen, setChosen] = useState<number | null>(null);

  if (failed) return <Failed lang={lang} onRetry={retry} />;
  if (!model) return <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>;

  const { squares } = model;
  const coloured = chosen ?? model.coloured;
  const go = (change: number) => setChosen(coloured + change);
  const fits = (change: number) => coloured + change >= 0 && coloured + change <= squares;
  return (
    <figure className="mkx-balance" data-testid="percent-explorer" data-coloured={coloured}>
      <HundredGrid coloured={coloured} label={describeGrid(lang, coloured)} />
      <p className="mkx-expr mkx-balance__equation" aria-hidden="true" data-testid="percent-equation">
        <math display="inline">
          <mrow>
            <Stacked top={coloured} bottom={squares} />
            <mo>=</mo>
            <mtext>{percent(lang, coloured)}</mtext>
          </mrow>
        </math>
      </p>
      <Sentence text={translate(lang, "lesson.gridSentence", { coloured, squares, x: `${coloured}/${squares}` })} announced={chosen !== null} lang={lang} />
      <div className="mkx-balance__controls" role="group" aria-label={translate(lang, "lesson.gridControls")}>
        <Step text={translate(lang, "lesson.gridMore")} disabled={!fits(1)} onClick={() => go(1)} testid="grid-more" />
        <Step text={translate(lang, "lesson.gridFewer")} disabled={!fits(-1)} onClick={() => go(-1)} testid="grid-fewer" />
        <Step text={translate(lang, "lesson.gridRowMore")} disabled={!fits(10)} onClick={() => go(10)} testid="grid-row-more" />
        <Step text={translate(lang, "lesson.gridRowFewer")} disabled={!fits(-10)} onClick={() => go(-10)} testid="grid-row-fewer" />
      </div>
    </figure>
  );
}

export function PercentBarExplorer({ whole, lang, api }: { whole: number; lang: Lang; api: PracticeApi }) {
  const { model, failed, retry } = useModel<PercentBarExplorerDto>(() => api.getPercentBarExplorer(whole), whole);
  const [index, setIndex] = useState(1);
  const [announced, setAnnounced] = useState(false);

  if (failed) return <Failed lang={lang} onRetry={retry} />;
  const state = model?.states[index];
  if (!model || !state) return <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>;

  const last = model.states.length - 1;
  const go = (next: number) => {
    setIndex(next);
    setAnnounced(true);
  };
  // With nothing coloured there is nothing to name; with everything coloured the whole is named already.
  const part = index > 0 && index < last;
  const bar = { parts: last, coloured: index, hundred: true, whole: model.whole, colouredPercent: part ? state.percent : undefined, colouredValue: part ? state.value : undefined };
  return (
    <figure className="mkx-balance" data-testid="percent-bar-explorer" data-percent={state.percent}>
      <ShareBar {...bar} reserve lang={lang} label={describeShareBar(lang, bar)} />
      <Sentence text={translate(lang, "lesson.percentBarSentence", { percent: state.percent, whole: model.whole, value: state.value })} announced={announced} lang={lang} />
      <div className="mkx-balance__controls" role="group" aria-label={translate(lang, "lesson.percentBarControls")}>
        <Step text={translate(lang, "lesson.percentBarMore")} disabled={index === last} onClick={() => go(index + 1)} testid="percent-bar-more" />
        <Step text={translate(lang, "lesson.percentBarFewer")} disabled={index === 0} onClick={() => go(index - 1)} testid="percent-bar-fewer" />
      </div>
    </figure>
  );
}

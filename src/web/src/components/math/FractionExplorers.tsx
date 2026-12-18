// The lessons' fraction explorers (specs/016 FR-006). In the first the learner chooses the number of equal parts and
// colours them, and sees the same number on a line from 0 to 1. In the second every part of a fraction is cut into more
// pieces, while as much stays coloured. The service says what can be drawn and gives every equal fraction.
import { useEffect, useId, useState } from "react";
import { Button, Paragraph } from "@digdir/designsystemet-react";
import type { EqualFractionsExplorerDto, FractionExplorerDto, PracticeApi } from "../../api/types";
import { translate, type Lang } from "../../i18n";
import { FractionText, Stacked } from "./Fraction";
import { FractionBar, FractionLine, describeBar, describeFractionLine } from "./FractionFigures";

export function Failed({ lang, onRetry }: { lang: Lang; onRetry(): void }) {
  return (
    <div className="mkx-placeholder" role="alert" data-testid="visual-failed">
      <Paragraph>{translate(lang, "lesson.visualFailed")}</Paragraph>
      <Button variant="secondary" data-size="sm" className="mkx-target" onClick={onRetry}>
        {translate(lang, "lesson.retry")}
      </Button>
    </div>
  );
}

/** The sentence under the figure, announced once the learner has changed something. */
export function Sentence({ text, announced, lang }: { text: string; announced: boolean; lang: Lang }) {
  return (
    <figcaption>
      <Paragraph aria-live={announced ? "polite" : undefined} data-testid="fraction-sentence">
        <FractionText text={text} lang={lang} />
      </Paragraph>
    </figcaption>
  );
}

export function FractionExplorer({ parts: start, lang, api }: { parts: number; lang: Lang; api: PracticeApi }) {
  const [model, setModel] = useState<FractionExplorerDto | null>(null);
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const [parts, setParts] = useState(start);
  const [coloured, setColoured] = useState(1);
  const [announced, setAnnounced] = useState(false);
  const name = useId();

  useEffect(() => {
    let cancelled = false;
    setFailed(false);
    api
      .getFractionExplorer(start)
      .then((m) => {
        if (cancelled) return;
        setModel(m);
        setParts(m.parts);
      })
      .catch(() => !cancelled && setFailed(true));
    return () => {
      cancelled = true;
    };
  }, [api, start, attempt]);

  if (failed) return <Failed lang={lang} onRetry={() => setAttempt((n) => n + 1)} />;
  if (!model) return <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>;

  const x = `${coloured}/${parts}`;
  const sentence = coloured === 0 ? "lesson.fractionNone" : coloured === parts ? "lesson.fractionWhole" : "lesson.fractionSome";
  const colour = (next: number) => {
    setColoured(next);
    setAnnounced(true);
  };
  return (
    <figure className="mkx-balance" data-testid="fraction-explorer" data-fraction={x}>
      <FractionBar parts={parts} coloured={coloured} label={describeBar(lang, parts, coloured)} />
      <FractionLine parts={parts} point={coloured} x={x} label={describeFractionLine(lang, parts, coloured)} />
      <Sentence text={translate(lang, sentence, { coloured, parts, x })} announced={announced} lang={lang} />
      <div className="mkx-balance__controls" role="group" aria-label={translate(lang, "lesson.fractionColourControls")}>
        <Button variant="secondary" data-size="sm" className="mkx-target" disabled={coloured === parts} onClick={() => colour(coloured + 1)} data-testid="fraction-more">
          {translate(lang, "lesson.fractionMore")}
        </Button>
        <Button variant="secondary" data-size="sm" className="mkx-target" disabled={coloured === 0} onClick={() => colour(coloured - 1)} data-testid="fraction-fewer">
          {translate(lang, "lesson.fractionFewer")}
        </Button>
      </div>
      <fieldset className="mkx-explorer__choices">
        <legend>{translate(lang, "lesson.fractionParts")}</legend>
        {Array.from({ length: model.max - model.min + 1 }, (_, i) => model.min + i).map((n) => (
          <label key={n} className="mkx-explorer__choice mkx-target">
            <input
              type="radio"
              name={name}
              value={n}
              checked={n === parts}
              onChange={() => {
                setParts(n);
                colour(Math.min(coloured, n));
              }}
              data-testid={`fraction-parts-${n}`}
            />
            {n}
          </label>
        ))}
      </fieldset>
    </figure>
  );
}

export function EqualFractionsExplorer({ a, b, lang, api }: { a: number; b: number; lang: Lang; api: PracticeApi }) {
  const [model, setModel] = useState<EqualFractionsExplorerDto | null>(null);
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const [index, setIndex] = useState(0);
  const [announced, setAnnounced] = useState(false);

  useEffect(() => {
    let cancelled = false;
    setFailed(false);
    api
      .getEqualFractionsExplorer(a, b)
      .then((m) => !cancelled && setModel(m))
      .catch(() => !cancelled && setFailed(true));
    return () => {
      cancelled = true;
    };
  }, [api, a, b, attempt]);

  if (failed) return <Failed lang={lang} onRetry={() => setAttempt((n) => n + 1)} />;
  const state = model?.states[index];
  if (!model || !state) return <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>;

  const { pieces, numerator, denominator } = state;
  const cut = pieces > 1;
  const go = (next: number) => {
    setIndex(next);
    setAnnounced(true);
  };
  return (
    <figure className="mkx-balance" data-testid="equal-fractions-explorer" data-pieces={pieces}>
      <FractionBar parts={b} coloured={a} label={describeBar(lang, b, a)} />
      <FractionBar parts={denominator} coloured={numerator} label={describeBar(lang, denominator, numerator)} />
      <p className="mkx-expr mkx-balance__equation" aria-hidden="true" data-testid="fraction-equation">
        <math display="inline">
          <mrow>
            <Stacked top={a} bottom={b} />
            {cut ? (
              <>
                <mo>=</mo>
                <Stacked top={numerator} bottom={denominator} />
              </>
            ) : null}
          </mrow>
        </math>
      </p>
      <Sentence text={translate(lang, cut ? "lesson.equalCut" : "lesson.equalStart", { a, b, pieces, numerator, denominator })} announced={announced} lang={lang} />
      <div className="mkx-balance__controls" role="group" aria-label={translate(lang, "lesson.equalControls")}>
        <Button variant="secondary" data-size="sm" className="mkx-target" disabled={index === model.states.length - 1} onClick={() => go(index + 1)} data-testid="equal-more">
          {translate(lang, "lesson.equalMore")}
        </Button>
        <Button variant="secondary" data-size="sm" className="mkx-target" disabled={index === 0} onClick={() => go(index - 1)} data-testid="equal-fewer">
          {translate(lang, "lesson.equalFewer")}
        </Button>
      </div>
    </figure>
  );
}

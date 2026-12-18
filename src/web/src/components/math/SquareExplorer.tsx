// The lessons' square explorer (specs/019 FR-007): the learner makes a square on a grid one square larger or smaller,
// and sees its side, its area, and that the square root of the area is the side. The service gives every square with its
// area, so the app computes no mathematics.
import { useEffect, useState } from "react";
import { Button, Paragraph } from "@digdir/designsystemet-react";
import type { PracticeApi, SquareExplorerDto } from "../../api/types";
import { translate, type Lang } from "../../i18n";
import { Failed, Sentence } from "./FractionExplorers";
import { GridRectangle, describeGridRectangle } from "./ShapeFigures";

/** The largest square the explorer makes: PowerFigure.SideMax in the service. */
const FRAME = 10;

function Step({ text, disabled, onClick, testid }: { text: string; disabled: boolean; onClick(): void; testid: string }) {
  return (
    <Button variant="secondary" data-size="sm" className="mkx-target" disabled={disabled} onClick={onClick} data-testid={testid}>
      {text}
    </Button>
  );
}

export function SquareExplorer({ side: start, lang, api }: { side: number; lang: Lang; api: PracticeApi }) {
  const [model, setModel] = useState<SquareExplorerDto | null>(null);
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const [chosen, setChosen] = useState<number | null>(null);

  useEffect(() => {
    let cancelled = false;
    setFailed(false);
    api
      .getSquareExplorer(start)
      .then((m) => !cancelled && setModel(m))
      .catch(() => !cancelled && setFailed(true));
    return () => {
      cancelled = true;
    };
  }, [api, start, attempt]);

  if (failed) return <Failed lang={lang} onRetry={() => setAttempt((n) => n + 1)} />;
  if (!model) return <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>;

  const side = chosen ?? model.side;
  const find = (s: number) => model.states.find((state) => state.side === s);
  const state = find(side);
  if (!state) return <Failed lang={lang} onRetry={() => setAttempt((n) => n + 1)} />;
  return (
    <figure className="mkx-balance mkx-shape-explorer" data-testid="square-explorer" data-side={side}>
      <div className="mkx-shape-explorer__figure">
        <GridRectangle width={side} height={side} frame={FRAME} mark="rows" label={describeGridRectangle(lang, side, side, "rows")} />
      </div>
      <Sentence text={translate(lang, "lesson.squareSentence", { side, square: state.square })} announced={chosen !== null} lang={lang} />
      <div className="mkx-balance__controls" role="group" aria-label={translate(lang, "lesson.squareControls")}>
        <Step text={translate(lang, "lesson.squareLarger")} disabled={!find(side + 1)} onClick={() => setChosen(side + 1)} testid="square-larger" />
        <Step text={translate(lang, "lesson.squareSmaller")} disabled={!find(side - 1)} onClick={() => setChosen(side - 1)} testid="square-smaller" />
      </div>
    </figure>
  );
}

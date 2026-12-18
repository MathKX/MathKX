// The lessons' perimeter and area explorers (specs/018 FR-007): the learner makes a rectangle on a grid wider, narrower,
// taller, or lower, one square at a time, and sees its perimeter or its area. The times explorer (specs/020 FR-007) is the
// same grid read as rows of squares: a row more or fewer, or a square more or fewer in each row, and the product written
// both ways round. The service gives every rectangle with its perimeter and area, so the app computes no mathematics.
import { useEffect, useState } from "react";
import { Button, Paragraph } from "@digdir/designsystemet-react";
import type { PracticeApi, RectangleExplorerDto } from "../../api/types";
import { translate, type Lang } from "../../i18n";
import { Failed, Sentence } from "./FractionExplorers";
import { GridRectangle, describeGridRectangle } from "./ShapeFigures";

/** The largest rectangle the explorer makes, each way: RectangleFigure.GridMax in the service. */
const FRAME = 10;

function Step({ text, disabled, onClick, testid }: { text: string; disabled: boolean; onClick(): void; testid: string }) {
  return (
    <Button variant="secondary" data-size="sm" className="mkx-target" disabled={disabled} onClick={onClick} data-testid={testid}>
      {text}
    </Button>
  );
}

export function RectangleExplorer({
  measure,
  width: startWidth,
  height: startHeight,
  lang,
  api,
}: {
  measure: "perimeter" | "area" | "times";
  width: number;
  height: number;
  lang: Lang;
  api: PracticeApi;
}) {
  const [model, setModel] = useState<RectangleExplorerDto | null>(null);
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const [chosen, setChosen] = useState<{
    width: number;
    height: number;
  } | null>(null);

  useEffect(() => {
    let cancelled = false;
    setFailed(false);
    api
      .getRectangleExplorer(measure, startWidth, startHeight)
      .then((m) => !cancelled && setModel(m))
      .catch(() => !cancelled && setFailed(true));
    return () => {
      cancelled = true;
    };
  }, [api, measure, startWidth, startHeight, attempt]);

  if (failed) return <Failed lang={lang} onRetry={() => setAttempt((n) => n + 1)} />;
  if (!model) return <Paragraph>{translate(lang, "lesson.loading")}</Paragraph>;

  const { width, height } = chosen ?? model;
  const find = (w: number, h: number) => model.states.find((s) => s.width === w && s.height === h);
  const state = find(width, height);
  if (!state) return <Failed lang={lang} onRetry={() => setAttempt((n) => n + 1)} />;
  const go = (w: number, h: number) => setChosen({ width: w, height: h });
  const sentence =
    measure === "perimeter"
      ? translate(lang, "lesson.perimeterSentence", {
          width,
          height,
          perimeter: state.perimeter,
        })
      : measure === "area"
        ? translate(lang, "lesson.areaSentence", {
            width,
            height,
            area: state.area,
          })
        : translate(lang, "lesson.timesSentence", { rows: height, columns: width, product: state.area });
  // The times explorer names its controls by rows; the others by the rectangle's sides.
  const label = (side: "Controls" | "Wider" | "Narrower" | "Taller" | "Lower") =>
    translate(lang, measure === "times" ? `lesson.times${side}` : `lesson.rectangle${side}`);
  return (
    <figure className="mkx-balance mkx-shape-explorer" data-testid={`${measure}-explorer`} data-width={width} data-height={height}>
      <div className="mkx-shape-explorer__figure">
        <GridRectangle
          width={width}
          height={height}
          frame={FRAME}
          mark={measure === "perimeter" ? "all" : "rows"}
          label={describeGridRectangle(lang, width, height, measure === "perimeter" ? "all" : "rows")}
        />
      </div>
      <Sentence text={sentence} announced={chosen !== null} lang={lang} />
      <div className="mkx-balance__controls" role="group" aria-label={label("Controls")}>
        <Step text={label("Wider")} disabled={!find(width + 1, height)} onClick={() => go(width + 1, height)} testid="rectangle-wider" />
        <Step text={label("Narrower")} disabled={!find(width - 1, height)} onClick={() => go(width - 1, height)} testid="rectangle-narrower" />
        <Step text={label("Taller")} disabled={!find(width, height + 1)} onClick={() => go(width, height + 1)} testid="rectangle-taller" />
        <Step text={label("Lower")} disabled={!find(width, height - 1)} onClick={() => go(width, height - 1)} testid="rectangle-lower" />
      </div>
    </figure>
  );
}

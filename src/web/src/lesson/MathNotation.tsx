// Lesson mathematics as MathML Core from the pilot grammar (specs/003 contracts/lesson-renderer.md "Notation").
// No aria-label: assistive technology reads the MathML itself, in the page language.
import { useMemo, type ReactNode } from "react";
import { translate, type Lang } from "../i18n";
import { parseNotation, type NotationNode } from "./notation";

/** A minus after another operator, as in 3 − 5 = −2 or 5 + (−3), is a number's sign, set without space around it (specs/015). */
const isSign = (node: NotationNode, before: NotationNode | undefined) => node.t === "mo" && node.v === "−" && before?.t === "mo" && ![")", "]", "%"].includes(before.v);
const PREFIX = { form: "prefix" };
/** The Norwegian division sign needs as much space on both sides; as punctuation it would have more after it (specs/017). */
const DIVISION = { lspace: "0.2222em", rspace: "0.2222em" };

function render(node: NotationNode, lang: Lang, key?: number): ReactNode {
  switch (node.t) {
    case "row":
      return <mrow key={key}>{node.c.map((child, i) => (isSign(child, node.c[i - 1]) ? <mo key={i} {...PREFIX}>−</mo> : render(child, lang, i)))}</mrow>;
    case "mn":
      return <mn key={key}>{node.v}</mn>;
    case "mi":
      return <mi key={key}>{node.v}</mi>;
    case "mo":
      // 25 % in Norwegian and 25% in English, whatever the author wrote (specs/017 FR-009).
      if (node.v === "%") return <mtext key={key}>{translate(lang, "practice.percentSign")}</mtext>;
      if (node.v === ":") return <mo key={key} {...DIVISION}>:</mo>;
      return <mo key={key}>{node.v}</mo>;
    case "sup":
      return (
        <msup key={key}>
          {render(node.b, lang)}
          {render(node.e, lang)}
        </msup>
      );
    case "sub":
      return (
        <msub key={key}>
          {render(node.b, lang)}
          {render(node.e, lang)}
        </msub>
      );
    case "frac":
      return (
        <mfrac key={key}>
          {render(node.n, lang)}
          {render(node.d, lang)}
        </mfrac>
      );
    case "sqrt":
      return <msqrt key={key}>{render(node.e, lang)}</msqrt>;
    case "prime":
      return (
        <msup key={key}>
          {render(node.b, lang)}
          <mo>′</mo>
        </msup>
      );
  }
}

export function Notation({ source, display, lang }: { source: string; display: boolean; lang: Lang }) {
  const parsed = useMemo(() => parseNotation(source), [source]);
  if (!parsed.ok) {
    return (
      <span className="mkx-placeholder" role="note" data-testid="expression-failed">
        {translate(lang, "lesson.expressionFailed")} <code>{source}</code>
      </span>
    );
  }
  return (
    <math display={display ? "block" : "inline"} data-testid={display ? "math-display" : "math-inline"}>
      {render(parsed.tree, lang)}
    </math>
  );
}

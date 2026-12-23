// The notice before a lesson that shows this question's answer (specs/003 FR-012, contracts/detour.md "The gate").
// Plain information with a choice; the prompt is the question, never its result. Nothing of the lesson is loaded
// while it is shown.
import { useEffect, useId, useRef } from "react";
import { Button, Heading, Paragraph } from "@digdir/designsystemet-react";
import { translate, type Lang } from "../i18n";
import { FractionText } from "./math/Fraction";

export function LessonGate({
  prompt,
  spoken,
  hasHelp,
  lang,
  onOpen,
  onHelp,
  onCancel,
}: {
  /** The question, never its result; null for a picture, which has no short name. */
  prompt: string | null;
  /** The question in words, when a screen reader may not read the written one as meant (PR 168 review). */
  spoken?: string | undefined;
  hasHelp: boolean;
  lang: Lang;
  onOpen(): void;
  onHelp(): void;
  onCancel(): void;
}) {
  const headingId = useId();
  const headingRef = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    headingRef.current?.focus();
  }, []);
  return (
    <section className="mkx-panel-accent mkx-gate" aria-labelledby={headingId} data-testid="lesson-gate">
      <Heading level={2} data-size="sm" id={headingId} ref={headingRef} tabIndex={-1}>
        {prompt === null ? (
          translate(lang, "detour.noticeTitlePicture")
        ) : spoken === undefined ? (
          <FractionText text={translate(lang, "detour.noticeTitle", { prompt })} lang={lang} />
        ) : (
          <>
            <span aria-hidden="true">{translate(lang, "detour.noticeTitle", { prompt })}</span>
            <span className="mkx-visually-hidden">{translate(lang, "detour.noticeTitle", { prompt: spoken })}</span>
          </>
        )}
      </Heading>
      <Paragraph>{translate(lang, "detour.noticeBody")}</Paragraph>
      <div className="mkx-controls">
        <Button variant="primary" data-size="md" className="mkx-target" onClick={onOpen} data-testid="gate-open">
          {translate(lang, "detour.openAnyway")}
        </Button>
        {hasHelp ? (
          <Button variant="secondary" data-size="md" className="mkx-target" onClick={onHelp} data-testid="gate-help">
            {translate(lang, "detour.helpInstead")}
          </Button>
        ) : null}
        <Button variant="tertiary" data-size="md" className="mkx-target" onClick={onCancel} data-testid="gate-cancel">
          {translate(lang, "detour.cancel")}
        </Button>
      </div>
    </section>
  );
}

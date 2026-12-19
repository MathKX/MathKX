# Feature Specification: Sharing in a ratio

**Feature Branch**: `claude/topic-24`
**Created**: 2026-12-19
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 118, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places sharing in a ratio in years 6 to 8; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-19, so this ships as a draft before the educator review.

One new skill, `numbers.ratio`, after `numbers.multiplication-tables` and `numbers.division`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Sharing in a ratio (Priority: P1)

A learner is told that Ada and Ben share an amount in a ratio and asked what Ada gets. They add the numbers of the ratio to find how many equal parts there are, divide the amount by that to find one part, and multiply by Ada's number of parts: 30 kr in the ratio $2 : 3$ is 5 parts of $30 : 5 = 6$ kr, so Ada gets $2 \cdot 6 = 12$ kr.

**Acceptance Scenarios**:

1. **Given** the lesson "Dele i et forhold" / "Sharing in a ratio", **Then** it explains what a ratio means, works 30 kr in the ratio $2 : 3$ and 20 kr in the ratio $3 : 1$, each with its strip, shows how to check by adding both shares, and says why halving the amount or giving one part is wrong.
2. **Given** 30 kr in the ratio $2 : 3$:
   - **When** the learner answers 12, or 12 kr, **Then** the answer is correct.
   - **When** the learner answers 18, **Then** the feedback names Ben's share.
   - **When** the learner answers 6, **Then** the feedback names one part.
   - **When** the learner answers 15, **Then** the feedback names half the amount.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws a strip of equal parts, Ada's tinted and Ben's plain, with the amount over it, then writes the size of one part in every part, and only on its last step marks Ada's share. When Ada has one part, that part is her share, so the part and the share come together on one last step.

### Edge Cases

- The two numbers of the ratio are different whole numbers from 1 to 7 with no common factor, so the ratio is in its simplest form and Ada and Ben never get the same; one part is a whole number of kroner from 1 to 50.
- Half the amount is never the answer, because the shares differ, and never one part, because there are at least 3 parts.
- When Ada has one part, one part is the answer. A correct answer is judged first.
- The question is said with "til" / "to" for the colon of the ratio and written with the colon.
- The answer field says "Svar i kr" / "Answer in kr", and the answer is a whole number, which may be followed by kr, kr., or kroner but not by another unit.
- The English lesson and help write a division with ÷, the Norwegian with :.

## Requirements

- **FR-001**: The content contract MUST register the question form `ratio-share`, $c$ kr shared in the ratio $a : b$ and Ada's share asked for, with generator `ratio-share@1`, validator `ratio-share-answer@1`, and codes `ratio.other` (Ben's share), `ratio.part` (one part), `ratio.half` (half the amount), and `ratio.generic`. The generator takes `first` ($a$), `second` ($b$), and `part`, one part in kroner, enumerated in that order, and gives $c = (a + b) \cdot$ `part`. A correct answer gets `ratio.correct`.
- **FR-002**: $a$ and $b$ MUST be different, from 1 to 7, with no common factor, and $c : (a + b)$ a whole number from 1 to 50. A fixed question and a lesson's visual both give $a$, $b$, and $c$.
- **FR-003**: The representation `ratio-bar` MUST draw a strip of $a + b$ equal parts from `first`, `second`, and `whole`; then write each part's size, `part`; then, on the last step only, Ada's share, `x`. When $a$ is 1, `part` and `x` come on one last step. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the strip, the part, and, on the last step, the share.
- **FR-004**: The visual component MUST be `ratio-share`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same question, or writes one part with its result, as $30 : 5 = 6$, $\frac{30}{5} = 6$, or $30 : (2 + 3) = 6$, and then Ada's share with its result, as $2 \cdot 6 = 12$. When $a$ is 1, one part written with its result is enough.
- **FR-006**: `numbers.ratio` MUST come after `numbers.multiplication-tables` and `numbers.division` and have three rungs: ratios of numbers up to 3 with up to 10 kr a part, up to 5 with up to 20 kr a part, and up to 7 with 5 to 50 kr a part.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only two people, Ada and Ben, kroner, and Ada's share. Ben's share, three-way ratios, finding the amount from one share, and ratios not in their simplest form are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

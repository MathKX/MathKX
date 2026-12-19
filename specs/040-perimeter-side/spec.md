# Feature Specification: A side from the perimeter

**Feature Branch**: `claude/topic-26`
**Created**: 2026-12-19
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 120, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places a side from the perimeter in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-19, so this ships as a draft before the educator review.

One new skill, `geometry.perimeter-side`, after `geometry.perimeter` and `numbers.division`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The other side of a rectangle (Priority: P1)

A learner is told a rectangle's perimeter and one of its sides, and asked how long the other side is. They halve the perimeter, which is one side of each length, and take away the side they know: a perimeter of 30 cm with a side of 6 cm gives $30 : 2 = 15$ and $15 - 6 = 9$ cm.

**Acceptance Scenarios**:

1. **Given** the lesson "Finn en side fra omkretsen" / "A side from the perimeter", **Then** it says a rectangle has two pairs of equal sides, works 30 cm with 6 cm and 24 cm with 8 cm, each with its sketch, checks the answer by adding the four sides, and says why the perimeter less one side, or half the perimeter, is not the answer.
2. **Given** a perimeter of 30 cm and a side of 6 cm:
   - **When** the learner answers 9, or 9 cm, **Then** the answer is correct.
   - **When** the learner answers 24, **Then** the feedback names the perimeter less one side.
   - **When** the learner answers 18, **Then** the feedback names the two other sides together.
   - **When** the learner answers 15, **Then** the feedback names half the perimeter.
   - **When** the learner answers 6, **Then** the feedback names the side given.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws a sketch of the rectangle, not to scale, with the perimeter and the side given on two opposite sides and "?" on the other two; then marks one side of each length as half the perimeter; and only on its last step names the other side.

### Edge Cases

- Both sides are whole centimetres from 1 to 25, and they differ: a square would make the answer the side given.
- The perimeter less both sides given can equal the side given (as 18 cm with 6 cm); a slip is named by the first code it matches, in the order of FR-001.
- The sketch has the same shape for every question, so it never shows which side is longer.
- The answer field says "Svar i cm" / "Answer in cm", and the answer is a whole number, which may be followed by cm.
- The English lesson and help write a division with ÷, the Norwegian with :.

## Requirements

- **FR-001**: The content contract MUST register the question form `perimeter-side`, a rectangle with a perimeter of $a$ cm and one side of $b$ cm whose other side is asked for, with generator `perimeter-side@1`, validator `perimeter-side-answer@1`, and codes, in this order, `side.oneSide` ($a - b$), `side.notHalved` ($a - 2b$), `side.half` ($a : 2$), `side.given` ($b$), and `side.generic`. The generator takes `side` ($b$) and `other` (the answer), enumerated in that order, and gives $a = 2 \cdot (\text{side} + \text{other})$. A correct answer gets `side.correct`.
- **FR-002**: $b$ and $a : 2 - b$ MUST be whole numbers from 1 to 25 that differ, and $a$ MUST be even. A fixed question and a lesson's visual both give $a$ and $b$.
- **FR-003**: The representation `perimeter-side-figure` MUST draw a sketch from `perimeter` and `side`; then give half the perimeter, `half`; then, on the last step only, the other side, `x`. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the sketch, the half, and, on the last step, the other side.
- **FR-004**: The visual component MUST be `perimeter-side`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same question, or writes half the perimeter with its result, as $30 : 2 = 15$, and then the other side with its result, as $15 - 6 = 9$, or writes the perimeter less both sides given, halved, with its result, as $(30 - 2 \cdot 6) : 2 = 9$.
- **FR-006**: `geometry.perimeter-side` MUST come after `geometry.perimeter` and `numbers.division` and have three rungs: sides from 1 to 6 cm, from 2 to 12 cm, and from 5 to 25 cm.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only rectangles, and only the perimeter. A side from the area, and other shapes, are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

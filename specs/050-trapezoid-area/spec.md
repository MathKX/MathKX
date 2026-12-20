# Feature Specification: The area of a trapezoid

**Feature Branch**: `claude/topic-36`
**Created**: 2026-12-20
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 131, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the area of a trapezoid in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-20, so this ships as a draft before the educator review.

One new skill, `geometry.trapezoid-area`, after `geometry.parallelogram-area` and `numbers.division`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The area of a trapezoid (Priority: P1)

A learner finds the area of a trapezoid from its two parallel sides and its height in centimetres. A copy turned upside down and put against its right side makes a parallelogram whose base is the two parallel sides added and whose height is the trapezoid's; the trapezoid is half of it. Parallel sides of 6 cm and 2 cm and a height of 4 cm give a parallelogram of $8 \cdot 4 = 32$ cm², and the trapezoid is $32 : 2 = 16$ cm².

**Acceptance Scenarios**:

1. **Given** the lesson "Arealet av et trapes" / "The area of a trapezoid", **Then** it names the parallel sides and the height, shows why two trapezoids make a parallelogram, works the trapezoids 6, 2, 4 and 7, 3, 4, each with its figure, and warns against forgetting to halve, using only one parallel side, or multiplying by a slanted side.
2. **Given** a trapezoid with parallel sides of 6 cm and 2 cm and a height of 4 cm:
   - **When** the learner answers 16, or 16 cm², **Then** the answer is correct.
   - **When** the learner answers 32, **Then** the feedback names the whole parallelogram, two trapezoids.
   - **When** the learner answers 24 or 8, **Then** the feedback names one parallel side times the height.
   - **When** the learner answers 4, **Then** the feedback names the parallel sides' mean without the height.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws the trapezoid on a centimetre grid with its height dashed, then puts a copy upside down beside it, shaded and dashed, and adds the parallel sides, then gives the parallelogram's area, and only on its last step halves it and names the area.

### Edge Cases

- The bottom is a whole number from 3 to 12 cm, the top from 1 cm and shorter than the bottom, and the height from 2 to 10 cm, with $(a + b) \cdot c$ even, so the area is a whole number of square centimetres; an odd area, as 12, 5, 6 with 51 cm², is allowed.
- The top starts half the difference of the parallel sides in, rounded down, and at least 1 cm in, so the dashed height never lies on the left side; when the difference is 1, the right side stands upright. The service gives where it starts in the help; the question's own figure places it the same way.
- The help before its last step shows the bottom, the top, the height, where the top starts, the two sides added, and the parallelogram's area, twice the answer. A question whose area is the bottom, the top, the height, the two sides added, or where the top starts is never asked, as 4, 2, 2 with 6 cm², so no step before the last names the answer.
- The parallel sides' mean is named only when the two sides added are even. The codes are judged in order: correct, the whole parallelogram, one side times the height, the mean.
- The answer field says "Svar i cm²" / "Answer in cm²", and the answer is a whole number, which may be followed by cm², cm2, or cm^2 but not by cm³.

## Requirements

- **FR-001**: The content contract MUST register the question form `trapezoid-area`, a trapezoid with parallel sides $a$ cm and $b$ cm and height $c$ cm, with generator `trapezoid-area@1`, validator `trapezoid-area-answer@1`, and codes `trap.whole` (the whole parallelogram, not halved), `trap.side` (one parallel side times the height), `trap.height` (the parallel sides' mean, without the height), and `trap.generic`. The generator takes `bottom`, `top`, and `height`, enumerated in that order. A correct answer gets `trap.correct`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give $a$, $b$, and $c$.
- **FR-003**: The representation `trapezoid-double` MUST draw the trapezoid on a centimetre grid with its sides and height labelled and its height dashed, from `bottom`, `top`, `height`, and `shift`, where its top starts; then put a copy upside down beside it, `mark` "copy", with the two sides added, `sum`; then give the parallelogram's area, `whole`; then, on the last step only, give the answer `x`. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the trapezoid, the copy and the parallelogram it makes, the parallelogram's area, and, on the last step, the trapezoid's area.
- **FR-004**: The visual component MUST be `trapezoid-area`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of a trapezoid with the same sides and height, or writes the calculation with its result: the sides added times the height halved, as $(6 + 2) \cdot 4 : 2 = 16$, with the sides either way round and the height on either side, also as a fraction, with the height on either side; the sides' mean times the height, as $(6 + 2) : 2 \cdot 4 = 16$; or the parallelogram halved, as $32 : 2 = 16$.
- **FR-006**: `geometry.trapezoid-area` MUST come after `geometry.parallelogram-area` and `numbers.division` and have three rungs: a bottom from 3 to 6 cm with a height up to 6 cm, a bottom from 4 to 10 cm with a height up to 8 cm, and a bottom from 6 to 12 cm with a height from 4 to 10 cm.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only trapezoids standing on their longer parallel side with the top above it, in centimetres. Trapezoids whose top reaches past the bottom, finding a missing side or height, and other units are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

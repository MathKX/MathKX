# Feature Specification: The diameter from the circumference

**Feature Branch**: `claude/topic-64`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: go on at least to topic 70.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 8 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `geometry.circle-diameter`, after `geometry.circle-circumference` and `numbers.dividing-decimals`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Divide the circumference by π (Priority: P1)

A learner finds the diameter or the radius of a circle from its circumference, with 3.14 for π.

**Acceptance Scenarios**:

1. **Given** the lesson "The diameter from the circumference", **Then** it starts from a tree trunk with a tape measure around it; divides a circumference by 3.14 and checks the answer by multiplying back; halves the diameter when the radius is wanted; estimates by dividing by 3; and names the usual slips.
2. **Given** a circumference of 31.4 cm and the diameter asked for:
   - **When** the learner answers 10, with or without cm, **Then** the answer is correct.
   - **When** the learner answers 5, 98.596, 10.47, or 28.26, **Then** the feedback says that the diameter and the radius are mixed up, or that the learner multiplied, divided by 3, or subtracted.
   - **When** the learner answers 100, **Then** the feedback says that the decimal point is in the wrong place.
   - **When** the learner answers 9.99, **Then** the feedback says that the answer is very close, and to use exactly 3.14.
3. **Given** a question, **When** the learner asks for help, **Then** the help shows the circle with its circumference straightened to a line; that the diameter fits 3.14 times along it; and the diameter, and for a radius half of it. It gives the answer only on its last step.

### Edge Cases

- The diameter is a whole number from 3 to 30 cm, and an even one from 6 when the radius is asked for, so every answer is whole.
- The families: a diameter up to 12 cm (10 questions), a diameter from 13 to 30 cm (18), and a radius from 3 to 15 cm (13).
- The codes are judged in order, by value: correct, other, multiplied, three (the circumference divided by 3, rounded or cut off after one decimal or more), subtracted, point, near, and generic.
- The question's figure always has the same size, so the diameter cannot be read from it. It draws the length asked for with a question mark.

## Requirements

- **FR-001**: The content contract MUST register the question form `circle-diameter`, with generator `circle-diameter@1`, validator `circle-diameter-answer@1`, and codes `cdiam.other`, `cdiam.multiplied`, `cdiam.three`, `cdiam.subtracted`, `cdiam.point`, `cdiam.near`, and `cdiam.generic`. A correct answer gets `cdiam.correct`. The answer is a decimal, read with or without cm. The generator takes `diameter`, the circle's own, and `asked` (`b`), 1 for the diameter and 2 for the radius; the question gives the circumference in hundredths, `a`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `circle-measure` MUST show the circumference, `around`; then the `times` the diameter fits; then the `diameter`; and the `radius` when it is asked for. The answer, `x`, MUST be on the last step only. The app MUST describe the figure in words, also which length is asked for.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the circumference divided by 3.14 or π equal to the diameter, or by 6.28 equal to the radius, or any way of writing 3.14 times the diameter equal to the circumference that specs/076 counts; or has a visual of the same circle, from its diameter or from its circumference. This topic's visual MUST also count for the circumference of the same circle, and for halving the diameter when it does that.
- **FR-005**: The visual component MUST be `circle-diameter`, with `a` and `b`, stepping through one question. `geometry.circle-diameter` MUST come after `geometry.circle-circumference` and `numbers.dividing-decimals`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-006.

## Assumptions

- The radius found from an area, and circumferences that give a diameter with decimals, are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

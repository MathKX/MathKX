# Feature Specification: Angles in polygons

**Feature Branch**: `claude/topic-88`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: go on through the day with more topics.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 8 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `geometry.polygon-angles`, after angles and multiplying and dividing larger numbers, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Split it into triangles (Priority: P1)

A learner finds the angles of a polygon from the triangles that lines from one corner make.

**Acceptance Scenarios**:

1. **Given** the lesson "Angles in polygons", **Then** it says what a polygon is; splits a pentagon into triangles and finds its angles together; finds each angle of a regular hexagon and the last angle of a quadrilateral; and names the usual slips.
2. **Given** a polygon with 5 sides, and all its angles together asked for:
   - **When** the learner answers 540, with or without a degree sign, **Then** the answer is correct.
   - **When** the learner answers 3, **Then** the feedback says that this is the number of triangles.
   - **When** the learner answers 360, **Then** the feedback says that this is so for a quadrilateral.
   - **When** the learner answers 900, **Then** the feedback says that there are two fewer triangles than sides.
   - **When** the learner answers 720, **Then** the feedback says that this is one triangle too many or too few.
3. **Given** a polygon with 6 equal sides and angles, **When** the learner answers 720 or 60, **Then** the feedback says that this is all the angles together, or 360° shared by 6.
4. **Given** a quadrilateral where three angles make 290° together, **When** the learner answers 290 or 90, **Then** the feedback says that these are the angles known, or the size if all were equal.
5. **Given** a question, **When** the learner asks for help, **Then** the help splits the polygon into triangles, finds what all the angles make, and gives the answer only on its last step.

### Edge Cases

- All the angles together: 4 to 12 sides (9 questions). Each of equal angles: 5, 6, 8, 9, 10, or 12 sides, where the angle is a whole number of degrees (6). The last angle: 4 to 8 sides, and a last angle from 40° to 170° in fives that is not the mean of them all (132).
- The codes are judged by value: correct, triangles, sum, known, outside, turn, all, count, even, and generic. Where two fit, the first is given.

## Requirements

- **FR-001**: The content contract MUST register the question form `polygon-angles`, with generator `polygon-angles@1`, validator `polygon-angles-answer@1`, and codes `polygon.triangles`, `polygon.sum`, `polygon.known`, `polygon.outside`, `polygon.turn`, `polygon.all`, `polygon.count`, `polygon.even`, and `polygon.generic`. A correct answer gets `polygon.correct`. The generator takes `sides` (`a`) and `known` (`b`).
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, the number of sides, and `b`: 0 for all the angles together, 1 for each of equal ones, or else what all the angles but the last make.
- **FR-003**: The representation `polygon-fan` MUST give the number of `sides` and of `triangles`; then what all the angles make, `altogether`, where that is not the answer; and on the last step only, the answer, `x`. The app MUST describe the polygon in words, and draw it with even corners only where all the angles are equal, and otherwise with angles that clearly differ, though not to scale.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the last calculation with its result, also with the number of triangles worked out in it or with each known angle on its own, or both (the notation of a lesson has no degree sign); or when a visual shows it. This topic's visual MUST also count as showing its calculations in the topics that ask them.
- **FR-005**: The visual component MUST be `polygon-angles`, with `a` and `b`, stepping through one question. `geometry.polygon-angles` MUST come after `geometry.angles`, `numbers.multiplying-two-digit-numbers`, and `numbers.dividing-larger-numbers`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Finding the number of sides from the angles, the angles outside a polygon, and angles worked out with letters are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

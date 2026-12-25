# Feature Specification: Similar triangles

**Feature Branch**: `claude/topic-85`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: go on through the day with more topics.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 9 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `geometry.similar-triangles`, after ratio, multiplying two-digit numbers and decimals, and division, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The same number of times (Priority: P1)

A learner finds an unknown side of one of two similar triangles from a pair of sides that match.

**Acceptance Scenarios**:

1. **Given** the lesson "Similar triangles", **Then** it says what similar means, for the angles and for the sides; finds a side of the larger triangle, of the smaller one, and of one that is one and a half times as large; and names the usual slips.
2. **Given** a triangle with sides of 4 cm and 6 cm, and a similar one where 12 cm matches 4 cm:
   - **When** the learner answers 18, with or without cm, **Then** the answer is correct.
   - **When** the learner answers 14, **Then** the feedback says that it is the number of times that is the same, not the difference.
   - **When** the learner answers 3, **Then** the feedback says that this is how many times as long the sides are, and what to use it for.
   - **When** the learner answers 2, **Then** the feedback says that the learner worked the opposite way.
   - **When** the learner answers 4, 6, or 12, **Then** the feedback says that this side is given.
   - **When** the learner answers 72, **Then** the feedback says that two sides were multiplied by each other.
3. **Given** a question, **When** the learner asks for help, **Then** the help marks the two sides that match, finds how many times as long the one is, and gives the side asked for only on its last step.

### Edge Cases

- The smaller triangle has two different sides from 2 to 20 cm, and no side is over 60 cm. The second triangle is 1.5, 2, 3, 4, or 5 times as large as the first, or the first is 2, 3, 4, or 5 times as large as the second.
- The answer is neither a given side nor the number of times. The two given sides that do not match are different, or "the side that matches 4 cm" could be said of both.
- The families: a second triangle that is 2, 3, 4, or 5 times as large (418 questions); one that is smaller (380); and one that is 1.5 times as large (84).
- The codes are judged by value: correct, added, factor, direction, given, product, and generic. Where two fit, the first is given.

## Requirements

- **FR-001**: The content contract MUST register the question form `similar-triangles`, with generator `similar-triangles@1`, validator `similar-triangles-answer@1`, and codes `similar.added`, `similar.factor`, `similar.direction`, `similar.given`, `similar.product`, and `similar.generic`. A correct answer gets `similar.correct`. The generator takes `side` and `other`, two sides of the smaller triangle, and `change`, how many tenths as large the second is, or below 0 how many tenths as large the first is.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`: two sides of the first triangle, and the side of the second that matches `a`.
- **FR-003**: The representation `similar-pair` MUST give the sides `a`, `b`, and `c`; then the number of times, `times`; and on the last step only, the side asked for, `x`. The app MUST describe the triangles in words, and say which side is asked for until it is found. They are not to scale.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the last calculation with its result, or the two ratios as equal; or when a visual shows the same triangles or the last calculation. This topic's visual MUST also count as showing its two calculations, where the number of times is whole; where it is 1.5, it MUST count in this topic.
- **FR-005**: The visual component MUST be `similar-triangles`, with `a`, `b`, and `c`, stepping through one question. `geometry.similar-triangles` MUST come after `numbers.ratio`, `numbers.multiplying-two-digit-numbers`, `numbers.division`, and `numbers.multiplying-decimals`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Showing that two triangles are similar, similar triangles inside one another, a triangle that is one and a half times smaller, areas, and other similar figures are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

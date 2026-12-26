# Feature Specification: The volume of a pyramid

**Feature Branch**: `claude/topic-92`
**Created**: 2026-12-26
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-26: go on with topic 92.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 8 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `geometry.pyramid-volume`, after the volume of a box and division, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – A third of the box (Priority: P1)

A learner finds the volume of a pyramid from the length and width of its base and its height.

**Acceptance Scenarios**:

1. **Given** the lesson "The volume of a pyramid", **Then** it says what the base and the height are; compares the pyramid with a box of the same base and height; finds the volume of one on a rectangle and one on a square; shows that 3 can be divided out first; and names the usual slips.
2. **Given** a pyramid 9 cm high on a rectangle of 6 cm by 4 cm:
   - **When** the learner answers 72, with or without cm³, **Then** the answer is correct.
   - **When** the learner answers 216, **Then** the feedback says that this is the volume of the box.
   - **When** the learner answers 108, **Then** the feedback says that the learner divided by 2, as for a triangle.
   - **When** the learner answers 24, **Then** the feedback says that this is the area of the base.
   - **When** the learner answers 19, **Then** the feedback says that this is the sum of the three lengths.
3. **Given** a question, **When** the learner asks for help, **Then** the help marks the base and finds its area, draws the box around the pyramid and finds its volume, and gives the volume of the pyramid only on its last step.

### Edge Cases

- The base is a rectangle from 2 to 10 cm long and wide, no wider than it is long, and the height is from 4 to 12 cm. The volume is a whole number and not the sum of the three lengths. A height of 3 cm would make the area of the base the answer.
- The families: a square base and a height that 3 divides (26 questions); a longer base and such a height (108); and any other height, where 3 divides the area of the base (143).
- The codes are judged by value: correct, box, half, base, added, and generic. Where two fit, the first is given.
- The drawing is only roughly in proportion, so that a narrow base and a low pyramid can still be read.

## Requirements

- **FR-001**: The content contract MUST register the question form `pyramid-volume`, with generator `pyramid-volume@1`, validator `pyramid-volume-answer@1`, and codes `pyramid.box`, `pyramid.half`, `pyramid.base`, `pyramid.added`, and `pyramid.generic`. A correct answer gets `pyramid.correct`. The generator takes `kind`, `length`, `width`, and `height`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give the length `a` and the width `b` of the base, and the height `c`.
- **FR-003**: The representation `pyramid-box` MUST give the area of the base, `base`; then the volume of the box with the same base and height, `box`; and on the last step only, the answer, `x`. The app MUST describe the pyramid in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the calculation with its result, in any order and with any of it worked out before; or when a visual writes the last calculation. This topic's visual MUST also count as showing its box, and its products and its division, in the topics that ask them.
- **FR-005**: The visual component MUST be `pyramid-volume`, with `a`, `b`, and `c`, stepping through one question. `geometry.pyramid-volume` MUST come after `geometry.cuboid-volume` and `numbers.division`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Finding the height or a side from the volume, volumes that are not whole, pyramids on other shapes, cones, and the surface of a pyramid are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

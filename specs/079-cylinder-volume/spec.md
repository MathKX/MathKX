# Feature Specification: The volume of a cylinder

**Feature Branch**: `claude/topic-65`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: go on at least to topic 70.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 8 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `geometry.cylinder-volume`, after `geometry.circle-area` and `geometry.cuboid-volume`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The bottom times the height (Priority: P1)

A learner finds the volume of a cylinder from its radius or diameter and its height, with 3.14 for π, and sees why the area of the bottom is multiplied by the height.

**Acceptance Scenarios**:

1. **Given** the lesson "The volume of a cylinder", **Then** it fills a tin with layers 1 cm high, each with as many cubic centimetres as the bottom has square centimetres; works from a radius and from a diameter; compares a volume with a litre; and names the usual slips.
2. **Given** a cylinder with a radius of 4 cm and a height of 5 cm:
   - **When** the learner answers 251.2, with or without cm³, **Then** the answer is correct.
   - **When** the learner answers 125.6, 62.8, 1004.8, 50.24, or 55.24, **Then** the feedback says that this is the area of the curved side, that the radius was used once, that the diameter was used as the radius, that this is the area of the bottom, or that the height was added.
   - **When** the learner answers 80 or 240, **Then** the feedback says that 3.14 is missing, or that 3 was used for π.
   - **When** the learner answers 25.12, **Then** the feedback says that the decimal point is in the wrong place.
   - **When** the learner answers 251 or 251.33, **Then** the feedback says that the answer is very close, and to use exactly 3.14 without rounding.
3. **Given** a question, **When** the learner asks for help, **Then** the help shows the cylinder; finds the radius, when the diameter is given; finds the area of the bottom and marks the lowest layer; and gives the volume only on its last step.

### Edge Cases

- The radius is a whole number from 3 to 9 cm, a diameter an even one from 6 to 18 cm, and the height a whole number from 2 to 20 cm.
- A height that is the radius, half of it, or 10 cm is never asked: the area of the bottom is then 3.14 times the radius times the height, the area of the curved side, or has the volume's own digits, and the feedback could not tell which slip was made.
- The families: a radius up to 5 cm with a height up to 9 cm (20 questions), a radius from 6 to 9 cm with a height from 4 to 20 cm (59), and a diameter with a height up to 15 cm (81).
- The codes are judged in order, by value: correct, side, once, diameter, base, pi, three, added, point, near, and generic. No slip in any question asked has the value of another.

## Requirements

- **FR-001**: The content contract MUST register the question form `cylinder-volume`, with generator `cylinder-volume@1`, validator `cylinder-volume-answer@1`, and codes `cyl.side`, `cyl.once`, `cyl.diameter`, `cyl.base`, `cyl.pi`, `cyl.three`, `cyl.added`, `cyl.point`, `cyl.near`, and `cyl.generic`. A correct answer gets `cyl.correct`. The answer is a decimal, exactly 3.14 times the radius times the radius times the height, read with or without cm³. The generator takes `length` (`a`), `height` (`b`), and `given` (`c`), 1 for a diameter and 2 for a radius.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`.
- **FR-003**: The representation `cylinder-base` MUST show the cylinder with its `height` and its `radius`, or its `diameter` and on the next step its `radius`; then the area of the bottom, `bottom`; and on the last step only, the volume `x`. The app MUST describe the figure in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes 3.14 or π times the radius times the radius times the height, or numbers that multiply to it, equal to the volume, or the volume divided by one of two such numbers equal to the other; or has a visual of the same cylinder, or of a circle with the same product. This topic's visual MUST also count for the area of its bottom, for a circle with the same product, and for halving the diameter.
- **FR-005**: The visual component MUST be `cylinder-volume`, with `a`, `b`, and `c`, stepping through one question. `geometry.cylinder-volume` MUST come after `geometry.circle-area` and `geometry.cuboid-volume`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- The height or the radius found from a volume, the surface area of a cylinder, and answers in litres are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

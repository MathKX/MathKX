# Feature Specification: The area of a circle

**Feature Branch**: `claude/topic-63`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: go on at least to topic 70.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 8 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `geometry.circle-area`, after `geometry.circle-circumference` and `numbers.powers`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – π times the radius times the radius (Priority: P1)

A learner finds the area of a circle from its radius or its diameter, with 3.14 for π, and sees why the formula holds.

**Acceptance Scenarios**:

1. **Given** the lesson "The area of a circle", **Then** it cuts a circle into pieces and lays them side by side, almost a rectangle as high as the radius and as long as half the circumference; works from a radius and from a diameter; checks an answer against 3 times the radius times the radius; sets the area and the circumference side by side; and names the usual slips.
2. **Given** a circle with a radius of 3 cm:
   - **When** the learner answers 28.26, with or without cm², **Then** the answer is correct.
   - **When** the learner answers 18.84, 9.42, or 113.04, **Then** the feedback says that this is the circumference, that the radius was used once, or that the diameter was used as the radius.
   - **When** the learner answers 9 or 27, **Then** the feedback says that 3.14 is missing, or that 3 was used for π.
   - **When** the learner answers 282.6, **Then** the feedback says that the decimal point is in the wrong place.
   - **When** the learner answers 28 or 28.27, **Then** the feedback says that the answer is very close, and to use exactly 3.14 without rounding.
3. **Given** a question, **When** the learner asks for help, **Then** the help shows the circle with the length given; finds the radius, when the diameter is given; lays the pieces side by side with the length and the height of the rectangle; and gives the area only on its last step.

### Edge Cases

- A radius is a whole number of centimetres from 3 to 19, and a diameter an even one from 6 to 30, so that every radius is whole.
- A radius of 10 cm is never asked, given or found: 3.14 · 10 = 31.4 and 3.14 · 10 · 10 = 314 have the same digits. Nor is one of 2 cm, whose area and circumference have the same number.
- The families: a radius up to 9 cm (7 questions), a radius from 11 to 19 cm (9), and a diameter (12).
- The codes are judged in order, by value: correct, circumference, once, diameter, pi, three, point, near, and generic. No slip in any question asked has the value of another.
- The rectangle is only almost one, however thin the pieces are; the help and the lesson say so.

## Requirements

- **FR-001**: The content contract MUST register the question form `circle-area`, with generator `circle-area@1`, validator `circle-area-answer@1`, and codes `carea.circumference`, `carea.once`, `carea.diameter`, `carea.pi`, `carea.three`, `carea.point`, `carea.near`, and `carea.generic`. A correct answer gets `carea.correct`. The answer is a decimal, exactly 3.14 times the radius times the radius. The generator takes `length` (`a`) and `given` (`b`), 1 for a diameter and 2 for a radius.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `circle-sectors` MUST show the circle with its `radius`, or its `diameter` and on the next step its `radius`; then its pieces side by side, with `half` the circumference; and on the last step only, the area `x`. The app MUST describe the figure in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes 3.14 or π times the radius times the radius, or times numbers that multiply to it, equal to the area, or the area divided by one of two such numbers equal to the other; or has a visual of a circle with the same radius, or one of a circumference that is the same product. This topic's visual MUST also count for the circumference 3.14 times the radius, for a circumference equal to its area, and for halving the diameter.
- **FR-005**: The visual component MUST be `circle-area`, with `a` and `b`, stepping through one question. `geometry.circle-area` MUST come after `geometry.circle-circumference` and `numbers.powers`, and have three rungs, the families above.
- **FR-006**: A decimal answer MUST be read with its unit after it, for this topic in cm² and for the circumference of a circle in cm.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- The radius found from an area, half circles and other parts of a circle, and answers written with π are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

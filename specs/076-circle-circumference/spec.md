# Feature Specification: The circumference of a circle

**Feature Branch**: `claude/topic-62`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 158, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 8 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `geometry.circle-circumference`, after `geometry.perimeter` and `numbers.multiplying-decimals`, with one lesson, three exercise families, and one self-check. It is the first topic with circles and with π.

## User Scenarios & Testing

### User Story 1 – π times the diameter (Priority: P1)

A learner finds the circumference of a circle from its diameter or its radius, with 3.14 for π, and sees that the diameter fits a little more than three times along it.

**Acceptance Scenarios**:

1. **Given** the lesson "The circumference of a circle", **Then** it says what the diameter and the radius are; straightens a circumference and lays the diameter along it; names π, whose decimals never end; works from a diameter and from a radius; checks an answer against three diameters; and names the usual slips.
2. **Given** a circle with a diameter of 5 cm:
   - **When** the learner answers 15.7, **Then** the answer is correct.
   - **When** the learner answers 7.85, 31.4, or 19.625, **Then** the feedback says that the radius was used, that the diameter was doubled, or that this is the area.
   - **When** the learner answers 15 or 8.14, **Then** the feedback says that 3 was used for π, or that 3.14 was added.
   - **When** the learner answers 157, **Then** the feedback says that the decimal point is in the wrong place.
   - **When** the learner answers 16 or 15.71, **Then** the feedback says that the answer is very close, and to use exactly 3.14 without rounding.
3. **Given** a question, **When** the learner asks for help, **Then** the help shows the circle with the length given; finds the diameter, when the radius is given; straightens the circumference, with three diameters along it; and gives the circumference only on its last step.

### Edge Cases

- The length is a whole number of centimetres: a diameter from 3 to 30, or a radius from 3 to 15.
- A diameter of 4 cm is never asked, as the area then has the same number as the circumference, and one of 8 cm is never asked, as the area then has the same number as twice the circumference.
- The families: a diameter up to 12 cm (8 questions), a diameter from 13 to 30 cm (18), and a radius (13).
- The question says to use 3.14, so only that product is correct. A learner who uses more decimals of π, or rounds, gets `circ.near`, not a general message.
- The codes are judged in order, by value: correct, radius, doubled, area, three, added, point, near, and generic. No slip in any question asked has the value of another, except that three diameters of 3 cm is also the answer rounded to a whole number; it is named `circ.three`. `doubled` needs a diameter.
- The circle is always drawn the same size; the numbers say how large it is.

## Requirements

- **FR-001**: The content contract MUST register the question form `circle-circumference`, with generator `circle-circumference@1`, validator `circle-circumference-answer@1`, and codes `circ.radius`, `circ.doubled`, `circ.area`, `circ.three`, `circ.added`, `circ.point`, `circ.near`, and `circ.generic`. A correct answer gets `circ.correct`. The answer is a decimal, exactly 3.14 times the diameter. The generator takes `length` (`a`) and `given` (`b`), 1 for a diameter and 2 for a radius.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `circle-unroll` MUST show the circle with its `diameter`, or its `radius` and on the next step its `diameter`; then its circumference straightened to a line with three diameters along it, `three` cm; and on the last step only, the circumference `x`. The app MUST describe the figure in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes 3.14 or π times the diameter, or times factors of it, equal to the circumference, or the circumference divided by either equal to the other; or has a visual of a circle with the same diameter, or of 3.14 times 10 when that is the diameter. This topic's visual MUST also count for 3.14 times 10, and for the whole numbers it multiplies on the way.
- **FR-005**: The visual component MUST be `circle-circumference`, with `a` and `b`, stepping through one question. `geometry.circle-circumference` MUST come after `geometry.perimeter` and `numbers.multiplying-decimals`, and have three rungs, the families above.
- **FR-006**: The notation of lessons MUST take π, written `π` or `\pi`, and ≈, written `≈` or `\approx`, and the check and the app MUST read them alike.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- The area of a circle, a diameter found from a circumference, parts of a circle, and answers rounded or written with π are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

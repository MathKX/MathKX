# Feature Specification: The speed of a trip

**Feature Branch**: `claude/topic-67`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: go on at least to topic 70.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 8 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.travel-speed`, after `numbers.speed-distance` and `numbers.dividing-decimals`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – How far the car drives in one hour (Priority: P1)

A learner finds the average speed of a trip from its distance and its time, also when the time has half an hour in it.

**Acceptance Scenarios**:

1. **Given** the lesson "Find the speed", **Then** it says what an average speed is; divides a distance by whole hours; checks the answer by multiplying; works a trip with half an hour by way of half hours, and shows that dividing by 2.5 gives the same; reads the unit km/h as a division; and names the usual slips.
2. **Given** a distance of 200 km and a time of 2.5 hours:
   - **When** the learner answers 80, with or without km/h after it, **Then** the answer is correct.
   - **When** the learner answers 40, **Then** the feedback says that the car drives that far in half an hour.
   - **When** the learner answers 100 or 66.67, **Then** the feedback says that the half hour is missing.
   - **When** the learner answers 86.96, **Then** the feedback says that half an hour is 0.5 and not 0.3.
   - **When** the learner answers 500, 197.5, or 0.0125, **Then** the feedback says that the learner multiplied, subtracted, or divided the hours by the distance.
   - **When** the learner answers 8, **Then** the feedback says that the decimal point is in the wrong place.
3. **Given** a question, **When** the learner asks for help, **Then** the help shows the road divided into its hours; divides it, by way of half hours when there is one; and gives the speed only on its last step.

### Edge Cases

- The drives are those of specs/080: a speed in fives of km/h from 25 to 120, and 2 to 6 whole hours, or half an hour more than 2 to 5.
- The families: whole hours at up to 60 km/h (40 questions), whole hours from 65 km/h (60), and half an hour more (40), where the speed is even so that the distance is whole.
- The codes are judged in order, by value: correct, half, rounded, minutes, multiplied, subtracted, swapped, point, and generic. Half, rounded, and minutes are only given when the time has a half hour. A quotient that does not come out may be rounded or cut off.

## Requirements

- **FR-001**: The content contract MUST register the question form `travel-speed`, with generator `travel-speed@1`, validator `travel-speed-answer@1`, and codes `kmh.half`, `kmh.rounded`, `kmh.minutes`, `kmh.multiplied`, `kmh.subtracted`, `kmh.swapped`, `kmh.point`, and `kmh.generic`. A correct answer gets `kmh.correct`. The answer is a decimal number, read with or without km/h or km/t. The generator takes `speed`, the answer, and `halves`, 1 for whole hours and 2 for half an hour more; the question gives the distance (`a`) and the time in half hours (`b`).
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `road-speed` MUST show the `distance` and the `hours`, the `whole` ones and a `half` one; then what whole hours `divide` it by, or the `halves` and the km of `each`; and on the last step only, the `speed`, `x`. The app MUST describe the figure in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the distance divided by the time equal to the speed, also by way of half hours, or the same numbers as a multiplication or the other division; or has a visual of the same drive, from any two of its three numbers. This topic's visual MUST also count for the time of specs/080 and the distance of specs/052.
- **FR-005**: The visual component MUST be `travel-speed`, with `a` and `b`, stepping through one question. `numbers.travel-speed` MUST come after `numbers.speed-distance` and `numbers.dividing-decimals`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Times in minutes, speeds in metres a second, and trips whose speed changes along the way are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

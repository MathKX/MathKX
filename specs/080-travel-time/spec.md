# Feature Specification: The time a trip takes

**Feature Branch**: `claude/topic-66`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: go on at least to topic 70.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 8 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.travel-time`, after `numbers.speed-distance` and `numbers.dividing-decimals`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – How many times the speed fits in the distance (Priority: P1)

A learner finds how many hours a trip takes from its distance and the speed, also when the last hour is only half.

**Acceptance Scenarios**:

1. **Given** the lesson "How long does the trip take?", **Then** it divides a road into hours; checks the answer by multiplying the speed by the hours; works a trip with half an hour left; says that 2.5 hours is 2 hours and 30 minutes; and names the usual slips.
2. **Given** a distance of 200 km and a speed of 80 km/h:
   - **When** the learner answers 2.5, with or without hours after it, **Then** the answer is correct.
   - **When** the learner answers 2.3, **Then** the feedback says that an hour has 60 minutes and half an hour is 0.5.
   - **When** the learner answers 2 or 3, **Then** the feedback says that the half hour is missing.
   - **When** the learner answers 16000, 120, or 0.4, **Then** the feedback says that the learner multiplied, subtracted, or divided the speed by the distance.
   - **When** the learner answers 25, **Then** the feedback says that the decimal point is in the wrong place.
3. **Given** a question, **When** the learner asks for help, **Then** the help shows the road; marks the first hour on it; and cuts it into hours, with half an hour left when there is one. It gives the time only on its last step.

### Edge Cases

- The speed is in fives of km/h from 25 to 120, and the time 2 to 6 whole hours, or half an hour more than 2 to 5.
- 20 km/h is never asked: for 40 km, the distance less the speed is 20, which is also the answer with its point elsewhere.
- The families: whole hours at up to 60 km/h (40 questions), whole hours from 65 km/h (60), and half an hour more (40), where the speed is even so that the distance is whole.
- The codes are judged in order, by value: correct, minutes, rounded, multiplied, subtracted, swapped, point, and generic. Minutes and rounded are only given when the answer has a half hour.

## Requirements

- **FR-001**: The content contract MUST register the question form `travel-time`, with generator `travel-time@1`, validator `travel-time-answer@1`, and codes `trip.minutes`, `trip.rounded`, `trip.multiplied`, `trip.subtracted`, `trip.swapped`, `trip.point`, and `trip.generic`. A correct answer gets `trip.correct`. The answer is a decimal number of hours, read with or without its unit in either language. The generator takes `speed` (`b`) and `halves`, 1 for whole hours and 2 for half an hour more; the question gives the distance (`a`).
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `road-hours` MUST show the `distance` and the `speed`; then the first `hour`; and on the last step only, the `whole` hours, the `rest` in km when there is one, and the time `x`. The app MUST describe the figure in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the distance divided by the speed equal to the time, or the same numbers as a multiplication or the other division; or has a visual of the same drive, from its time or its distance. This topic's visual and these divisions MUST also count for the distance of specs/052.
- **FR-005**: The visual component MUST be `travel-time`, with `a` and `b`, stepping through one question. `numbers.travel-time` MUST come after `numbers.speed-distance` and `numbers.dividing-decimals`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Times in hours and minutes as an answer, other parts of an hour than a half, and the speed found from a distance and a time are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

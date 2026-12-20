# Feature Specification: Speed and distance

**Feature Branch**: `claude/topic-38`
**Created**: 2026-12-20
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 134, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places speed and distance in years 6 to 8; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-20, so this ships as a draft before the educator review.

One new skill, `numbers.speed-distance`, after `numbers.multiplication`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – How far a car goes (Priority: P1)

A learner finds how far a car goes when it drives at $a$ km/h for $b$ hours. A speed of 60 km/h means 60 km every hour, so in 3 hours the car goes $60 \cdot 3 = 180$ km.

**Acceptance Scenarios**:

1. **Given** the lesson "Fart og strekning" / "Speed and distance", **Then** it says what km/h means, works 60 km/h for 3 hours with a road cut into hours and 45 km/h for 2 hours, shows how to check the answer by dividing, and warns against taking the speed as the distance, adding the speed and the hours, or dividing the speed by the hours.
2. **Given** a car at 60 km/h for 3 hours:
   - **When** the learner answers 180, or 180 km, **Then** the answer is correct.
   - **When** the learner answers 63, **Then** the feedback names the speed and the hours added, and says that the speed is kilometres per hour, not kilometres, so multiplying it by the hours gives kilometres (Codex review).
   - **When** the learner answers 60, **Then** the feedback names the distance of one hour.
   - **When** the learner answers 20, **Then** the feedback names the speed divided by the hours.
3. **Given** a question, **When** the learner asks for help, **Then** the help draws a road cut into one equal part for each hour, with the hours marked under it; then writes the speed's kilometres in each part; and only on its last step the whole distance under a bracket.

### Edge Cases

- The speed $a$ is a whole number of fives of km/h from 20 to 120, and the time $b$ a whole number of hours from 2 to 6. The distance $a \cdot b$ is then larger than the speed, the hours, and every hour's mark, so no step before the last names it.
- The codes are judged in order: correct, the two added, the speed, the speed divided by the hours. The last is only named when the hours share the speed in whole kilometres.
- The answer is a whole number of kilometres, and may end in km or kilometres.
- The road has up to 6 parts, so each part's kilometres, written on two lines, the number over "km", and the hours, written short, "3 t" / "3 h", keep apart on a phone. With 8 parts, 120 in bold did not fit a part on a phone (PR 135 CI), and a wider road drew its numbers too small.

## Requirements

- **FR-001**: The content contract MUST register the question form `distance`, how far a car goes at $a$ km/h in $b$ hours, with generator `distance@1`, validator `distance-answer@1`, and codes `distance.added` (the speed and the hours added), `distance.speed` (the speed itself), `distance.divided` (the speed divided by the hours), and `distance.generic`. The generator takes `speed` and `hours`, enumerated in that order. A correct answer gets `distance.correct`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give $a$ and $b$.
- **FR-003**: The representation `distance-bar` MUST draw a road of `hours` equal parts with the hours marked, from `speed` and `hours`; then each part's kilometres, `km`; then, on the last step only, the distance `x`. The road MUST be described in words. The service MUST supply every value; the learner app MUST only draw them.
- **FR-004**: The visual component MUST be `distance`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same speed and hours, or writes the distance with its result: the product either way round, with `\cdot`, `·`, `×`, or `\times`, or the speed added once for each hour.
- **FR-006**: `numbers.speed-distance` MUST come after `numbers.multiplication` and have three rungs: speeds from 20 to 60 km/h for up to 4 hours, from 20 to 90 km/h for up to 6 hours, and from 50 to 120 km/h for 3 to 6 hours.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only the distance, from whole hours and a speed in fives. Finding the speed or the time, minutes and half hours, and units other than km and hours are left for later.
- The question always speaks of a car; the lesson's try-it-yourself items also use a train and a boat.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

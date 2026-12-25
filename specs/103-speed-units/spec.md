# Feature Specification: Speed in km/h and m/s

**Feature Branch**: `claude/topic-89`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: go on through the day with more topics.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 9 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.speed-units`, after speed, decimals, and units of length and time, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Change the unit of a speed (Priority: P1)

A learner changes a speed from metres per second to kilometres per hour, and back.

**Acceptance Scenarios**:

1. **Given** the lesson "Speed in km/h and m/s", **Then** it changes a wind of 5 m/s to km/h by way of the metres in an hour, and shows that this is the same as multiplying by 3.6; changes 90 km/h to m/s; says how to tell which way to go; and names the usual slips.
2. **Given** the speed 5 m/s, asked for in km/h:
   - **When** the learner answers 18, **Then** the answer is correct.
   - **When** the learner answers 1.39, **Then** the feedback says that this is what working the other way gives.
   - **When** the learner answers 18 000 or 300, **Then** the feedback says that this is the metres in an hour or in a minute.
   - **When** the learner answers 5, **Then** the feedback says that this is the number in the question.
   - **When** the learner answers 15 or 20, **Then** the feedback says that this is what 3 or 4 gives, and to use 3.6.
   - **When** the learner answers 1.8 or 180, **Then** the feedback says that the digits are in the wrong places.
3. **Given** a question, **When** the learner asks for help, **Then** a table shows how far it is in one second and in one hour, first in metres and then in the unit asked for, and only the last step gives the answer.

### Edge Cases

- From m/s to km/h: 2 to 50 m/s (19 questions up to 20 m/s and 30 above). From km/h to m/s: the multiples of 9 from 9 to 144 km/h (16), so that the answer has at most one decimal.
- The codes are judged by value: correct, way, metres, minute, same, about, point, and generic. The speed changed the other way, or with 3 or 4, is also known when it is rounded to one, two, or three decimals.
- An answer is a number without its unit; the unit stands in the field's label.

## Requirements

- **FR-001**: The content contract MUST register the question form `speed-unit`, with generator `speed-unit@1`, validator `speed-unit-answer@1`, and codes `speedunit.way`, `speedunit.metres`, `speedunit.minute`, `speedunit.same`, `speedunit.about`, `speedunit.point`, and `speedunit.generic`. A correct answer gets `speedunit.correct`. The generator takes `speed` (`a`) and `direction` (`b`).
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, the speed, and `b`: 1 from m/s to km/h, or 2 from km/h to m/s.
- **FR-003**: The representation `speed-table` MUST give the `seconds` of an hour and the `metres` in one, in the order the working finds them, and on the last step only, the answer, `x`. The app MUST write them in a table with a row for the speed given, one for the metres in an hour, and one for the speed asked for.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the two speeds in one calculation with 3.6, the whole way from either speed to the other with 1000 and 3600, or the last line of the working; or when a visual shows it, whichever of the two speeds that asks for. This topic's visual MUST also count as showing its products in the topics that ask them.
- **FR-005**: The visual component MUST be `speed-unit`, with `a` and `b`, stepping through one question. `numbers.speed-units` MUST come after `numbers.travel-speed`, `numbers.multiplying-decimals`, `numbers.dividing-decimals`, `geometry.length-units`, and `geometry.time-units`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Speeds in other units, as knots, answers that must be rounded, and distances found from a speed in m/s are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

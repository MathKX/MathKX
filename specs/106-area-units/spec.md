# Feature Specification: Units of area

**Feature Branch**: `claude/topic-91`
**Created**: 2026-12-25
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-25: start topic 91.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 6 to 8; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `geometry.area-units`, after units of length and area, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Change an area to another unit (Priority: P1)

A learner changes an area between m², dm², cm², and mm².

**Acceptance Scenarios**:

1. **Given** the lesson "Units of area", **Then** it says what a square metre is; shows why a step between two units is 100 and not 10; changes to a smaller unit by one step and by two, and to a larger one; and names the usual slips.
2. **Given** 3 m² to be written in cm²:
   - **When** the learner answers 30000, with or without a space, **Then** the answer is correct.
   - **When** the learner answers 300, **Then** the feedback says that this is how lengths are changed, and that an area goes in two directions.
   - **When** the learner answers 3, **Then** the feedback says that the number must change.
   - **When** the learner answers 3000, **Then** the feedback says that the number of zeros is wrong.
3. **Given** 500 cm² to be written in dm², **When** the learner answers 50000, **Then** the feedback says that this is the other way.
4. **Given** a question, **When** the learner asks for help, **Then** the help shows a square of the larger unit with its side in both units, counts the smaller squares in it, and gives the answer only on its last step.

### Edge Cases

- The units are m², dm², cm², and mm², one or two steps apart, with from 2 to 20 of the larger unit, not 10: 54 questions to the next smaller unit, 54 to the next larger, and 36 between m² and cm².
- The codes are judged by value: correct, same, length, factor, way, and generic. Where two fit, the first is given.
- 10 000 squares are too small to draw one by one. The square is then split into 100, and one of those into 100 again.

## Requirements

- **FR-001**: The content contract MUST register the question form `area-unit`, with generator `area-unit@1`, validator `area-unit-answer@1`, and codes `areaunit.length`, `areaunit.way`, `areaunit.same`, `areaunit.factor`, and `areaunit.generic`. A correct answer gets `areaunit.correct`. The generator takes `direction`, `large`, `steps`, and `amount`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give the area `a` in the unit `b`, asked for in the unit `c`, each unit by the side of its square in millimetres.
- **FR-003**: The representation `area-grid` MUST give the side of the larger unit's square in the smaller unit, `side`; then how many of the smaller squares fill it, `squares`; and on the last step only, the answer, `x`. The app MUST describe the square in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the whole calculation, either way round, or when a visual changes the same area, either way round. This topic's visual MUST also count as showing its products in the topics that ask them.
- **FR-005**: The visual component MUST be `area-unit`, with `a`, `b`, and `c`, stepping through one question. `geometry.area-units` MUST come after `geometry.length-units` and `geometry.area`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages. Numbers from 10 000 MUST have a space between their thousands.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Areas that are not whole numbers in both units, km², ares and hectares, and units of volume such as dm³ are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

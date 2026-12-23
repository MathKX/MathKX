# Feature Specification: The scale of a map or a drawing

**Feature Branch**: `claude/topic-68`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: go on at least to topic 70.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 7 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.map-scale`, after `geometry.length-units` and `numbers.multiplying-decimals`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – How far it really is (Priority: P1)

A learner uses the scale of a map or a drawing to find how long something is in reality, or how long it is on paper.

**Acceptance Scenarios**:

1. **Given** the lesson "Map scale", **Then** it says what 1 : 50 000 means, in centimetres, metres, and kilometres; finds a real length on a map and one on a drawing; finds a length on the map from the real one; and names the usual slips, among them that a larger number in the scale shows things smaller.
2. **Given** a road of 6 cm on a map with the scale 1 : 50 000:
   - **When** the learner answers 3, **Then** the answer is correct.
   - **When** the learner answers 300000 or 3000, **Then** the feedback says that the answer is in a smaller unit.
   - **When** the learner answers 0.5, 12, or 6.5, **Then** the feedback says that this is how long 1 cm is in reality, that the learner divided, or that the learner added.
   - **When** the learner answers 30, **Then** the feedback says that the digits are right, but the answer is too large or too small.
3. **Given** a road of 2.25 km and the scale 1 : 25 000:
   - **When** the learner answers 9, **Then** the answer is correct.
   - **When** the learner answers 2.25, 2250, or 0.5625, **Then** the feedback says that this is the real length, or that the learner multiplied.
4. **Given** a question, **When** the learner asks for help, **Then** the help says what the scale means; finds how long 1 cm is in reality and marks it on a line; and gives the length asked for only on its last step.

### Edge Cases

- The scales are 1 : 200 and 1 : 500, of drawings, whose real lengths are in metres, and 1 : 20 000, 25 000, 50 000, 200 000, and 500 000, of maps, whose real lengths are in kilometres. With 1 : 1000 or 1 : 100 000, 1 cm would be 10 m or 1 km, and the answer would have the digits of the length given.
- The length on paper is 3, 6, 7, 8, 9, 11, or 12 cm. With 2, 4, 5, or 10 cm, a slip can give the number of another slip or of the answer.
- The families: the real length on a drawing (14 questions), the real length on a map (35), and the length on paper (49).
- The codes are judged in order, by value: correct; unit, divided, and added for a real length; real and multiplied for a length on paper; one, point, and generic for both.

## Requirements

- **FR-001**: The content contract MUST register the question form `map-scale`, with generator `map-scale@1`, validator `map-scale-answer@1`, and codes `scale.unit`, `scale.real`, `scale.one`, `scale.divided`, `scale.multiplied`, `scale.added`, `scale.point`, and `scale.generic`. A correct answer gets `scale.correct`. The answer is a decimal number in the unit the answer field names. The generator takes `paper`, the length on paper in cm, `scale` (`b`), and `asked` (`c`), 1 for the real length and 2 for the one on paper; the question gives `a`, the length on paper in cm or the real one in metres.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`.
- **FR-003**: The representation `scale-ruler` MUST show the `scale` and the length given, `paper` or `real` with its `unit`; then how long 1 cm is in reality, `each`; and on the last step only, the other length, `x`. The line MUST NOT be cut into its centimetres before their number is known. The app MUST describe the figure in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the length on paper times what 1 cm is in reality equal to the real length, in kilometres, metres, or centimetres, or the real length divided by one of them equal to the other; or has a visual of the same length in the same scale, asked either way, or of the same decimal calculation. This topic's visual MUST also count for that calculation.
- **FR-005**: The visual component MUST be `map-scale`, with `a`, `b`, and `c`, stepping through one question. `numbers.map-scale` MUST come after `geometry.length-units` and `numbers.multiplying-decimals`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages. A scale is written with a space between its thousands in both.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Finding the scale itself from two lengths, areas on a map, and enlargements such as 5 : 1 are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

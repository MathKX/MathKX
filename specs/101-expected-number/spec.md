# Feature Specification: Expected number

**Feature Branch**: `claude/topic-87`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: go on through the day with more topics.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 9 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `statistics.expected-number`, after probability and a fraction of a number, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – About how many times (Priority: P1)

A learner finds how many of many draws can be expected to give a red ball.

**Acceptance Scenarios**:

1. **Given** the lesson "Expected number", **Then** it finds the expected number as a share of the draws, does the same for a die, says that the result of real draws varies, and names the usual slips.
2. **Given** a bag with 3 red and 2 blue balls and 50 draws, each ball put back:
   - **When** the learner answers 30, **Then** the answer is correct, and the feedback says that it does not have to be exactly that many.
   - **When** the learner answers 20, **Then** the feedback says that this is the expected number of blue balls.
   - **When** the learner answers 10, **Then** the feedback says that this is only one of the equal parts.
   - **When** the learner answers 25, **Then** the feedback says that half is right only with equally many balls of each colour.
   - **When** the learner answers 150, **Then** the feedback says that the draws were multiplied by 3, and must also be divided by all the balls.
   - **When** the learner answers 75, **Then** the feedback says that the learner divided by the blue balls only.
   - **When** the learner answers 3, **Then** the feedback says that this is the number of red balls.
3. **Given** a question, **When** the learner asks for help, **Then** the help splits a bar for the draws into a part for each ball, marks the red ones, finds how large a part is, and gives the number only on its last step.

### Edge Cases

- There are at least 2 balls of each colour, not equally many, and at most 20 in all. The draws are 20 to 300, in tens, at least twice as many as the balls, and can be divided by the number of balls, so that the answer is whole.
- The families: 2 to 5 of each colour and up to 100 draws (34 questions); the same and 110 to 300 draws (80); and 6 to 14 red and 2 to 14 blue balls, and 60 to 300 draws (393).
- The codes are judged by value: correct, other, part, half, times, toOther, balls, and generic. Where two fit, the first is given.

## Requirements

- **FR-001**: The content contract MUST register the question form `expected-count`, with generator `expected-count@1`, validator `expected-count-answer@1`, and codes `expect.other`, `expect.part`, `expect.half`, `expect.times`, `expect.toOther`, `expect.balls`, and `expect.generic`. A correct answer gets `expect.correct`. The generator takes `red`, `blue`, and `draws`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`: the red balls, the blue balls, and the draws. The question MUST say that the ball is put back, and ask for about how many times.
- **FR-003**: The representation `draws-bar` MUST give the number of `parts` and how many are `marked`; then how many draws `each` part is; and on the last step only, the answer, `x`. The app MUST write which colour the marked parts stand for, and describe the bar in words.
- **FR-004**: A lesson MUST be taken to show the answer when it works out the red share of the draws, in lowest terms or not and on one line or two, writes that share as equal to the answer over the draws, or writes the last calculation with its result; or when a visual shows either. This topic's visual MUST also count as showing its two calculations, and its share of the draws, in the topics that ask them, and one that shares a whole in a ratio MUST count here.
- **FR-005**: The visual component MUST be `expected-count`, with `a`, `b`, and `c`, stepping through one question. `statistics.expected-number` MUST come after `statistics.probability` and `numbers.fraction-of-a-number`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Drawing without putting back, answers that must be rounded, estimating a probability from what happened, and expected amounts of money are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

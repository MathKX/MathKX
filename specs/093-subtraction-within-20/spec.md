# Feature Specification: Subtraction within 20

**Feature Branch**: `claude/topic-79`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: go on through the day with more topics.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 1 to 2; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.subtraction-within-20`, after addition within 20, with one lesson, three exercise families, and one self-check. Until now the first subtraction a learner met went below zero, so negative numbers now come after this skill as well.

## User Scenarios & Testing

### User Story 1 – Taking away, by way of ten (Priority: P1)

A learner subtracts with numbers up to 20, and learns to go by way of ten.

**Acceptance Scenarios**:

1. **Given** the lesson "Subtraction within 20", **Then** it says that to subtract is to take away; takes away within ten, from the ones of a number above ten, and across ten; checks the answer by adding; and names the usual slips.
2. **Given** 13 − 5:
   - **When** the learner answers 8, **Then** the answer is correct.
   - **When** the learner answers 18, **Then** the feedback says that the learner added.
   - **When** the learner answers 12, **Then** the feedback says that the smaller digit was taken from the larger one, and to go down to 10 first.
   - **When** the learner answers 7 or 9, **Then** the feedback says that the answer is one off.
3. **Given** a question across ten, **When** the learner asks for help, **Then** the help crosses out the counters over ten first and then the rest, and gives the answer only on its last step. Within ten, and when ten or more are left, it crosses them out at once.

### Edge Cases

- The first number is 2 to 20, the number to take away 1 to 9, and at least 1 is left.
- The families: up to 10 (44 questions), from a number above 10 with 10 or more left (54), and across ten (36).
- The codes are judged by value: correct, added, ones, near, and generic. No two of them fit the same number.

## Requirements

- **FR-001**: The content contract MUST register the question form `take-away`, with generator `take-away@1`, validator `take-away-answer@1`, and codes `away.added`, `away.ones`, `away.near`, and `away.generic`. A correct answer gets `away.correct`. The generator takes `first` (`a`) and `left`, what is left when `b` is taken away.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `counters-crossed` MUST show `all` the counters in ten-frames and how many are `gone`; and on the last step only, `x`. The app MUST say in words how many counters there are and how many are crossed out.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the subtraction with what is left, or the addition that checks it; or when a visual shows either. This topic's visual MUST also count as showing the last subtraction from ten on the way, as 10 − 2 for 13 − 5.
- **FR-005**: The visual component MUST be `take-away`, with `a` and `b`, stepping through one question. `numbers.subtraction-within-20` MUST come after `numbers.addition-within-20` and before `numbers.negative-numbers`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Subtracting to 0, taking away 10 or more, finding a missing number in a subtraction, and stories with a difference are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

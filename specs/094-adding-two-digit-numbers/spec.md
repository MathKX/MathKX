# Feature Specification: Adding two-digit numbers

**Feature Branch**: `claude/topic-80`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: go on through the day with more topics.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 2 to 4; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.adding-two-digit-numbers`, after addition within 20 and place value, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The tens and the ones by themselves (Priority: P1)

A learner adds two two-digit numbers by adding the tens, then the ones, and then the two together.

**Acceptance Scenarios**:

1. **Given** the lesson "Adding two-digit numbers", **Then** it splits a number into tens and ones; adds two numbers so; shows what happens when the ones come to 10 or more, and when the answer is above 100; shows a shortcut for numbers close to whole tens; and names the usual slips.
2. **Given** 38 + 45:
   - **When** the learner answers 83, **Then** the answer is correct.
   - **When** the learner answers 73, **Then** the feedback says that one ten is missing.
   - **When** the learner answers 713, **Then** the feedback says that the tens and the ones stand side by side.
   - **When** the learner answers 70, 13, or 78, **Then** the feedback says that not everything was included.
   - **When** the learner answers 7, **Then** the feedback says that the learner subtracted.
   - **When** the learner answers 82 or 84, **Then** the feedback says that the answer is one off.
3. **Given** a question, **When** the learner asks for help, **Then** the help draws both numbers as tens and ones, adds the tens, then the ones, and gives the answer only on its last step.

### Edge Cases

- Both numbers are 11 to 89, and neither is whole tens.
- The families: ones that come to less than 10, with a sum below 100 (1296 questions), ones that come to 10 or more, with a sum below 100 (1260), and a sum from 101 to 140 (1773).
- The codes are judged by value: correct, carry, joined, part, subtracted, near, and generic. Where two fit, the first is given.

## Requirements

- **FR-001**: The content contract MUST register the question form `two-digit-sum`, with generator `two-digit-sum@1`, validator `two-digit-sum-answer@1`, and codes `twosum.carry`, `twosum.joined`, `twosum.part`, `twosum.subtracted`, `twosum.near`, and `twosum.generic`. A correct answer gets `twosum.correct`. The generator takes `first` (`a`), `ones`, what the ones come to, and `sum`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `tens-and-ones` MUST give what the `tens` come to; then what the `ones` come to; and on the last step only, the answer, `x`. The app MUST describe the two numbers in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the addition with its sum, or when a visual shows it. This topic's visual MUST also count as showing the sums of the tens, of the ones, and of these two. A visual of another topic counts too when it writes the sum, as the order of operations does in 38 + 5 · 9; and this visual counts for the other topics whose answer it writes.
- **FR-005**: The visual component MUST be `two-digit-sum`, with `a` and `b`, stepping through one question. `numbers.adding-two-digit-numbers` MUST come after `numbers.addition-within-20` and `numbers.place-value`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Whole tens, three-digit numbers, more than two numbers, writing the numbers under each other, and stories are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

# Feature Specification: Division with a remainder

**Feature Branch**: `claude/topic-83`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: go on through the day with more topics.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 4 to 6; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.division-with-remainder`, after division and subtracting two-digit numbers, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – What is left over (Priority: P1)

A learner divides a number by another that does not go into it exactly, and finds what is left over.

**Acceptance Scenarios**:

1. **Given** the lesson "Division with a remainder", **Then** it shares marbles into bags and names the remainder; looks for the largest number in a times table that is not too large; shows a division with more than 10 groups; shows a story where the remainder needs one group more; and names the usual slips.
2. **Given** 38 divided by 7:
   - **When** the learner answers 3, **Then** the answer is correct.
   - **When** the learner answers 5, **Then** the feedback says that this is the number of whole groups.
   - **When** the learner answers 35, **Then** the feedback says that this is what the groups take.
   - **When** the learner answers 10, 38, or another number from 7 up, **Then** the feedback says that a remainder is less than 7.
   - **When** the learner answers 0, **Then** the feedback says that 7 does not go into 38 exactly.
   - **When** the learner answers 4, **Then** the feedback says that this is what another group lacks.
3. **Given** a question, **When** the learner asks for help, **Then** the help shows a bar, marks off the whole groups, and gives the remainder only on its last step.

### Edge Cases

- The number to divide is at most 99, and the number to divide by is 2 to 9 and goes into it at least twice.
- Something is always left over, and never as much as the number of groups, where answering with the groups would be right by chance.
- The families: dividing by 2 to 5 with up to 9 groups (74 questions); by 6 to 9 with up to 9 groups (186); and by 2 to 9 with 10 groups or more (254).
- The codes are judged by value: correct, count, used, large, none, missing, and generic. Where two fit, the first is given.

## Requirements

- **FR-001**: The content contract MUST register the question form `division-remainder`, with generator `division-remainder@1`, validator `division-remainder-answer@1`, and codes `rem.count`, `rem.used`, `rem.large`, `rem.none`, `rem.missing`, and `rem.generic`. A correct answer gets `rem.correct`. The generator takes `by` (`b`), `times`, how many whole groups there are, and `rest`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `remainder-bar` MUST give the two numbers; then how many whole `groups` there are and what they take, `used`; and on the last step only, the answer, `x`. The app MUST describe the bar in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the groups and the remainder together, as 17 = 3 · 5 + 2, or what the groups take subtracted from the number; or when a visual shows it, as one on a fraction as a mixed number does, or one on dividing by a fraction when parts are left over. This topic's visual MUST also count as showing the product of the groups, and the subtraction.
- **FR-005**: The visual component MUST be `division-remainder`, with `a` and `b`, stepping through one question. `numbers.division-with-remainder` MUST come after `numbers.division` and `numbers.subtracting-two-digit-numbers`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Answering with both the number of groups and the remainder, stories where the learner decides what the remainder means, dividing by two-digit numbers, and long division are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

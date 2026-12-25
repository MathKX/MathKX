# Feature Specification: Dividing larger numbers

**Feature Branch**: `claude/topic-84`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: go on through the day with more topics.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 4 to 6; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.dividing-larger-numbers`, after division and multiplying two-digit numbers, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Two parts that are easy to divide (Priority: P1)

A learner divides a number that is too large for the times tables by splitting it in two parts, dividing each, and adding.

**Acceptance Scenarios**:

1. **Given** the lesson "Dividing larger numbers", **Then** it divides the tens and the ones separately; shows how to split when the tens do not come out exactly; divides a three-digit number; checks the answer by multiplying; and names the usual slips.
2. **Given** 96 divided by 4:
   - **When** the learner answers 24, **Then** the answer is correct.
   - **When** the learner answers 384, **Then** the feedback says that the learner multiplied.
   - **When** the learner answers 20 or 4, **Then** the feedback says that this is only part of the answer.
   - **When** the learner answers 21, **Then** the feedback says to include the tens that are left over.
   - **When** the learner answers 204, **Then** the feedback says that the parts stand side by side.
   - **When** the learner answers 14 or 34, **Then** the feedback says that the answer is 10 off.
   - **When** the learner answers 23 or 25, **Then** the feedback says to check by multiplying.
3. **Given** a question, **When** the learner asks for help, **Then** the help shows a rectangle whose two parts add up to the number, finds how long each part is, and gives the answer only on its last step.

### Edge Cases

- The number to divide is at most 999 and the number to divide by is 2 to 9. Nothing is left over, and the answer is 11 to 99 and not whole tens.
- The families: below 100, where the tens and the ones can be divided separately (34 questions); below 100, where tens are left over (58); and from 100 (556).
- The codes are judged by value: correct, times, part, regroup, joined, ten, near, and generic. Where two fit, the first is given.

## Requirements

- **FR-001**: The content contract MUST register the question form `two-digit-quotient`, with generator `two-digit-quotient@1`, validator `two-digit-quotient-answer@1`, and codes `twoquot.times`, `twoquot.part`, `twoquot.regroup`, `twoquot.joined`, `twoquot.ten`, `twoquot.near`, and `twoquot.generic`. A correct answer gets `twoquot.correct`. The generator takes `whole` (`a`), `by` (`b`), and `over`, how many tens are left when the tens of `a` are divided by `b`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `split-quotient` MUST give what the two parts hold, `large` and `small`; then how long they are, `tens` and `ones`; and on the last step only, the answer, `x`. The app MUST describe the rectangle in words. It is not to scale.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the division, or the product that checks it, with its value; or when a visual shows either. This topic's visual MUST also count as showing the divisions of the two parts, and the two sums. The visuals of a mean, a price for one, a ratio, a speed, a triangle's area, and a side from a perimeter MUST count as showing the divisions they write.
- **FR-005**: The visual component MUST be `two-digit-quotient`, with `a` and `b`, stepping through one question. `numbers.dividing-larger-numbers` MUST come after `numbers.division` and `numbers.multiplying-two-digit-numbers`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Answers with a remainder, whole tens, or three digits, dividing by two-digit numbers, writing long division, and stories are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

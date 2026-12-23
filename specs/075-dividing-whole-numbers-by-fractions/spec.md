# Feature Specification: A whole number divided by a fraction

**Feature Branch**: `claude/topic-61`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 157, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.dividing-whole-numbers-by-fractions`, after `numbers.division` and `numbers.fractions-times-whole-numbers`, with one lesson, three exercise families, and one self-check. It is the other way round from [spec 074](../074-dividing-fractions-by-whole-numbers/spec.md), and stands before dividing two fractions ([spec 060](../060-dividing-fractions/spec.md)).

## User Scenarios & Testing

### User Story 1 – How many times a fraction fits (Priority: P1)

A learner divides a whole number by a fraction, as 4 : 2/3 = 6 or 2 : 3/4 = 8/3, and sees the answer as how many times the fraction fits, also when parts are left over.

**Acceptance Scenarios**:

1. **Given** the lesson "Dividing a whole number by a fraction", **Then** it counts unit fractions; puts the parts in groups when the numerator is greater than 1; says what the parts left over are a part of; gives the calculation without a drawing; and names the usual slips.
2. **Given** 2 : 3/4:
   - **When** the learner answers 8/3, or any fraction equal to it, **Then** the answer is correct.
   - **When** the learner answers 8, **Then** the feedback says that this is all the parts, and to divide by 3 too.
   - **When** the learner answers 6/4, 2/3, 3/8, or 5/4, **Then** the feedback says that the numbers were multiplied, divided by the numerator alone, divided the other way round, or subtracted.
   - **When** the learner answers 2 or 10/4, **Then** the feedback says that something is left over, or that what is left over is a part of 3/4 and not of a whole.
3. **Given** a question, **When** the learner asks for help, **Then** the help draws the wholes as a bar; then cuts them into parts and marks the fraction; and only on its last step puts the parts in groups and gives the quotient, in lowest terms too when that is another fraction.

### Edge Cases

- The whole number is from 2 to 10, and the fraction less than 1, in lowest terms, with a denominator up to 10. There are at most 40 parts in all, so the bar can show them.
- The numerator is never the whole number itself: in 3 : 3/4 the denominator is the answer.
- The families: a numerator of 1 (53 questions); a greater numerator that fits a whole number of times (13); and one that leaves something over (72).
- The codes are judged in order, by value: correct, parts, multiplied, numerator, flipped, subtracted, wholes, remainder, and generic. For every question asked, no two slips have the same value, and none is right. `parts` needs a numerator above 1, and `wholes` and `remainder` something left over.
- With 1 above the line, the parts in all are the answer. The help then does not count them before its last step.

## Requirements

- **FR-001**: The content contract MUST register the question form `whole-by-fraction`, `a : b/c`, with generator `whole-by-fraction@1`, validator `whole-by-fraction-answer@1`, and codes `wfrac.parts`, `wfrac.multiplied`, `wfrac.numerator`, `wfrac.flipped`, `wfrac.subtracted`, `wfrac.wholes`, `wfrac.remainder`, and `wfrac.generic`. A correct answer gets `wfrac.correct`. Every fraction equal to the answer, and a whole number when it is one, MUST be correct. The generator takes `wholes` (`a`), `top` (`b`), `bottom` (`c`), and `rest`, 1 when something is left over.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`.
- **FR-003**: The representation `fit-bar` MUST have three steps: a bar of `wholes`; then every whole in `parts`, with the fraction, `size` of them, marked, and `all` the parts there are, unless that is the answer; and on the last step only, the whole `times` the fraction fits, the parts left, `rest`, the quotient `x`, and `lowest` when it can be simplified. The app MUST describe the figure in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the division, or the whole number times the fraction turned over, equal to its value, or the fraction that many times equal to the whole number; or has a visual of the same division, also in decimals, or of that fraction of the answer. A multiplication of whole numbers alone does not show it. This topic's visual MUST also count for the same division in decimals, for that fraction of the answer, for the quotient as a mixed number and in lowest terms, and for the whole numbers it multiplies or divides on the way.
- **FR-005**: The visual component MUST be `whole-by-fraction`, with `a`, `b`, and `c`, stepping through one question. `numbers.dividing-whole-numbers-by-fractions` MUST come after `numbers.division` and `numbers.fractions-times-whole-numbers`, and have three rungs, the families above.
- **FR-006**: The hint at the answer field MUST say that the answer may be a whole number or a fraction, here and when two fractions are divided (spec 060), and MUST be the same for every question.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- `numbers.dividing-fractions` keeps the prerequisites it has.
- A mixed number as the answer, and dividing with mixed numbers, are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

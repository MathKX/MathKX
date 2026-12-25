# Feature Specification: Multiplying two two-digit numbers

**Feature Branch**: `claude/topic-86`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: go on through the day with more topics.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.two-digit-times-two-digit`, after `numbers.multiplying-two-digit-numbers`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Four parts to add (Priority: P1)

A learner multiplies two two-digit numbers by splitting both into tens and ones, and sees why there are four parts.

**Acceptance Scenarios**:

1. **Given** the lesson "Multiplying two two-digit numbers", **Then** it multiplies tens by tens; splits a floor of 23 by 14 tiles into four rectangles; does the same with larger numbers; writes it shorter, in two parts; estimates the answer by rounding; and names the usual slips.
2. **Given** 23 times 14:
   - **When** the learner answers 322, **Then** the answer is correct.
   - **When** the learner answers 37, **Then** the feedback says that the learner added.
   - **When** the learner answers 212, **Then** the feedback says that only the tens by the tens and the ones by the ones are included.
   - **When** the learner answers 115, **Then** the feedback says that the first digit of 14 stands for tens.
   - **When** the learner answers with only some of the four parts, as 230, 92, 280, or 242, **Then** the feedback says that something is missing.
   - **When** the learner answers 142, **Then** the feedback says to look at the zeros.
   - **When** the learner answers 312, 332, 222, or 422, **Then** the feedback says to check the addition.
3. **Given** a question, **When** the learner asks for help, **Then** the help splits both numbers, multiplies by the tens, multiplies by the ones, and adds the four parts only on its last step.

### Edge Cases

- Both numbers are 11 to 99 and not whole tens.
- The families: a number up to 49 times one up to 19 (324 questions); both from 21 to 49 (729); and one from 51 to 99 times one from 21 to 49 (1215).
- The codes are judged by value: correct, added, corners, place, part, zeros, sum, and generic. Where two fit, the first is given, except that the tens of `b` alone times `a` are always part.

## Requirements

- **FR-001**: The content contract MUST register the question form `long-product`, with generator `long-product@1`, validator `long-product-answer@1`, and codes `longprod.added`, `longprod.corners`, `longprod.place`, `longprod.part`, `longprod.zeros`, `longprod.sum`, and `longprod.generic`. A correct answer gets `longprod.correct`. The generator takes `first` (`a`) and `second` (`b`).
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `four-parts` MUST give the tens and the ones of `a`, `across`, and of `b`, `down`, on every step; then what the tens of `b` make with each part of `a`, `upper`; then what its ones make, `lower`; and on the last step only, the answer, `x`. The app MUST describe the rectangle in words. It is not to scale.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the product with its value; when it splits one or both numbers into tens and ones, as a sum of products, or any sum in brackets, with the value; when it writes each of those products with its value, and then their sum with its value, in one round or more, whichever are added first; or when a visual shows it. The visuals on decimals, areas, squares, right triangles, time, and shares of a number that write a product MUST count as showing it. This topic's visual MUST also count as showing the products of the four parts. A split number MUST count in the topics on the times tables and on multiplying two-digit numbers too.
- **FR-005**: The visual component MUST be `long-product`, with `a` and `b`, stepping through one question. `numbers.two-digit-times-two-digit` MUST come after `numbers.multiplying-two-digit-numbers`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- The written method in columns, whole tens, three-digit numbers, estimating as a question, and stories are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

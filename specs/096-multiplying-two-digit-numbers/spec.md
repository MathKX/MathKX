# Feature Specification: Multiplying two-digit numbers

**Feature Branch**: `claude/topic-82`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: go on through the day with more topics.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 3 to 5; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.multiplying-two-digit-numbers`, after the times tables and adding two-digit numbers, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The tens and the ones by themselves (Priority: P1)

A learner multiplies a two-digit number by a one-digit number by multiplying the tens, then the ones, and adding the two.

**Acceptance Scenarios**:

1. **Given** the lesson "Multiplying two-digit numbers", **Then** it splits a number into tens and ones and shows both parts in a rectangle; multiplies whole tens; shows what happens when the ones come to 10 or more, and larger numbers; shows a shortcut for numbers close to whole tens; and names the usual slips.
2. **Given** 23 · 4:
   - **When** the learner answers 92, **Then** the answer is correct.
   - **When** the learner answers 27, **Then** the feedback says that the learner added.
   - **When** the learner answers 82, **Then** the feedback says to remember the tens from the ones.
   - **When** the learner answers 812, **Then** the feedback says that the parts stand side by side.
   - **When** the learner answers 80, 12, 83, or 32, **Then** the feedback says that not everything was included.
   - **When** the learner answers 69 or 115, **Then** the feedback says that 23 was counted once too few or too many.
3. **Given** a question, **When** the learner asks for help, **Then** the help shows a rectangle split in two, fills in the tens, then the ones, and gives the answer only on its last step.

### Edge Cases

- The first number is 11 to 99 and not whole tens; the other is 2 to 9.
- The families: ones that come to less than 10, with a first number below 50 (56 questions); ones that come to 10 or more, with a first number below 50 (232); and with a first number above 50 (290).
- The codes are judged by value: correct, added, carry, joined, part, once, and generic. Where two fit, the first is given.

## Requirements

- **FR-001**: The content contract MUST register the question form `two-digit-product`, with generator `two-digit-product@1`, validator `two-digit-product-answer@1`, and codes `twoprod.added`, `twoprod.carry`, `twoprod.joined`, `twoprod.part`, `twoprod.once`, and `twoprod.generic`. A correct answer gets `twoprod.correct`. The generator takes `first` (`a`), `times` (`b`), and `ones`, what the ones come to.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `split-rectangle` MUST give what the `tens` come to; then what the `ones` come to; and on the last step only, the answer, `x`. The app MUST describe the rectangle in words. It is not to scale.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the product with its value, or the first number added as many times; or when a visual shows it. This topic's visual MUST also count as showing the products of the tens and of the ones, and the sum of the two; and a visual on the order of operations as showing its product.
- **FR-005**: The visual component MUST be `two-digit-product`, with `a` and `b`, stepping through one question. `numbers.multiplying-two-digit-numbers` MUST come after `numbers.multiplication-tables` and `numbers.adding-two-digit-numbers`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Whole tens, two two-digit numbers, three-digit numbers, writing the numbers under each other, and stories are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

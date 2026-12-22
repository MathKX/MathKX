# Feature Specification: Multiplying Decimals

**Feature Branch**: `claude/topic-49`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 145, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places multiplying decimals in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `numbers.multiplying-decimals`, after `numbers.adding-decimals` and `numbers.multiplication`, with one lesson, three exercise families, and one self-check. It uses the decimal answers of [spec 061](../061-adding-decimals/spec.md).

## User Scenarios & Testing

### User Story 1 – A decimal times a number (Priority: P1)

A learner multiplies a number with tenths by a whole number, or by another number with tenths, and puts the point in the right place. 0.4 · 3 = 1.2, and 0.3 · 0.6 = 0.18.

**Acceptance Scenarios**:

1. **Given** the lesson "Multiplying decimals", **Then** it works tenths times a whole number, tenths times tenths, and two numbers above 1; explains how to place the point by counting decimals and by an estimate; and names the usual slips.
2. **Given** 1.2 · 1.4:
   - **When** the learner answers 1,68 or 1.68, **Then** the answer is correct in either language.
   - **When** the learner answers 16.8, **Then** the feedback says that tenths times tenths make hundredths.
   - **When** the learner answers 2.6, **Then** the feedback says that the numbers were added.
   - **When** the learner answers 1.08, **Then** the feedback says that not all the parts were multiplied.
   - **When** the learner answers 168, **Then** the feedback says that the point is in the wrong place.
3. **Given** 0.4 · 3, **When** the learner answers 0.12, **Then** the feedback says that ten tenths make 1 whole.
4. **Given** a question, **When** the learner asks for help, **Then** the help draws a rectangle with the two numbers as its sides, on squares with sides of 1; then cuts it into tenths or hundredths of a square; and only on its last step counts the parts and gives the product.

### Edge Cases

- Both numbers are from 0.2 to 5. The first has one decimal, and the second one or none. Neither is 1, because the answer would then be a number in the question.
- The sum of the two numbers is never also their product, as 1.5 + 3 = 1.5 · 3 = 4.5, so adding is never right.
- The families: tenths up to 1.9 times 2 to 5 (67 questions); tenths times tenths, both below 1 (64); and a number from 1.1 to 2.9 times one from 0.3 to 1.9 (288).
- A product may end in a zero, as 0.5 · 0.4 = 0.20. The help then says that the zero can be left out.
- The codes are judged in order: correct, joined or tenths, added, parts, point, and generic. A slip is recognised by its value. For 0.2 · 0.2, the sum and tenths called tenths are both 0.4, and the feedback is about tenths.

## Requirements

- **FR-001**: The content contract MUST register the question form `decimal-product`, $a \cdot b$, with generator `decimal-product@1`, validator `decimal-product-answer@1`, and codes `decprod.tenths`, `decprod.joined`, `decprod.added`, `decprod.parts`, `decprod.point`, and `decprod.generic`. A correct answer gets `decprod.correct`. The question gives `a` and `b` in hundredths. The generator takes `first`, `second`, and `secondPlaces`, 0 for a whole second number and 1 for tenths. An answer is read as in spec 061.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `decimal-area` MUST have three steps: the rectangle, `a` high and `b` wide; then `rows`, the tenths in `a`, and `columns`, the tenths in `b` or `b` itself when it is whole; and on the last step only, the `count` of the parts and the answer `x`, with `shorter` when `x` ends in a zero. The app MUST describe the figure in words, and draw the rectangle's edge so that its colour does not carry the meaning alone.
- **FR-004**: The visual component MUST be `decimal-product`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same two numbers, or writes their product, in either order, with or without a multiplication sign between brackets, with either decimal mark and any number equal to it, also as a fraction or a mixed number.
- **FR-006**: `numbers.multiplying-decimals` MUST come after `numbers.adding-decimals` and `numbers.multiplication`, and have three rungs, the families above.
- **FR-007**: The example of how to write a decimal answer, beside every decimal question, MUST be a number none of these questions can have as its answer. It is 40.25; it was 40.5 until [spec 067](../067-decimals-times-ten/spec.md), where 4.05 · 10 is 40.5.
- **FR-008**: Every new learner-visible text MUST exist in both release languages, with each language's decimal mark.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-008.

## Assumptions

- Hundredths as a factor, a whole number written first, multiplying by 0.1, 10, or 100, and dividing decimals are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

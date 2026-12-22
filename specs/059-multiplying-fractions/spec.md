# Feature Specification: Multiplying Fractions

**Feature Branch**: `claude/topic-45`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 141, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places multiplying fractions in years 6 to 8; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `numbers.multiplying-fractions`, after `numbers.fraction-of-a-number` and `numbers.equal-fractions`, with one lesson, three exercise families, and one self-check. It joins adding and subtracting fractions (specs 016 and 022).

## User Scenarios & Testing

### User Story 1 – A fraction times a fraction (Priority: P1)

A learner multiplies two fractions, and sees in a rectangle why the answer is a part of a part. $\frac{2}{3} \cdot \frac{4}{5} = \frac{8}{15}$: 2 of 3 columns, 4 of 5 rows, 8 of 15 parts.

**Acceptance Scenarios**:

1. **Given** the lesson "Multiplying fractions", **Then** it shows a third of a half, works $\frac{2}{3} \cdot \frac{4}{5}$ and $\frac{3}{4} \cdot \frac{2}{3}$, says that a simplified answer is right too, and says why the denominators are neither made the same nor added.
2. **Given** $\frac{2}{3} \cdot \frac{4}{5}$:
   - **When** the learner answers 8/15, or an equal fraction, **Then** the answer is correct.
   - **When** the learner answers 8, **Then** the feedback says that the answer is part of a whole.
   - **When** the learner answers 8/8, **Then** the feedback says that the denominators are multiplied too.
   - **When** the learner answers 6/8, **Then** the feedback names adding the numerators and the denominators.
   - **When** the learner answers 22/15, **Then** the feedback names the sum of the fractions.
   - **When** the learner answers 10/12 or 12/10, **Then** the feedback names multiplying crosswise.
3. **Given** a question, **When** the learner asks for help, **Then** the help shows a rectangle with the first fraction's columns shaded; then cuts it across into the second's rows, and counts all the parts; and only on its last step takes the rows and gives the product, simplified when it can be.

### Edge Cases

- Both fractions are proper and in lowest terms, with denominators from 2 to 8, so the figure can draw at most 64 parts.
- $\frac{1}{2} \cdot \frac{1}{2}$ is not asked: there, adding the denominators gives the right answer by chance.
- The families: both numerators 1 (48 questions); the first numerator 1 and the second above it (98); both above 1 (196).
- An answer need not be simplified. A slip is recognised by its value, simplified or not.
- The codes are judged in order: correct, a whole number, the parts added exactly as written, the denominators, the parts added, the sum, crosswise, and generic. So 2/6 for $\frac{1}{3} \cdot \frac{1}{3}$ is the parts added, and 1/3 the denominator kept. With numerators 2 and 2, 4 over the added denominators is both a sum and a product above the line; the feedback on the denominators is true of both.
- When both denominators are the same, keeping it, as 8/5 for $\frac{2}{5} \cdot \frac{4}{5}$, is a slip on the denominators.
- $\frac{1}{2} \cdot \frac{1}{3}$ and $\frac{1}{3} \cdot \frac{1}{2}$ are one question to a learner, for repeats and for the lesson gate.

## Requirements

- **FR-001**: The content contract MUST register the question form `fraction-product`, $\frac{a}{b} \cdot \frac{c}{d}$, with generator `fraction-product@1`, validator `fraction-product-answer@1`, and codes `fprod.count`, `fprod.denominators`, `fprod.parts`, `fprod.sum`, `fprod.crossed`, and `fprod.generic`. The generator takes `firstTop`, `first`, `secondTop`, and `second`, the numerator and denominator of each fraction, and enumerates by the first denominator and numerator, then the second's. A correct answer gets `fprod.correct`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, `c`, and `d`.
- **FR-003**: The representation `product-grid` MUST draw the `columns` and the `shaded` ones; then the `rows` and `all` the parts; then, on the last step only, the `chosen` rows, the parts `taken`, the product `x`, and its `lowest` terms when they differ. The parts taken MUST have a mark besides their colour, and the figure MUST be described in words. The service MUST supply every value; the learner app MUST only draw them.
- **FR-004**: The visual component MUST be `fraction-product`, with `a`, `b`, `c`, and `d`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same two fractions in either order, or writes the product in either order, or with the numbers brought together as $\frac{2 \cdot 4}{3 \cdot 5}$, with any fraction equal to its result.
- **FR-006**: `numbers.multiplying-fractions` MUST come after `numbers.fraction-of-a-number` and `numbers.equal-fractions` and have three rungs: both numerators 1; the first numerator 1; and any two.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Whole numbers times fractions, improper fractions, mixed numbers, simplifying before multiplying, and dividing fractions are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

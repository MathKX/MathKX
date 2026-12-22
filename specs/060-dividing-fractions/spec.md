# Feature Specification: Dividing Fractions

**Feature Branch**: `claude/topic-46`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 142, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places dividing fractions in years 7 to 9; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `numbers.dividing-fractions`, after `numbers.unlike-fractions` and `numbers.multiplying-fractions`, with one lesson, three exercise families, and one self-check. It joins adding, subtracting, and multiplying fractions (specs 016, 022, and 059).

## User Scenarios & Testing

### User Story 1 – A fraction divided by a fraction (Priority: P1)

A learner divides one fraction by another, and sees in two bars what the answer tells: how many times the second fits in the first. $\frac{3}{4} : \frac{2}{3} = \frac{9}{12} : \frac{8}{12} = \frac{9}{8}$.

**Acceptance Scenarios**:

1. **Given** the lesson "Dividing fractions", **Then** it works a whole answer, an answer above 1, and an answer below 1; shows that turning the second fraction over and multiplying gives the same, and why; and names the usual slips.
2. **Given** $\frac{3}{4} : \frac{2}{3}$:
   - **When** the learner answers 9/8, or an equal fraction, **Then** the answer is correct.
   - **When** the learner answers 6/12 or 1/2, **Then** the feedback says that this is the product.
   - **When** the learner answers 8/9, **Then** the feedback says that this answers $\frac{2}{3} : \frac{3}{4}$.
   - **When** the learner answers 3/2, **Then** the feedback says that only the numerators are divided, and that the parts differ in size.
3. **Given** $\frac{6}{7} : \frac{2}{7}$:
   - **When** the learner answers 3 or 6/2, **Then** the answer is correct.
   - **When** the learner answers 3/7, **Then** the feedback says that the denominator is not part of the answer.
4. **Given** a question, **When** the learner asks for help, **Then** the help shows both fractions on bars of the same length; then cuts both into the same equal parts, or says that they already are; and only on its last step brackets off how often the second fits, and divides one number of parts by the other, simplified when it can be.

### Edge Cases

- Both fractions are proper and in lowest terms, with denominators from 2 to 8 and a common denominator of at most 24, so the bars can show every part on a phone.
- The answer is never 1, and none of the numbers or fractions the help shows before its last step. So $\frac{3}{4} : \frac{1}{8} = 6$ is not asked, because the help writes $\frac{3}{4}$ as $\frac{6}{8}$, and neither is $\frac{1}{4} : \frac{1}{2} = \frac{1}{2}$. This leaves three whole answers: $\frac{6}{7} : \frac{2}{7}$, $\frac{6}{7} : \frac{3}{7}$, and $\frac{3}{4} : \frac{3}{8}$.
- The families: the same denominator (44 questions); one denominator goes into the other (32); and neither does (128). Together they are every question the first two rules allow.
- An answer need not be simplified, and a whole answer may be written alone or as a fraction. A slip is recognised by its value.
- The codes are judged in order: correct, the product, flipped, the numerators, the denominator kept, and generic. Only for $\frac{3}{4} : \frac{1}{2}$ do two of them, the product and the denominator kept, share a value.
- With the same denominator, dividing the numerators is the right method, so it is a slip only when the denominators differ.
- $\frac{3}{4} : \frac{2}{3}$ and $\frac{2}{3} : \frac{3}{4}$ are two questions.

## Requirements

- **FR-001**: The content contract MUST register the question form `fraction-quotient`, $\frac{a}{b} : \frac{c}{d}$, with generator `fraction-quotient@1`, validator `fraction-quotient-answer@1`, and codes `fquot.product`, `fquot.flipped`, `fquot.numerators`, `fquot.kept`, and `fquot.generic`. The generator takes `first` and `second`, the denominators, and `cuts`, into how many parts the least common denominator cuts each part of the first fraction, times the same for the second; it enumerates by the first denominator and numerator, then the second's. A correct answer gets `fquot.correct`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, `c`, and `d`.
- **FR-003**: The representation `quotient-bars` MUST draw `first` of `firstParts` and `second` of `secondParts`; then both with the common denominator, with `firstCut` and `secondCut`; then, on the last step only, the whole `times` the second fits, the parts left, `rest`, the quotient `x`, and its `lowest` terms when they differ. The figure MUST be described in words. The service MUST supply every value; the learner app MUST only draw them.
- **FR-004**: The visual component MUST be `fraction-quotient`, with `a`, `b`, `c`, and `d`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same two fractions in the same order, or writes the quotient, as a division, as one fraction over the other, or as the first times the second turned over, with any number equal to its result, as a fraction, a whole or mixed number, or an exact decimal.
- **FR-006**: `numbers.dividing-fractions` MUST come after `numbers.unlike-fractions` and `numbers.multiplying-fractions` and have three rungs: the same denominator; one denominator that goes into the other; and neither.
- **FR-007**: Every new learner-visible text MUST exist in both release languages, with each language's division sign.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Whole numbers divided by fractions, fractions divided by whole numbers, improper fractions, and mixed numbers are left for later topics.
- The help teaches equal parts. The lesson also shows the shorter way, turning the second fraction over, and the validator accepts either.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

# Feature Specification: Mixed numbers as fractions

**Feature Branch**: `claude/topic-56`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 152, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places mixed numbers in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `numbers.mixed-numbers-as-fractions`, after `numbers.adding-fractions` and `numbers.multiplication-tables`, with one lesson, three exercise families, and one self-check. It is answered with a fraction, as in [spec 016](../016-fractions/spec.md).

## User Scenarios & Testing

### User Story 1 – A mixed number as one fraction (Priority: P1)

A learner writes a mixed number as one fraction by turning its wholes into parts and adding the parts that are left: 2 3/4 is 8/4 + 3/4 = 11/4.

**Acceptance Scenarios**:

1. **Given** the lesson "Mixed numbers as fractions", **Then** it says that a mixed number is a sum; works one with one whole and one with two on bars; gives the calculation without a drawing; and names the usual slips.
2. **Given** 2 3/4:
   - **When** the learner answers 11/4, 22/8, or any equal fraction, **Then** the answer is correct.
   - **When** the learner answers 3/4, **Then** the feedback says that the wholes are missing.
   - **When** the learner answers 5/4 or 23/4, **Then** the feedback says what was done with the whole number, and that one whole is 4/4.
   - **When** the learner answers 6/4, **Then** the feedback says that a mixed number is a sum, not a product.
   - **When** the learner answers 8/4, **Then** the feedback says that 3/4 is missing.
   - **When** the learner answers 4/11, **Then** the feedback says that the fraction is upside down.
   - **When** the learner answers 11, **Then** the feedback asks for a fraction.
   - **When** the learner answers 2 3/4, **Then** the learner gets input guidance.
3. **Given** a question, **When** the learner asks for help, **Then** the help draws one bar for each whole and one for the fraction; then cuts every bar into parts; and only on its last step counts all the coloured parts and gives the fraction.
4. **Given** a screen reader, **When** a mixed number is read, **Then** its wholes are said apart from its numerator, as "2 and 3 quarters".

### Edge Cases

- A mixed number has 1 to 5 wholes and a proper fraction in lowest terms with a denominator from 2 to 10.
- The families: one whole, with 2 to 10 parts (31 questions); two or three wholes, with 2 to 6 parts (22); and two to five wholes, with 7 to 10 parts (80).
- The codes are judged in order: correct, count, rest, added, multiplied, joined, wholes, flipped, and generic. `added`, `multiplied`, and `joined` are recognised by the numbers written, and the others by value.
- With tenths, the digits set together are the right answer, as 2 3/10 = 23/10. With one whole, the numerator times the wholes is the fraction part, so the first family does not declare `multiplied`.

## Requirements

- **FR-001**: The content contract MUST register the question form `mixed-fraction`, with generator `mixed-fraction@1`, validator `mixed-fraction-answer@1`, and codes `mixed.count`, `mixed.rest`, `mixed.added`, `mixed.multiplied`, `mixed.joined`, `mixed.wholes`, `mixed.flipped`, and `mixed.generic`. A correct answer gets `mixed.correct`. The question gives the wholes `a` and the fraction `b/c`, never the answer. The generator takes `wholes` (`a`) and `bottom` (`c`). The validator's values give `a` as the mixed number the learner sees.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`.
- **FR-003**: The representation `mixed-bars` MUST have three steps: the `wholes`, `top` of the `parts` in one more bar, and the number, `mixed`; then the `cells` in each bar; and on the last step only, all the coloured parts, `count`, and the fraction `x`. The app MUST write how many parts are coloured beside each bar once they are cut, describe the figure in words, those numbers too, and give each coloured part an edge and a dot so that its colour does not carry the meaning alone.
- **FR-004**: The visual component MUST be `mixed-fraction`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it writes the mixed number, the sum it stands for, or the calculation of its parts, equal to a fraction or a division of the same value, with or without brackets; or has a visual of the same number.
- **FR-006**: `numbers.mixed-numbers-as-fractions` MUST come after `numbers.adding-fractions` and `numbers.multiplication-tables`, and have three rungs, the families above.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.
- **FR-008**: The service MUST write a mixed number with a no-break space after its wholes, which tells it from a number that only stands before a fraction. The app MUST say the two apart for a screen reader.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-008.

## Assumptions

- Fractions as mixed numbers, which need a new kind of answer, and calculating with mixed numbers are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

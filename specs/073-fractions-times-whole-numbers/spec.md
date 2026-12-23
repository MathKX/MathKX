# Feature Specification: A fraction times a whole number

**Feature Branch**: `claude/topic-59`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 155, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.fractions-times-whole-numbers`, after `numbers.adding-fractions` and `numbers.multiplication-tables`, with one lesson, three exercise families, and one self-check. It stands between adding fractions with the same denominator ([spec 016](../016-fractions/spec.md)) and multiplying two fractions ([spec 059](../059-multiplying-fractions/spec.md)).

## User Scenarios & Testing

### User Story 1 – The same fraction several times (Priority: P1)

A learner multiplies a fraction by a whole number, as 3 · 2/5 = 6/5, and sees that there are more parts, but that each is as large as before.

**Acceptance Scenarios**:

1. **Given** the lesson "Multiplying a fraction by a whole number", **Then** it adds the same fraction several times on bars; says to multiply only the numerator; gives the calculation without a drawing; says that the order does not matter; and names the usual slips.
2. **Given** 3 · 2/5:
   - **When** the learner answers 6/5, or any fraction equal to it, **Then** the answer is correct.
   - **When** the learner answers 6, **Then** the feedback says that it is the number of parts.
   - **When** the learner answers 6/15 or 2/15, **Then** the feedback says that the denominator was multiplied, with the numerator or alone.
   - **When** the learner answers 5/5 or 17/5, **Then** the feedback says that 3 was added to the numerator, or to the fraction.
3. **Given** a question, **When** the learner asks for help, **Then** the help draws the fraction on as many bars as the whole number; then counts the coloured parts bar by bar; and only on its last step gives the product, in lowest terms too when that is another fraction.

### Edge Cases

- The whole number is from 2 to 6 and comes first. The fraction is less than 1, in lowest terms, with a denominator up to 10.
- A product that is a whole number, as 3 · 2/3, is not asked: the help would show the answer before its last step.
- 2 · 2/5 is not asked: 2 + 2 is also 4, so adding gives the right answer by chance.
- The families: a numerator of 1 (37 questions); 2 or 3 times a fraction with a greater numerator (39); and 4 to 6 times one (60).
- The codes are judged in order: correct, count, both, denominator, added, sum, flipped, and generic. `added` and `count` are recognised by the numbers written, and the others by value, so the fraction itself, 2/5, is `both`, and 3 for 2 · 1/6 is `flipped`.

## Requirements

- **FR-001**: The content contract MUST register the question form `fraction-times`, `a · b/c`, with generator `fraction-times@1`, validator `fraction-times-answer@1`, and codes `ftimes.count`, `ftimes.both`, `ftimes.denominator`, `ftimes.added`, `ftimes.sum`, `ftimes.flipped`, and `ftimes.generic`. A correct answer gets `ftimes.correct`. Every fraction equal to the answer MUST be correct. The generator takes `times` (`a`), `top` (`b`), and `bottom` (`c`).
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`.
- **FR-003**: The representation `repeated-bars` MUST have three steps: `top` of the `parts` of each of `times` bars; then the coloured parts after each bar, `counts`, and in all, `count`; and on the last step only, the product `x`, and `lowest` when it can be simplified. The app MUST describe the figure in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the product, in either order, as a repeated sum, or with the numbers brought together over the denominator, equal to its value; or has a visual of the same product, or of the fraction added to itself for a product by 2. This topic's visual MUST also count for that sum, for the product in lowest terms, and for the whole numbers it multiplies to count the parts.
- **FR-005**: The visual component MUST be `fraction-times`, with `a`, `b`, and `c`, stepping through one question. `numbers.fractions-times-whole-numbers` MUST come after `numbers.adding-fractions` and `numbers.multiplication-tables`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-006.

## Assumptions

- `numbers.multiplying-fractions` keeps the prerequisites it has.
- Products that are whole numbers, mixed numbers, and answers written as mixed numbers are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

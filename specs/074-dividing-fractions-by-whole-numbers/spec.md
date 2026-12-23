# Feature Specification: A fraction divided by a whole number

**Feature Branch**: `claude/topic-60`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 156, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.dividing-fractions-by-whole-numbers`, after `numbers.division` and `numbers.fractions-times-whole-numbers`, with one lesson, three exercise families, and one self-check. It stands between multiplying a fraction by a whole number ([spec 073](../073-fractions-times-whole-numbers/spec.md)) and dividing two fractions ([spec 060](../060-dividing-fractions/spec.md)).

## User Scenarios & Testing

### User Story 1 – Sharing a part of something (Priority: P1)

A learner divides a fraction by a whole number, as 6/7 : 3 = 2/7 or 3/4 : 2 = 3/8, and sees whether the parts can be shared as they are or must be cut.

**Acceptance Scenarios**:

1. **Given** the lesson "Dividing a fraction by a whole number", **Then** it shares parts that go evenly; cuts parts that do not; says to multiply the denominator; gives the calculation without a drawing; and names the usual slips.
2. **Given** 3/4 : 2:
   - **When** the learner answers 3/8, or any fraction equal to it, **Then** the answer is correct.
   - **When** the learner answers 3, **Then** the feedback asks how large the parts are.
   - **When** the learner answers 6/4 or 6/8, **Then** the feedback says that this is more than 3/4, or as much.
   - **When** the learner answers 1/4 or 3/6, **Then** the feedback says that 2 was taken from the numerator, or added to the denominator.
3. **Given** a question, **When** the learner asks for help, **Then** the help draws the fraction on a rectangle; then shares its columns, or cuts them across; and only on its last step marks one share and gives the quotient, in lowest terms too when that is another fraction.

### Edge Cases

- The fraction is less than 1, in lowest terms, with a denominator up to 10. The whole number is from 2 to 5.
- 1/2 : 2 is not asked: 2 + 2 is also 2 · 2, so adding gives the right denominator by chance. Four parts divided by 2 are not asked: 4 − 2 is also 4 : 2.
- The families: a whole number that goes into the numerator (21 questions); a numerator of 1 (35); and a greater numerator the whole number does not go into (64).
- The codes are judged in order: correct, count, multiplied, same, subtracted, added, flipped, and generic. `count`, `subtracted`, and `added` are recognised by the numbers written, and the others by value. A numerator taken to 0 or below, as 0/3 for 2/3 : 2, is `subtracted` too. A whole number and the same number over 1 get the same code.

## Requirements

- **FR-001**: The content contract MUST register the question form `fraction-share`, `a/b : c`, with generator `fraction-share@1`, validator `fraction-share-answer@1`, and codes `fshare.count`, `fshare.multiplied`, `fshare.same`, `fshare.subtracted`, `fshare.added`, `fshare.flipped`, and `fshare.generic`. A correct answer gets `fshare.correct`. Every fraction equal to the answer MUST be correct. The generator takes `top` (`a`), `bottom` (`b`), `shares` (`c`), and `cut`, 1 when `c` does not go into `a`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`.
- **FR-003**: The representation `shared-grid` MUST have three steps: `shaded` of `columns` columns, to be divided into `shares`; then either `group`, the columns in each share, or `all`, the parts there are when every column is cut across; and on the last step only, `taken`, the parts in one share, the quotient `x`, and `lowest` when it can be simplified. The app MUST describe the figure in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the division, the fraction times one of the shares, or the numbers brought together, equal to its value, or the shares put together again equal to the fraction; or has a visual of the same division, or of a multiplication that gives it. This topic's visual MUST also count for the multiplication that undoes the division, for the fraction times one of the shares, for the quotient in lowest terms, and for the whole numbers it divides or multiplies on the way.
- **FR-005**: The visual component MUST be `fraction-share`, with `a`, `b`, and `c`, stepping through one question. `numbers.dividing-fractions-by-whole-numbers` MUST come after `numbers.division` and `numbers.fractions-times-whole-numbers`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-006.

## Assumptions

- `numbers.dividing-fractions` keeps the prerequisites it has.
- A whole number divided by a fraction, and mixed numbers, are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

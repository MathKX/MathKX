# Feature Specification: Simplifying fractions

**Feature Branch**: `claude/topic-58`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 154, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places simplifying in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.simplifying-fractions`, after `numbers.equal-fractions` and `numbers.factors-and-multiples`, with one lesson, three exercise families, and one self-check. [Spec 016](../016-fractions/spec.md) asks for a numerator over a denominator it gives, as 6/8 = ?/4; here the learner finds what to divide by, and when the fraction is finished. It is the first topic where only the fraction in lowest terms is right.

## User Scenarios & Testing

### User Story 1 – A fraction in lowest terms (Priority: P1)

A learner simplifies a fraction as far as possible by dividing its numerator and denominator by their greatest common factor: 8/12 is 2/3, since 4 goes into both.

**Acceptance Scenarios**:

1. **Given** the lesson "Simplifying fractions", **Then** it joins the parts of one fraction on a bar; simplifies one fraction in two steps and in one; says when a fraction is in lowest terms; gives the calculation without a drawing; and names the usual slips.
2. **Given** 8/12:
   - **When** the learner answers 2/3, **Then** the answer is correct.
   - **When** the learner answers 4/6, **Then** the feedback says that it is worth as much, but can be simplified further.
   - **When** the learner answers 8/12 or 16/24, **Then** the feedback says that it is not simplified yet.
   - **When** the learner answers 4, a common factor, **Then** the feedback says to divide both numbers by it, and to go on until only 1 goes into both.
   - **When** the learner answers 2/12, 4/3, 4/8, or 3/2, **Then** the feedback says that only one number was divided, that they were divided by different numbers, that a number was subtracted, or that the fraction is upside down.
3. **Given** a question, **Then** the text by the answer field says to simplify as far as possible, since 8/12 = ? alone does not.
4. **Given** a question, **When** the learner asks for help, **Then** the help draws the fraction on a bar; then names the greatest common factor and gathers the parts in groups of it; and only on its last step makes each group one part and gives the answer.

### Edge Cases

- A fraction is less than 1, has at most 36 parts, and has a greatest common factor from 2 to 12.
- The families: a factor of 2 or 3, with up to 20 parts (42 questions); of 4 to 6, with up to 36 (55); and of 7 to 12, with up to 36 (28).
- The codes are judged in order: correct, partly and kept, factor, oneSide, flipped, different, subtracted, and generic. `partly`, `kept`, and `flipped` are recognised by value, and the others by the numbers written. A slip counts only with a common factor of the two numbers. A whole number is a common factor first, and then the fraction upside down, as 3 for 8/24.
- 8/4 for 8/16 is both upside down and divided on one side; it is named by the numerator the learner kept.
- With a factor of 2 or 3 there is only one number to divide by, so the first family cannot give `different`. It can give `partly`, as 4/6 for 6/9.

## Requirements

- **FR-001**: The content contract MUST register the question form `simplify-fraction`, with generator `simplify-fraction@1`, validator `simplify-fraction-answer@1`, and codes `simp.partly`, `simp.kept`, `simp.factor`, `simp.oneSide`, `simp.flipped`, `simp.different`, `simp.subtracted`, and `simp.generic`. A correct answer gets `simp.correct`. Only the fraction in lowest terms MUST be correct, and a fixed question's answer MUST be its own fraction in lowest terms. The generator takes `factor`, the greatest common factor, and `bottom` (`b`).
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `joined-bar` MUST have three steps: `coloured` of the `parts` of a bar; then the size of each `group`, the greatest common factor; and on the last step only, `top` of the `bottom` parts of a bar of the same length, and the answer `x`. The app MUST describe the figure in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the fraction, or both its numbers divided by the same number, equal to the answer; or has a visual whose working writes both fractions. That holds for this topic's own visual, and for those that simplify an answer or a part of a price, or cut a fraction into more parts. This topic's visual MUST also count for a question of spec 016 on the same two fractions, and for the greatest common factor of the fraction's two numbers.
- **FR-005**: The visual component MUST be `simplify-fraction`, with `a` and `b`, stepping through one question. `numbers.simplifying-fractions` MUST come after `numbers.equal-fractions` and `numbers.factors-and-multiples`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-006.

## Assumptions

- The other fraction topics still accept every equal fraction, as spec 016 decided.
- Fractions above 1, fractions already in lowest terms, and cancelling before multiplying are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

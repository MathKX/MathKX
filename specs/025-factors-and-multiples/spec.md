# Feature Specification: Common Factors and Multiples

**Feature Branch**: `claude/factors-and-multiples`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green.
- [Spec 020](../020-multiplication-and-division/spec.md): the times tables and division, which listing factors and multiples builds on.
- [Spec 022](../022-unlike-fractions/spec.md): fractions with different denominators, where the least common multiple is the least common denominator.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places common factors and multiples in years 6 to 8; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-18, so this ships as a draft before the educator review.

One new skill, `numbers.factors-and-multiples`, after `numbers.division`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The least common multiple (Priority: P1)

A learner finds the least common multiple of 4 and 6 by listing the multiples of each and finding the smallest number in both lists: 12.

**Acceptance Scenarios**:

1. **Given** the lesson "Common factors and multiples", **Then** it lists the multiples of 4 and of 6, and shows that 12 and 24 are in both, and that 12 is the least.
2. **Given** the least common multiple of 4 and 6:
   - **When** the learner answers 12, **Then** the answer is correct.
   - **When** the learner answers 24, **Then** the feedback names the product as a common multiple that is not the least.
   - **When** the learner answers 2, **Then** the feedback names the greatest common factor instead.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help lists the multiples of $a$, then of $b$, each up to $a \cdot b$, and only on its last step marks the numbers in both and the answer.

### User Story 2 – The greatest common factor (Priority: P1)

A learner finds the greatest common factor of 12 and 18 by listing the factors of each and finding the largest number in both lists: 6.

**Acceptance Scenarios**:

1. **Given** the lesson, **Then** it lists the factors of 12 and of 18, and shows how the greatest common factor simplifies a fraction: $\frac{8}{20} = \frac{2}{5}$.
2. **Given** the greatest common factor of 12 and 18:
   - **When** the learner answers 3, **Then** the feedback names a common factor that is not the greatest.
   - **When** the learner answers 36, **Then** the feedback names the least common multiple instead.

### Edge Cases

- $a < b$, so each pair is asked once.
- The greatest common factor is asked only of numbers with a common factor other than 1, so the answer is never 1 alone.
- The least common multiple of two numbers with no common factor is their product, and the answer is then correct, not the product slip.
- The lists of multiples run to $a \cdot b$, which always holds the answer, so they reach it without singling it out.
- A question is written in words, not as `gcd(a, b)`, which few learners at this age know; the service's prompt keeps the short name.

## Requirements

- **FR-001**: The content contract MUST register two question forms, each with a generator, a validator, and its codes:
  - `common-factor`, the greatest common factor of $a$ and $b$: generator `common-factor@1`, validator `common-factor-answer@1`, codes `gcd.multiple` (the least common multiple), `gcd.notLargest` (a common factor less than the answer), and `gcd.generic`.
  - `common-multiple`, the least common multiple of $a$ and $b$: generator `common-multiple@1`, validator `common-multiple-answer@1`, codes `lcm.product` ($a \cdot b$), `lcm.factor` (the greatest common factor), `lcm.notLeast` (a common multiple greater than the answer), and `lcm.generic`.
  - Each generator takes `first` ($a$) and `second` ($b$), and enumerates $a$, then $b$, ascending. Each validator takes a whole number, and a correct answer gets the code `.correct` of its prefix.
- **FR-002**: For `common-factor`, $2 \le a < b \le 60$ and $a$ and $b$ MUST have a common factor other than 1. For `common-multiple`, $2 \le a < b \le 12$, so each list has at most 12 numbers.
- **FR-003**: The representation `common-lists` MUST serve both forms. The service MUST supply the lists and the numbers they belong to and, on the last step only, the numbers in both and the answer; the learner app MUST only write them, and a screen reader MUST hear which numbers are in both and which is the answer.
- **FR-004**: The visual components MUST be `common-factor` and `common-multiple`, each with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual for the same question, or when it writes both lists: every factor of $a$ and of $b$, or the multiples of each from the number itself far enough to reach the answer.
- **FR-006**: `numbers.factors-and-multiples` MUST come after `numbers.division`, and have three rungs: the least common multiple ($a$ and $b$ 2 to 10), the greatest common factor ($a$ and $b$ 2 to 30), and the greatest common factor ($a$ and $b$ 2 to 60).
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Prime factorization is left out: listing factors and multiples is the method of the years this places the topic in.
- Each form has its own code prefix, since a misconception code belongs to one validator.
- The lesson gate reads mathematics and visuals, not words, so the lesson states answers in words only for its own visuals' and lists' numbers.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

# Feature Specification: Putting numbers in expressions

**Feature Branch**: `claude/topic-37`
**Created**: 2026-12-20
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 132, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places putting numbers in expressions in years 6 to 8; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-20, so this ships as a draft before the educator review.

One new skill, `algebra.substitution`, after `numbers.order-of-operations`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Putting a number in an expression (Priority: P1)

A learner finds the value of an expression $a x + b$ when $x$ is a given number. A number written right in front of a letter means multiply, so $3x$ is $3 \cdot x$. The learner swaps $x$ for the number, multiplies first, and then adds: $3x + 2$ with $x = 4$ is $3 \cdot 4 + 2 = 12 + 2 = 14$.

**Acceptance Scenarios**:

1. **Given** the lesson "Sette inn tall i uttrykk" / "Putting numbers in expressions", **Then** it says that $3x$ means $3 \cdot x$, works $3x + 2$ with $x = 4$ and $5x + 1$ with $x = 3$, each with its working, and warns against reading $3x$ with $x = 4$ as 34 or as $3 + 4$.
2. **Given** the expression $3x + 2$ with $x = 4$:
   - **When** the learner answers 14, **Then** the answer is correct.
   - **When** the learner answers 34 or 36, **Then** the feedback names the numbers written side by side.
   - **When** the learner answers 9, **Then** the feedback names the three numbers added.
   - **When** the learner answers 12, **Then** the feedback names the product without the constant.
3. **Given** a question, **When** the learner asks for help, **Then** the help writes the expression with $x$ swapped for its value, marked, then the product worked first, and only on its last step the sum, the value.

### Edge Cases

- The coefficient $a$ is a whole number from 2 to 10, the constant $b$ from 1 to 50, and the value $c$ of $x$ from 2 to 10. The value $a \cdot c + b$ is then larger than $a$, $b$, $c$, and $a \cdot c$, so no step before the last names it.
- The codes are judged in order: correct, side by side, the three added, the product. When $a = c = 2$, the three added, $2 + b + 2$, is the value itself and is correct.
- The answer is a whole number with no unit.
- The question is written $a x + b = ?$, then "når" / "when", then $x = c$, as two expressions with the word between, so a phone can break the line between them.

## Requirements

- **FR-001**: The content contract MUST register the question form `substitution`, the value of $a \cdot x + b$ when $x = c$, with generator `substitution@1`, validator `substitution-answer@1`, and codes `subst.joined` (the coefficient and the value written side by side, with or without the constant), `subst.added` (the three numbers added), `subst.product` (the product without the constant), and `subst.generic`. The generator takes `coefficient`, `constant`, and `value`, enumerated in that order. A correct answer gets `subst.correct`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give $a$, $b$, and $c$.
- **FR-003**: The representation `substitute-steps` MUST write the expression, then the expression with $x$ swapped for its value, from `coefficient`, `constant`, and `value`; then the product worked first, `product`; then, on the last step only, the value `x`. The value swapped in MUST be marked by more than colour. The service MUST supply every value; the learner app MUST only write them.
- **FR-004**: The visual component MUST be `substitution`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same expression and value, or writes the calculation with its result: the value in place of $x$, as $3 \cdot 4 + 2 = 14$, with the factors and the terms either way round; the product added to the constant, as $12 + 2 = 14$; or the expression itself, as $3x + 2 = 14$.
- **FR-006**: `algebra.substitution` MUST come after `numbers.order-of-operations` and have three rungs: a coefficient and a value up to 5 with a constant up to 10, a coefficient and a value up to 9 with a constant up to 20, and a coefficient and a value up to 10 with a constant up to 50.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only expressions $a x + b$ with whole positive numbers. Subtraction, negative values, brackets, two letters, and expressions such as $x^2$ are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

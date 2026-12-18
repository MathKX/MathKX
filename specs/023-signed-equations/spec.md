# Feature Specification: Equations with Negative Numbers

**Feature Branch**: `claude/signed-equations`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green.
- [Spec 011](../011-two-step-equations/spec.md): two-step equations $ax + c = b$ with positive numbers, solved on a balance, which this extends below zero.
- [Spec 021](../021-multiplying-negative-numbers/spec.md): the four operations with negative numbers, and the placeholder `algebra.linear-equations` it kept its place before.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places solving linear equations with negative numbers in years 8 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-18, so this ships as a draft before the educator review.

One lesson, three exercise families, and one self-check for the skill `algebra.linear-equations`, which was a placeholder after `algebra.both-sides-equations` (spec 012) and `numbers.integer-operations` (spec 021).

## User Scenarios & Testing

### User Story 1 – Undo a sum or a difference (Priority: P1)

A learner solves $x + 7 = 3$ and $x − 4 = −9$, where the answer is negative or the equation has a negative number.

**Acceptance Scenarios**:

1. **Given** the lesson "Equations with negative numbers", **Then** it shows that the same operation on both sides keeps an equation true, and solves $x + 7 = 3$ by taking 7 away on both sides.
2. **Given** $x + 7 = 3$:
   - **When** the learner answers −4, with a hyphen or a minus sign, **Then** the answer is correct.
   - **When** the learner answers 4 or 10, **Then** the feedback names the likely slip: the wrong sign, or undoing $+ 7$ by adding 7.
3. **Given** an equation, **When** the learner asks for visual help, **Then** the help writes the equation, then the equation after the same operation on both sides, with the operation written beside it, and only on its last step $x$ and its value.

### User Story 2 – Undo a product (Priority: P1)

A learner solves $−3x = 12$ by dividing both sides by −3.

**Acceptance Scenarios**:

1. **Given** the lesson, **Then** it solves $−3x = 12$ and says why dividing by a negative number turns the sign.
2. **Given** $−3x = 12$:
   - **When** the learner answers −4, **Then** the answer is correct.
   - **When** the learner answers 4 or −36, **Then** the feedback names the wrong sign, or multiplying instead of dividing.

### User Story 3 – Two steps (Priority: P2)

A learner solves $2x − 5 = −11$: first the sum, then the product.

**Acceptance Scenarios**:

1. **Given** the lesson, **Then** it solves $2x − 5 = −11$ in two steps, and the self-check asks equations the lesson does not solve.
2. **Given** $2x + 4 = −10$, **When** the learner answers −9, which divides before undoing $+ 4$ ($−10 : 2 − 4$), **Then** the feedback names the order of the steps.

### Edge Cases

- The equation is written as mathematics writes it: $x$ for $1x$, $−x$ for $−1x$, $x − 4$ for $x + (−4)$, and no $+ 0$.
- An equation with only positive numbers and a positive answer belongs to spec 011, so each question has a negative number in it or a negative answer.
- $x = 0$ is never the answer, and $x = c$ with nothing to undo is never asked.
- When a slip fits two codes, the first in FR-001's order wins.

## Requirements

### Functional Requirements

- **FR-001**: The content contract MUST register the question form `signed-equation`, $ax + c = b$, with:
  - A generator, `signed-equation@1`, with the parameters `factor` ($a$), `addend` ($c$), and `unknown` ($x$), which gives $b = ax + c$. It enumerates $a$, then $c$, then $x$, ascending, and keeps the questions with $a \ne 0$, $x \ne 0$, not both $a = 1$ and $c = 0$, and a negative number among $a$, $c$, $x$, and $b$. Its constraint `two-operations` keeps only those with $a \ne 1$ and $c \ne 0$. Each definition's enumeration is built once.
  - A validator, `signed-equation-answer@1`, which takes a whole number, perhaps negative, and emits one code, in this precedence: correct; `sign` ($−x$); `addend` ($c$ undone the wrong way, $(b + c) : a$); `multiplied` ($(b − c) · a$); `order` (divided first, $b : a − c$); `generic`. The codes start with `lineq.`.
- **FR-002**: $a$ MUST lie within −10 to 10, $c$ within −20 to 20, and $x$ within −10 to 10, so every number fits a phone.
- **FR-003**: The representation `inverse-steps` MUST serve the form. The service MUST supply each equation of the working and each operation done on both sides; the learner app MUST only write them. Until the last step, no visual names the answer.
- **FR-004**: The visual component MUST be `signed-equation`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it writes the equation and then $x$ and its value, perhaps with the equation $ax = b − c$ between, before another equation begins (an equation with $x$ on both sides begins another); or when it has a visual for the same equation, or for one whose working passes through $ax = b$.
- **FR-006**: `algebra.linear-equations` MUST keep its place after `numbers.integer-operations` and `algebra.both-sides-equations`, and have three rungs: $x + c = b$ (`factor` 1 to 1), $ax = b$ (`addend` 0 to 0), and $ax + c = b$ with the constraint `two-operations`, so the third rung never asks a one-step equation.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- The help writes equations rather than drawing a balance, since a balance cannot hold a negative weight. The operation beside each line, as in "| + 5", is common in Norwegian schools; no educator has judged it.
- This spec has no $x$ on both sides, but keeps the place spec 012 gave the skill after the both-sides equations: a learner meets negative numbers in equations after the balance has shown every move.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

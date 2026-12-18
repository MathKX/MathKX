# Feature Specification: Order of Operations

**Feature Branch**: `claude/order-of-operations`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green.
- [Spec 020](../020-multiplication-and-division/spec.md): the times tables, which every product here comes from.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the order of operations in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-18, so this ships as a draft before the educator review.

One new skill, `numbers.order-of-operations`, after `numbers.multiplication-tables`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Times before plus (Priority: P1)

A learner works out $3 + 4 \cdot 2$ as $3 + 8 = 11$, not as $7 \cdot 2 = 14$.

**Acceptance Scenarios**:

1. **Given** the lesson "Order of operations", **Then** it shows that times comes before plus and minus, and why: $3 + 4 \cdot 2$ is 3 and four twos.
2. **Given** $3 + 4 \cdot 2$:
   - **When** the learner answers 11, **Then** the answer is correct.
   - **When** the learner answers 14, **Then** the feedback names working from left to right.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help writes the question with the part worked first marked, then the question with that part replaced by its value, and only on its last step the answer.

### User Story 2 – Brackets first (Priority: P1)

A learner works out $(3 + 4) \cdot 2$ as $7 \cdot 2 = 14$.

**Acceptance Scenarios**:

1. **Given** the lesson, **Then** it shows that brackets come first, and that the same numbers with and without brackets give different answers.
2. **Given** $(3 + 4) \cdot 2$, **When** the learner answers 11, **Then** the feedback names leaving the brackets out.

### User Story 3 – Times before minus (Priority: P2)

A learner works out $20 − 4 \cdot 3$ as $20 − 12 = 8$.

**Acceptance Scenarios**:

1. **Given** $20 − 4 \cdot 3$, **When** the learner answers 48, **Then** the feedback names working from left to right.

### Edge Cases

- $c$ is at least 2, so working in the other order never gives the answer too.
- $a − b \cdot c$ is never below 0, so no negative numbers are needed.
- A screen reader says the brackets, since "3 plus 4 times 2" alone cannot tell $(3 + 4) \cdot 2$ from $3 + 4 \cdot 2$: in practice, in the self-check summary, and in My work.

## Requirements

- **FR-001**: The content contract MUST register three question forms, each with a generator, a validator, and its codes:
  - `plus-times`, $a + b \cdot c$: generator `plus-times@1`, validator `plus-times-answer@1`, codes `addtimes.leftToRight` ($(a + b) \cdot c$) and `addtimes.generic`.
  - `minus-times`, $a − b \cdot c$: generator `minus-times@1`, validator `minus-times-answer@1`, codes `subtimes.leftToRight` ($(a − b) \cdot c$) and `subtimes.generic`.
  - `brackets-times`, $(a + b) \cdot c$: generator `brackets-times@1`, validator `brackets-times-answer@1`, codes `brackets.ignored` ($a + b \cdot c$) and `brackets.generic`.
  - Each generator takes `first` ($a$), `second` ($b$), and `third` ($c$), and enumerates $a$, then $b$, then $c$, ascending. Each validator takes a whole number, and a correct answer gets the code `.correct` of its prefix.
- **FR-002**: $a$ MUST lie within 1 to 50, $b$ within 1 to 10, and $c$ within 2 to 10, so no pool exceeds 4500 questions, which the service covers within its seeds. $a − b \cdot c$ MUST NOT be below 0, and in $(a + b) \cdot c$ the sum $a + b$ MUST be at most 10, so every product comes from the times tables.
- **FR-003**: The representation `order-steps` MUST serve all three forms. The service MUST supply the value of the part worked first and, on the last step only, the answer; the learner app MUST only write them.
- **FR-004**: The visual components MUST be `plus-times`, `minus-times`, and `brackets-times`, each with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when one line writes the question and its value, as in $3 + 4 \cdot 2 = 3 + 8 = 11$; or when it has a visual for the same question.
- **FR-006**: `numbers.order-of-operations` MUST come after `numbers.multiplication-tables`, and have three rungs: $a + b \cdot c$ ($a$ 1 to 20, $b$ and $c$ 2 to 10), $(a + b) \cdot c$ ($a$ and $b$ 1 to 10, $c$ 2 to 10), and $a − b \cdot c$ ($a$ 1 to 50, $b$ and $c$ 2 to 10).
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Division and powers are left out: the three forms cover the slip learners make most, working from left to right.
- Each form has its own code prefix, since a misconception code belongs to one validator.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

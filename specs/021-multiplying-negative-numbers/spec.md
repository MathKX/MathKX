# Feature Specification: Multiplying and Dividing Negative Numbers

**Feature Branch**: `claude/integer-operations`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green.
- [Spec 015](../015-negative-numbers/spec.md): negative numbers, written and read the same way here, and the placeholder `numbers.integer-operations` it left for this.
- [Spec 020](../020-multiplication-and-division/spec.md): multiplication and division of whole numbers, which this extends below zero.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the four operations with negative numbers in years 7 to 8, as spec 015 placed adding and subtracting them; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-18, so this ships as a draft before the educator review.

One lesson, three exercise families, and one self-check for the skill `numbers.integer-operations`, which spec 015 left as a placeholder.

## User Scenarios & Testing

### User Story 1 – Multiply with a negative number (Priority: P1)

A learner works out $3 · (−4)$, $−3 · 4$, and $−3 · (−4)$, and can say why the last is positive.

**Acceptance Scenarios**:

1. **Given** the lesson "Multiplying and dividing negative numbers", **Then** it shows $3 · (−4)$ as $(−4) + (−4) + (−4)$, turns $−3 · 4$ round to $4 · (−3)$, and finds $−2 · (−3)$ from a pattern of products, each with a visual the learner steps through.
2. **Given** $3 · (−4)$:
   - **When** the learner answers −12, with a hyphen or a minus sign, **Then** the answer is correct.
   - **When** the learner answers 12, −1, −8, or another wrong number, **Then** the feedback names the likely slip: the wrong sign, adding instead of multiplying, one factor too many or too few, or a general hint.
3. **Given** a product, **When** the learner asks for visual help, **Then** a list of products counts down one factor from 2, past 0, to the factor asked about. The first step shows products the learner knows, the second how they go on past 0, and only the last the answer.

### User Story 2 – Divide with a negative number (Priority: P1)

A learner works out $−12 : 3$ and $20 : (−4)$ as multiplication turned round.

**Acceptance Scenarios**:

1. **Given** $−12 : 3$, **When** the learner answers −4, **Then** the answer is correct; **When** they answer 4, **Then** the feedback says the sign is wrong.
2. **Given** a division, **When** the learner asks for visual help, **Then** a table of signs shows which sign a product has. The first step asks which number times the divisor gives the number divided, the second marks the sign the answer must have, and only the last names the answer.

### User Story 3 – Check my understanding (Priority: P2)

1. **Given** the skill, **When** the learner chooses "Check my understanding", **Then** a four-question self-check runs as spec 006 describes.

### User Story 4 – The same for everyone (Priority: P1)

As in spec 015 US4: a negative number is written with a minus sign, in brackets after an operator, and read as "minus 3" in Norwegian and "negative 3" in English; the answer field accepts a minus sign on every device; the list of products and the table of signs are described in both languages, and never name the answer before the last step; a sign is never shown by colour alone.

### Edge Cases

- A factor of 0 gives 0 whatever the signs, and is never asked. Neither is a product of two positive numbers, which spec 020 asks.
- A divisor of 1 or −1 is never asked, nor a division with neither number negative.
- $−1 · 4$ is asked: the list then counts 2, 1, 0, and −1, and its second step adds no row.

## Requirements

### Functional Requirements

- **FR-001**: The content contract MUST register the question forms `signed-product` ($a · b$) and `signed-quotient` ($a : b$), with at least one negative number, and for each:
  - A generator, `signed-product@1` with the parameters `first` and `second`, and `signed-quotient@1` with `divisor` and `quotient`, which give $a$ = divisor · quotient and $b$ = divisor. Each enumerates its first parameter, then its second, ascending, and leaves out 0, a divisor of 1 or −1, and a question with no negative number.
  - A validator, `signed-product-answer@1` and `signed-quotient-answer@1`, which emits one code, in this precedence: correct; `sign` (the answer with the opposite sign); for a product `added` ($a + b$), for a division `multiplied` ($a · b$); for a product `factor` (off by one of the factors), for a division `divisor` (the divisor itself); `generic`. The codes start with `negtimes.` and `negdivide.`.
- **FR-002**: The numbers MUST lie within −10 to 10: each factor of a product, and the divisor and the answer of a division. The list of products then has at most 13 rows and fits a phone.
- **FR-003**: The representation `sign-pattern` MUST serve `signed-product`, and `sign-rule` MUST serve `signed-quotient`. The service MUST supply every row and every product, and the sign the answer must have; the learner app MUST only draw them. Until the last step, no visual names the answer.
- **FR-004**: The visual components MUST be `signed-product` and `signed-quotient`, each with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it writes the question's calculation and its result in one equality, on either side and perhaps with steps between, a product in either order and a division also as its product turned round; or when it has a visual that writes the same product or division.
- **FR-006**: `numbers.integer-operations` MUST come after `numbers.adding-negative-numbers` and `numbers.division`, keep its place before `algebra.linear-equations`, and have three rungs: a positive number times a negative one, a negative number times any, and division.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- The pattern of products is the reason the lesson gives for "a negative times a negative is positive". It is one of several; no educator has judged it.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

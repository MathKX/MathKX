# Feature Specification: Negative Numbers on the Number Line

**Feature Branch**: `claude/negative-numbers`
**Created**: 2026-12-17
**Status**: Draft
**Sources**:
- The owner, 2026-12-17: the content is too thin, and negative numbers come first.
- [Mathematics domains](../../docs/learning/mathematics-domains.md): negative numbers belong to "Numbers and arithmetic", and signed arithmetic supports solving equations.
- [Spec 002](../002-practice-flow/spec.md): practice and stepped help. [Spec 003](../003-lesson-rendering/spec.md): lessons and the answer notice. [Spec 006](../006-self-checks/spec.md) and [spec 013](../013-equation-checks/spec.md): self-checks of any form.
- DL-044: extended by the owner on 2026-12-17, so this ships as a draft before the educator review.

Two lessons, five exercise families, and two self-checks. The families share one generator, one validator, and one number line for each of the two operations, so another topic that adds or subtracts whole numbers needs content files only.

## User Scenarios & Testing

### User Story 1 – Go below zero (Priority: P1)

A learner meets negative numbers on the number line, and works out $3 − 5$, $−4 + 6$, and $−3 − 2$.

**Acceptance Scenarios**:

1. **Given** the lesson "Negative numbers on the number line", **When** the learner moves one step at a time from 3, **Then** the marker moves, and the calculation so far is written, such as $3 − 5 = −2$.
2. **Given** the skill "Negative numbers", **Then** it has three rungs: subtract to below zero, start below zero and add, and start below zero and subtract.
3. **Given** $3 − 5$:
   - **When** the learner answers −2, with a hyphen or a minus sign, **Then** the answer is correct.
   - **When** the learner answers 2, 8, −1, or another wrong number, **Then** the feedback names the likely slip: the wrong side of zero, the wrong direction, one step too many or too few, or a general hint.
4. **Given** a question, **When** the learner asks for visual help, **Then** the number line shows the start, then the steps in their direction, then the number the learner lands on. Only the last step names the answer.

### User Story 2 – Add and subtract a negative number (Priority: P1)

A learner works out $5 + (−3)$ and $4 − (−2)$, and can say which way to move and why.

**Acceptance Scenarios**:

1. **Given** the lesson "Adding and subtracting negative numbers", **Then** it shows why adding −3 is the same as subtracting 3, and why subtracting −2 is the same as adding 2, each with a number line the learner steps through.
2. **Given** the skill "Adding and subtracting negative numbers", **Then** it has two rungs, one for each.
3. **Given** $4 − (−2)$, **When** the learner answers 2, **Then** the feedback says the direction was wrong.

### User Story 3 – Check my understanding (Priority: P2)

1. **Given** either skill, **When** the learner chooses "Check my understanding", **Then** a four-question self-check runs as spec 006 describes, with each question written as in practice.

### User Story 4 – The same for everyone (Priority: P1)

As in spec 002:
- every control can be reached by keyboard, with a visible focus ring and a 44-pixel target;
- the number line is described in both release languages, and its description never names the number the steps land on before the last step;
- direction is shown by an arrow and said in words, not by colour;
- a minus sign can be typed on every device: a keyboard with digits only is not asked for when the answer can be negative;
- a negative number is written with a minus sign, in brackets after an operator, and read as "minus 3" in Norwegian and "negative 3" in English.

### Edge Cases

- $−4 + 4$ has the answer 0. Zero has no other side, so no answer to it gets "the wrong side of zero".
- Adding or subtracting 0 moves nothing, and is never asked.
- $0 − 5$: the answer 5 is both the wrong side of zero and the wrong direction. The side comes first.
- A number-line explorer that starts at 3 shows every $3 + n$ and $3 − n$ in its range, so it shows the answer to those questions (spec 003).

## Requirements

### Functional Requirements

- **FR-001**: The content contract MUST register the question forms `integer-sum` ($a + b$) and `integer-difference` ($a − b$), whose numbers may be negative, and for each:
  - A generator, `integer-sum@1` and `integer-difference@1`, with the parameters `first`, `second`, and `result`. It lists `a` ascending, then `b` ascending, leaves out $b = 0$, and keeps the result within its bounds.
  - A validator, `integer-sum-answer@1` and `integer-difference-answer@1`. It emits one code, in this precedence: correct, `sign` (the answer with the opposite sign), `direction` (subtracted instead of added, or the other way round), `droppedSign` (worked out without the minus signs of the numbers), `offByOne`, `generic`. The codes start with `sum.` and `diff.`.
- **FR-002**: The representation `number-line` MUST serve both forms, for a start, a change, and a result from −10 to 10. The service MUST supply every stop, and the learner app MUST only draw them. Until the step that names the answer, the line MUST leave out the number at the place the steps have reached.
- **FR-003**: The visual components MUST be `number-line-explorer` with `start`, and `number-line-sum` and `number-line-difference` with `a` and `b`.
- **FR-004**: A lesson MUST be taken to show the answer in any of these cases:
  - it writes the question's calculation and then its result, also with steps between, as in $5 + (−3) = 5 − 3 = 2$; a sum counts in either order;
  - it has a number-line visual for the same question;
  - it has an explorer that starts at `a`, and the question adds or subtracts a positive number.
- **FR-005**: An answer MUST be read the same with a hyphen, a minus sign (U+2212), or an en dash before the digits. Input guidance that an earlier version gave for such a number MUST stay input guidance when guest work is imported.
- **FR-006**: There MUST be two skills, each with a lesson and a four-question self-check:
  - `numbers.negative-numbers`, after `numbers.addition-within-20`;
  - `numbers.adding-negative-numbers`, after `numbers.negative-numbers`, and before `numbers.integer-operations`.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all five families with number-line help, and take both self-checks, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Multiplying and dividing negative numbers come later, under `numbers.integer-operations`.
- The numbers stay within −10 to 10, so the whole number line fits on a phone.
- Both lessons, their practice, and their checks are drafts. They have not been compared with a curriculum, and the educator review is still owed.

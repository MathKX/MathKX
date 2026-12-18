# Feature Specification: Rounding

**Feature Branch**: `claude/rounding`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green.
- [Spec 015](../015-negative-numbers/spec.md): the number line, which the working here draws between two tens or two hundreds.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places rounding to the nearest ten and hundred in years 3 to 5; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-18, so this ships as a draft before the educator review.

One new skill, `numbers.rounding`, after `numbers.addition-within-20` (after `numbers.place-value` since [spec 027](../027-place-value/spec.md)), with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The nearest ten (Priority: P1)

A learner rounds 347 to the nearest ten by finding the two tens it lies between, 340 and 350, and seeing that it is nearer to 350.

**Acceptance Scenarios**:

1. **Given** the lesson "Rounding", **Then** it steps through 347 on a number line from 340 to 350, with halfway, 345, marked, and states that a number exactly halfway rounds up.
2. **Given** 347 to the nearest ten:
   - **When** the learner answers 350, **Then** the answer is correct.
   - **When** the learner answers 340, **Then** the feedback names the other of the two nearest tens.
   - **When** the learner answers 300, **Then** the feedback names rounding to another place.
3. **Given** 65 to the nearest ten, **When** the learner answers 60, **Then** the feedback says that halfway rounds up.
4. **Given** a question, **When** the learner asks for visual help, **Then** the help draws the line between the two tens with the number on it, then marks halfway, and only on its last step marks the answer with an arrow from the number to it.

### User Story 2 – The nearest hundred (Priority: P1)

A learner rounds 349 to the nearest hundred: it lies between 300 and 400, below 350, so it rounds to 300.

**Acceptance Scenarios**:

1. **Given** the lesson, **Then** it steps through 347 between 300 and 400, and warns against rounding in two steps, as 349 to 350 to 400.
2. **Given** 349 to the nearest hundred, **When** the learner answers 400, **Then** the feedback names rounding in two steps.

### Edge Cases

- $a$ is never a multiple of the place, so there is always something to round.
- A number exactly halfway rounds up: 345 to 350, 650 to 700.
- 999 to the nearest ten is 1000, which the answer field takes like any other whole number.
- A question is written in words, "Rund av 347 til nærmeste tier", with the place as a word, not a number; the service's prompt keeps the short name `round(347, 10)`.
- When rounding in two steps gives the same answer as rounding to the nearest hundred at once, the answer is correct; the code `round.chained` names only an answer that differs.

## Requirements

- **FR-001**: The content contract MUST register the question form `round`, $a$ rounded to the nearest $b$, with generator `round@1`, validator `round-answer@1`, and codes `round.half` (rounded down from exactly halfway), `round.chained` (rounded to the nearest ten, then that to the nearest hundred), `round.wrongWay` (the other of the two nearest multiples of the place), `round.place` (rounded to the other place), and `round.generic`. The generator takes `number` ($a$) and `digits`, the place $b = 10^{digits}$, and enumerates `digits`, then `number`, ascending. The validator takes a whole number, and a correct answer gets `round.correct`.
- **FR-002**: $b$ MUST be 10 or 100, and $b < a \le 999$ with $a$ no multiple of $b$. At most $2 \cdot 999$ questions.
- **FR-003**: The representation `rounding-line` MUST draw a number line from the multiple of the place below $a$ to the one above, `lower` and `upper`, with $a$ on it; then halfway, `half`; then, on the last step only, the answer `x`. The service MUST supply every number; the learner app MUST only draw them, and a screen reader MUST hear what each step has drawn.
- **FR-004**: The visual component MUST be `round`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual for the same question. The question is written in words, which the lesson gate does not read.
- **FR-006**: `numbers.rounding` MUST come after `numbers.addition-within-20` (since spec 027, after `numbers.place-value`), and have three rungs: two-digit numbers to the nearest ten (11 to 99), three-digit numbers to the nearest ten (101 to 999), and three-digit numbers to the nearest hundred (101 to 999).
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Rounding to the nearest thousand, and rounding decimals, are left for later: the curriculum places them after this.
- Halfway rounds up, the rule taught in Norwegian schools; banker's rounding is not used.
- The lesson gate reads mathematics and visuals, not words, so the lesson states answers in words only for its own visuals' numbers and its examples of slips, and the self-check asks none of them.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

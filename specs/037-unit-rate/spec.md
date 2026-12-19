# Feature Specification: Going through one

**Feature Branch**: `claude/topic-23`
**Created**: 2026-12-19
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 117, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places going through one in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-19, so this ships as a draft before the educator review.

One new skill, `numbers.unit-rate`, after `numbers.multiplication-tables` and `numbers.division`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Going through one (Priority: P1)

A learner is told what a number of tickets cost and asked what another number of them cost. They first find the price of one ticket by dividing, then multiply it by the number asked about: 3 tickets for 12 kr give $12 : 3 = 4$ kr each, so 5 tickets cost $5 \cdot 4 = 20$ kr.

**Acceptance Scenarios**:

1. **Given** the lesson "Gå veien om én" / "Going through one", **Then** it explains finding the price of one first, works 3 tickets for 12 kr then 5, and 4 for 36 kr then 7, each with its table, and says why adding the difference in number does not work.
2. **Given** 3 tickets for 12 kr, asked about 5:
   - **When** the learner answers 20, or 20 kr, **Then** the answer is correct.
   - **When** the learner answers 4, **Then** the feedback names the price of one ticket.
   - **When** the learner answers 60, **Then** the feedback names the whole price times the number.
   - **When** the learner answers 14, **Then** the feedback names the difference in number added to the price.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help shows a table of numbers and prices with the price asked about as "?", then adds a row for one ticket at its price, and only on its last step gives the price asked about.

### Edge Cases

- The number given is a whole number from 2 to 10, the price of one a whole number of kroner from 1 to 50, and the number asked about from 2 to 12 and never the number given, so neither the price of one nor the price given is ever the answer.
- The number asked about may be fewer than the number given, as 6 tickets for 30 kr and then 4; the price of one is found the same way.
- At 1 kr each, the price given with the difference in number added is the answer, as 3 tickets for 3 kr and then 5. A correct answer is judged first.
- The question and the help say tickets ("billetter"); the answer field says "Svar i kr" / "Answer in kr", and the answer is a whole number, which may be followed by kr, kr., or kroner but not by another unit.
- The English lesson and help write a division with ÷, the Norwegian with :.

## Requirements

- **FR-001**: The content contract MUST register the question form `unit-rate`, $a$ tickets for $b$ kr and the price of $c$ of them, with generator `unit-rate@1`, validator `unit-rate-answer@1`, and codes `rate.unit` (the price of one), `rate.times` (the price given times the number asked about), `rate.added` (the price given with the difference in number added), and `rate.generic`. The generator takes `count` ($a$), `price` (the price of one, so $b$ is `count · price`), and `asked` ($c$), enumerated in that order. A correct answer gets `rate.correct`.
- **FR-002**: $a$ MUST be from 2 to 10, $b : a$ a whole number from 1 to 50, and $c$ from 2 to 12 and not $a$. A fixed question and a lesson's visual both give $a$, $b$, and $c$.
- **FR-003**: The representation `rate-table` MUST show a table of numbers and prices from `count`, `price`, and `asked`; then a row for one at its price, `one`; then, on the last step only, the price asked about, `x`. The service MUST supply every value; the learner app MUST only write them, as a real table a screen reader reads by row and column.
- **FR-004**: The visual component MUST be `unit-rate`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same question, or writes the price of one with its result and then the price asked about with its result, as $12 : 3 = 4$ and $5 \cdot 4 = 20$.
- **FR-006**: `numbers.unit-rate` MUST come after `numbers.multiplication-tables` and `numbers.division` and have three rungs: up to 5 tickets at up to 10 kr each, up to 10 at up to 20 kr each, and up to 10 at from 10 to 50 kr each.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only tickets and whole kroner. Other things, other units, prices of one that are not whole, and proportion written as a ratio are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

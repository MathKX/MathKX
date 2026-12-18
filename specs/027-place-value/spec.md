# Feature Specification: Place Value

**Feature Branch**: `claude/place-value`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green.
- [Spec 026](../026-rounding/spec.md): rounding to the nearest ten and hundred, which builds on knowing the places of a number; `numbers.rounding` now comes after this skill.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places place value in years 2 to 4; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-18, so this ships as a draft before the educator review.

One new skill, `numbers.place-value`, after `numbers.addition-within-20` and before `numbers.rounding`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – What a digit is worth (Priority: P1)

A learner finds what the 4 in 347 is worth: it stands in the tens place, so it is worth 40.

**Acceptance Scenarios**:

1. **Given** the lesson "Place value", **Then** it steps through 347 in a table of places, marks the tens column, and shows that 4 is worth 40; it takes 347 apart as $300 + 40 + 7$, and shows a zero holding a place.
2. **Given** the 4 in 347:
   - **When** the learner answers 40, **Then** the answer is correct.
   - **When** the learner answers 4, **Then** the feedback names the digit alone.
   - **When** the learner answers 400, **Then** the feedback names the place next to it.
   - **When** the learner answers 47, **Then** the feedback names the number from the digit on.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help writes the digits of the number in a table with a column for each place, then marks the column of the digit asked, and only on its last step writes what it is worth under it.

### Edge Cases

- The digit asked is never 0, and stands once in the number, so the question names one place.
- The ones are not asked: there the digit is worth itself, and the slip of answering the digit alone could not be told from a right answer.
- A number with a zero, as 906, is asked about another digit; the zero holds its place in the table.
- A question is written in words, "Hva er sifferet 4 verdt i 347?"; the service's prompt keeps the short form `place(4, 347, 10)`, and the instance carries the digit as `c`.

## Requirements

- **FR-001**: The content contract MUST register the question form `place-value`, what the digit $c$ is worth in $a$, standing in the place $b$, with generator `place-value@1`, validator `place-value-answer@1`, and codes `place.digit` (the digit alone), `place.shifted` (the digit in the place before or after), `place.tail` (the number from that place on, as 47 for the 4 in 347), and `place.generic`. The generator takes `number` ($a$) and `digits`, the place $b = 10^{digits}$, enumerates `digits`, then `number`, ascending, and produces $a$, $b$, and the digit $c$. The validator takes a whole number, and a correct answer gets `place.correct`.
- **FR-002**: $b$ MUST be 10, 100, or 1000, $b \le a \le 9999$, and the digit of $a$ in the place $b$ MUST be other than 0 and stand once in $a$. A fixed question MUST give that digit as $c$; a lesson's visual gives $a$ and $b$ alone.
- **FR-003**: The representation `place-table` MUST write the digits of $a$ in a table with a column for each place, then mark the column of the digit asked, then, on the last step only, write the answer `x` under it. The service MUST supply the places, the digits, the digit asked, the place marked, and the answer; the learner app MUST only write them, and a screen reader MUST hear the table's columns and which one is marked.
- **FR-004**: The visual component MUST be `place-value`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual for the same number and place, or when it takes the number apart by its places, as $347 = 300 + 40 + 7$.
- **FR-006**: `numbers.place-value` MUST come after `numbers.addition-within-20`, `numbers.rounding` MUST come after it, and it MUST have three rungs: two-digit numbers (10 to 99), three-digit numbers (100 to 999), and four-digit numbers from 1000 to 1999, which keeps the pool within what the service covers.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Four-digit numbers stop at 1999 in practice: the pool of all four-digit numbers would be larger than the service covers. The lesson uses others.
- Taking a number apart, writing a number from its parts, and comparing numbers are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

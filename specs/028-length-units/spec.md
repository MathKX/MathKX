# Feature Specification: Units of Length

**Feature Branch**: `claude/length-units`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 108, "Ja, fortsett".
- [Spec 027](../027-place-value/spec.md): place value, which this builds on: times 10, 100, or 1000 moves the digits to other places.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places units of length in years 4 to 6; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-18, so this ships as a draft before the educator review.

One new skill, `geometry.length-units`, after `numbers.place-value`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – A length in another unit (Priority: P1)

A learner changes 3 m to cm: from m down to cm there are two steps of 10 on the ladder of units, so 3 m is 3 · 100 = 300 cm. Up the ladder, 400 cm is 400 : 100 = 4 m.

**Acceptance Scenarios**:

1. **Given** the lesson "Units of length", **Then** it names the units mm, cm, dm, m, and km and how many of each make the next, shows them as a ladder, steps through 3 m in cm down the ladder and 4000 mm in m up it, and names the slip of going the wrong way.
2. **Given** 3 m in cm:
   - **When** the learner answers 300, **Then** the answer is correct.
   - **When** the learner answers 3, **Then** the feedback names the number unchanged.
   - **When** the learner answers 30 or 3000, **Then** the feedback names the right way with the wrong number of steps.
3. **Given** 400 cm in m, **When** the learner answers 40000, **Then** the feedback names the wrong way on the ladder.
4. **Given** a question, **When** the learner asks for visual help, **Then** the help shows the ladder with both units marked, then the steps between them and the number times or divided by the factor, as $3 \cdot 100$, and only on its last step the length in the new unit.

### Edge Cases

- The two units are 10, 100, or 1000 apart, so kilometres go to metres only: 3 km is never asked in cm.
- Up the ladder, the length is always a whole number in the larger unit: 450 cm is never asked in m.
- The length in the larger unit is from 2 to 1000, so no answer is above 1 000 000, and 1 m in cm is never asked: the ladder and the help state how many of one unit make one of the next (PR 109 review).
- A question is written in words with the units' symbols, "Gjør om 3 m til cm."; a screen reader hears the units in words. The service's prompt keeps the short form `length(3, 1000, 10)`, with the units in millimetres, and the instance carries the unit asked for as `c`.

## Requirements

- **FR-001**: The content contract MUST register the question form `length-unit`, the length $a$ in the unit $b$ written in the unit $c$, units given in millimetres, with generator `length-unit@1`, validator `length-unit-answer@1`, and codes `length.same` (the number unchanged), `length.wrongWay` (divided where it should be multiplied, or the other way round), `length.factor` (the right way with another factor of 10, 100, or 1000), and `length.generic`. The generator takes `direction`, the exponents `large` and `small` of the two units, and `amount`, the length in the larger unit, enumerated in that order, ascending, and produces $a$, $b$, and $c$. The validator takes a whole number, and a correct answer gets `length.correct`.
- **FR-002**: $b$ and $c$ MUST be 1, 10, 100, 1000, or 1 000 000, differ, and be at most 1000 apart; the length MUST be whole in both units and from 2 to 1000 in the larger. A fixed question and a lesson's visual both give $a$, $b$, and $c$.
- **FR-003**: The representation `unit-ladder` MUST show the ladder km, m, dm, cm, mm with the two units marked, then the steps between them with the factor and whether to multiply or divide, then, on the last step only, the answer `x`. The service MUST supply the ladder, the units, the factor, and the answer, and the step texts name the units by their symbols; the learner app MUST only write them, and a screen reader MUST hear the ladder in order and which units are marked.
- **FR-004**: The visual component MUST be `length-unit`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same two lengths, either way round. The lesson grammar has no units, so no expression shows a length.
- **FR-006**: `geometry.length-units` MUST come after `numbers.place-value` and have three rungs: down the ladder between mm, cm, dm, and m; up the ladder between them; and both ways, also between km and m.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Hectometres and decametres are left out: they are rarely used, so km to m is one step of 1000 on the ladder.
- Decimal lengths, as 2.5 m, mixed units, as 1 m 20 cm, and units of mass, volume, and time are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

# Feature Specification: Units of Mass

**Feature Branch**: `claude/mass-units`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 111, "Ja, fortsett".
- [Spec 028](../028-length-units/spec.md): units of length, whose ladder this climbs as t, kg, hg, and g, the length ladder's km, m, dm, and mm.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places units of mass in years 4 to 6; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-18, so this ships as a draft before the educator review.

One new skill, `geometry.mass-units`, after `geometry.length-units`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – A mass in another unit (Priority: P1)

A learner changes 3 kilograms to hectograms: a kilogram is 10 hectograms, so 3 kg is 3 · 10 = 30 hg. Up the ladder, 500 g is 500 : 100 = 5 hg. The steps of the ladder are not the same size: 1000 from t to kg, 10 from kg to hg, and 100 from hg to g.

**Acceptance Scenarios**:

1. **Given** the lesson "Units of mass", **Then** it names grams, hectograms, kilograms, and tonnes, says how big each step is, shows the units as a ladder, and steps through 3 kg in hg and 500 g in hg.
2. **Given** 3 kg in hg:
   - **When** the learner answers 30, **Then** the answer is correct.
   - **When** the learner answers 300 or 3000, **Then** the feedback names the right way with the wrong number, and how big each step is.
   - **When** the learner answers 3, **Then** the feedback names the number unchanged.
3. **Given** 6000 g in kg, **When** the learner answers 6 000 000, **Then** the feedback names the wrong way on the ladder.
4. **Given** a question, **When** the learner asks for visual help, **Then** the help shows the ladder, with each step's size as the service gives it and both units marked, then the steps between them and the number times or divided by the factor, as $3 \cdot 10$, and only on its last step the mass in the new unit.

### Edge Cases

- A tonne goes to kilograms only, as a kilometre goes to metres only: tonnes to hectograms are 10 000 apart.
- Up the ladder, the mass is always a whole number in the larger unit: 455 hg is never asked in kilograms.
- The mass in the larger unit is from 2 to 1000: 1 kg in hg is the fact the ladder states, so it is never asked.
- A question is written with the symbols, "Gjør om 3 kg til hg.", and read aloud with the units in words.

## Requirements

- **FR-001**: The content contract MUST register the question form `mass-unit`, the mass $a$ in the unit $b$ written in the unit $c$, units given in grams, with generator `mass-unit@1`, validator `mass-unit-answer@1`, and codes `mass.same`, `mass.wrongWay`, `mass.factor`, and `mass.generic`, as for lengths. The generator takes `direction`, the exponents `large` and `small` of the two units, 0, 2, 3, or 6, and `amount`, the mass in the larger unit, enumerated in that order, and produces $a$, $b$, and $c$. A correct answer gets `mass.correct`.
- **FR-002**: $b$ and $c$ MUST be 1, 100, 1000, or 1 000 000 and 10, 100, or 1000 apart; the mass MUST be whole in both units and from 2 to 1000 in the larger. A fixed question and a lesson's visual both give $a$, $b$, and $c$.
- **FR-003**: The representation `mass-ladder` MUST show the ladder t, kg, hg, g with each step's size and the two units marked, then the steps between them with the number times or divided by the factor, then, on the last step only, the answer `x`. The service MUST supply every value, the step sizes included; the learner app MUST only write them, and a screen reader MUST hear the question in words, the ladder in order, and which units are marked.
- **FR-004**: The visual component MUST be `mass-unit`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same two masses, either way round.
- **FR-006**: `geometry.mass-units` MUST come after `geometry.length-units` and have three rungs: down the ladder, up it, and both ways with tonnes and larger numbers.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Milligrams, decagrams, decimal answers, as 250 g in kilograms, and mixed units, as 1 kg 500 g, are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

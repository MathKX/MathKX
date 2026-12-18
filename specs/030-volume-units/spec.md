# Feature Specification: Units of Volume

**Feature Branch**: `claude/volume-units`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 110, "Ja, fortsett".
- [Spec 028](../028-length-units/spec.md): units of length, whose ladder from m to mm this climbs under the names l, dl, cl, and ml.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places units of volume in years 4 to 6; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-18, so this ships as a draft before the educator review.

One new skill, `geometry.volume-units`, after `geometry.length-units`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – A volume in another unit (Priority: P1)

A learner changes 3 litres to decilitres: a litre is 10 decilitres, so 3 l is 3 · 10 = 30 dl. Up the ladder, 300 ml is 300 : 100 = 3 dl.

**Acceptance Scenarios**:

1. **Given** the lesson "Units of volume", **Then** it names litres, decilitres, centilitres, and millilitres, says that each step is 10 as for length, shows the units as a ladder, and steps through 2 l in dl and 300 ml in dl.
2. **Given** 3 l in dl:
   - **When** the learner answers 30, **Then** the answer is correct.
   - **When** the learner answers 300, **Then** the feedback names the right way with the wrong number.
   - **When** the learner answers 3, **Then** the feedback names the number unchanged.
3. **Given** 400 cl in l, **When** the learner answers 400 000, **Then** the feedback names the wrong way on the ladder.
4. **Given** a question, **When** the learner asks for visual help, **Then** the help shows the ladder with both units marked, then the steps between them and the number times or divided by the factor, as $3 \cdot 10$, and only on its last step the volume in the new unit.

### Edge Cases

- Up the ladder, the volume is always a whole number in the larger unit: 450 cl is never asked in litres.
- The volume in the larger unit is from 2 to 1000: 1 l in dl is the fact the ladder states, so it is never asked.
- A question is written with the symbols, "Gjør om 3 l til dl.", and read aloud with the units in words.

## Requirements

- **FR-001**: The content contract MUST register the question form `volume-unit`, the volume $a$ in the unit $b$ written in the unit $c$, units given in millilitres, with generator `volume-unit@1`, validator `volume-unit-answer@1`, and codes `volume.same`, `volume.wrongWay`, `volume.factor`, and `volume.generic`, as for lengths. The generator takes `direction`, the exponents `large` and `small` of the two units, 0 to 3, and `amount`, the volume in the larger unit, enumerated in that order, and produces $a$, $b$, and $c$. A correct answer gets `volume.correct`.
- **FR-002**: $b$ and $c$ MUST be 1, 10, 100, or 1000 and differ; the volume MUST be whole in both units and from 2 to 1000 in the larger. A fixed question and a lesson's visual both give $a$, $b$, and $c$.
- **FR-003**: The representation `volume-ladder` MUST show the ladder l, dl, cl, ml with the two units marked, then the steps between them with the number times or divided by the factor, then, on the last step only, the answer `x`. The service MUST supply every value; the learner app MUST only write them, and a screen reader MUST hear the ladder in order and which units are marked.
- **FR-004**: The visual component MUST be `volume-unit`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same two volumes, either way round.
- **FR-006**: `geometry.volume-units` MUST come after `geometry.length-units` and have three rungs: down the ladder, up it, and both ways with larger numbers.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Mass (g, hg, kg), cubic measures (cm³, dm³), decimal answers, as 250 ml in litres, and mixed units, as 1 l 5 dl, are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

# Feature Specification: Units of Time

**Feature Branch**: `claude/time-units`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 109, "Ja, fortsett".
- [Spec 028](../028-length-units/spec.md): units of length, whose ladder this follows with steps of 60 and 24 instead of 10.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places units of time in years 3 to 5; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-18, so this ships as a draft before the educator review.

One new skill, `geometry.time-units`, after `numbers.multiplication-tables` and `numbers.division`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – A time in another unit (Priority: P1)

A learner changes 3 hours to minutes: an hour is 60 minutes, so 3 hours is 3 · 60 = 180 minutes, not 300. Up the ladder, 48 hours is 48 : 24 = 2 days.

**Acceptance Scenarios**:

1. **Given** the lesson "Units of time", **Then** it names seconds, minutes, hours, and days and how many of each make the next, warns that time does not go in tens, shows the units as a ladder, and steps through 3 hours in minutes and 48 hours in days.
2. **Given** 3 hours in minutes:
   - **When** the learner answers 180, **Then** the answer is correct.
   - **When** the learner answers 300 or 30, **Then** the feedback names that time does not go in tens.
   - **When** the learner answers 3, **Then** the feedback names the number unchanged.
3. **Given** 48 hours in days, **When** the learner answers 1152, **Then** the feedback names the wrong way on the ladder.
4. **Given** a question, **When** the learner asks for visual help, **Then** the help shows the ladder with both units marked, then the step between them and the number times or divided by it, as $3 \cdot 60$, and only on its last step the time in the new unit.

### Edge Cases

- The two units stand next to each other on the ladder, so they are 60 or 24 apart: 3 hours is never asked in seconds.
- Up the ladder, the time is always a whole number in the larger unit: 90 minutes is never asked in hours.
- The time in the larger unit is from 2 to 100: 1 hour in minutes is the fact the ladder states, so it is never asked.
- A question is written with the units in words, one or many, "Hvor mange minutter er 3 timer?". The service's prompt keeps the short form `time(3, 3600, 60)`, with the units in seconds, and its step texts name the units `s`, `min`, `h`, and `d`, which the app writes as words.

## Requirements

- **FR-001**: The content contract MUST register the question form `time-unit`, the time $a$ in the unit $b$ written in the unit $c$, units given in seconds, with generator `time-unit@1`, validator `time-unit-answer@1`, and codes `time.same` (the number unchanged), `time.wrongWay` (divided where it should be multiplied, or the other way round), `time.decimal` (the right way with 100 or 10 instead of 60 or 24), and `time.generic`. The generator takes `direction`, `large` (the larger unit, over the one below it), and `amount`, the time in the larger unit, enumerated in that order, ascending, and produces $a$, $b$, and $c$. The validator takes a whole number, and a correct answer gets `time.correct`.
- **FR-002**: $b$ and $c$ MUST be 1, 60, 3600, or 86 400 and stand next to each other on the ladder; the time MUST be whole in both units and from 2 to 100 in the larger. A fixed question and a lesson's visual both give $a$, $b$, and $c$.
- **FR-003**: The representation `time-ladder` MUST show the ladder day, hour, minute, second with the two units marked, then the step between them with the number times or divided by its factor, then, on the last step only, the answer `x`. The service MUST supply the ladder, the units, the factor, and the answer; the learner app MUST only write them, with the units in words, and a screen reader MUST hear the ladder in order and which units are marked.
- **FR-004**: The visual component MUST be `time-unit`, with `a`, `b`, and `c`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same two times, either way round.
- **FR-006**: `geometry.time-units` MUST come after `numbers.multiplication-tables` and `numbers.division` and have three rungs: down the ladder, up it, and both ways with larger numbers.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Two steps at once, as hours in seconds, mixed times, as 1 hour 30 minutes, reading a clock, and weeks, months, and years are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

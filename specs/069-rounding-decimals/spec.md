# Feature Specification: Rounding decimals

**Feature Branch**: `claude/topic-55`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 151, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places rounding decimals in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `numbers.rounding-decimals`, after `numbers.rounding` and `numbers.adding-decimals`, with one lesson, three exercise families, and one self-check. It carries [spec 026](../026-rounding/spec.md) on to decimals and uses its number line.

## User Scenarios & Testing

### User Story 1 – A decimal rounded to a tenth or a whole number (Priority: P1)

A learner rounds a decimal to the nearest whole number or the nearest tenth by finding the two it lies between and the one it is nearer to: 4.7 is about 5, 3.47 is about 3.5, 2.96 is about 3.0.

**Acceptance Scenarios**:

1. **Given** the lesson "Rounding decimals", **Then** it rounds to a whole number, to a tenth, from exactly halfway, and to a tenth that is a whole number; and it warns against rounding in two steps.
2. **Given** 6.48 to the nearest whole number:
   - **When** the learner answers 6, or 6.0, **Then** the answer is correct.
   - **When** the learner answers 7, **Then** the feedback warns against rounding in two steps, 6.48 to 6.5 to 7.
   - **When** the learner answers 6.48, **Then** the feedback says that it is not rounded.
   - **When** the learner answers 6.5, **Then** the feedback asks whether the question says tenth or whole number.
   - **When** the learner answers 60, **Then** the feedback says that the decimal point is in the wrong place.
3. **Given** 2.65 to the nearest tenth, **When** the learner answers 2.6, **Then** the feedback says that a number exactly halfway rounds up.
4. **Given** 3.47 to the nearest tenth, **When** the learner answers 3.4, **Then** the feedback says that it is the other of the two nearest.
5. **Given** a question, **When** the learner asks for help, **Then** the help draws a line between the two nearest numbers; then marks halfway; and only on its last step marks the answer.

### Edge Cases

- The number has at most three digits, is above the place it is rounded to, and has a decimal to round away. So 3.4 to the nearest tenth and 0.7 to the nearest whole number are not asked.
- The families: one decimal to a whole number, 1.1 to 99.9 (891 questions); two decimals to a tenth, 0.11 to 9.99 (891); and two decimals to a whole number, 1.01 to 9.99 (810).
- To the nearest tenth, the help writes one decimal on every tenth, so 2.96 is rounded to 3.0. An answer is judged by its value, so 3 is right too.
- The codes are judged by value and in order: correct, half, chained, wrongWay, unchanged, place, point, and generic. None of the slips is ever right. Each family declares the codes it can give: only two decimals to a whole number can be rounded in two steps to a wrong answer, and such a number is never exactly halfway.
- Not every answer has a decimal mark, so the hint beside the answer says how to write one if it is needed.

## Requirements

- **FR-001**: The content contract MUST register the question form `decimal-round`, with generator `decimal-round@1`, validator `decimal-round-answer@1`, and codes `decround.half`, `decround.chained`, `decround.wrongWay`, `decround.unchanged`, `decround.place`, `decround.point`, and `decround.generic`. A correct answer gets `decround.correct`. The question gives the number `a` and the place `b` in hundredths, so a tenth is 10 and a whole number 100. The generator takes `number` (`a`), `places`, how many decimals it has, and `kept`, how many are left.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `rounding-line-decimal` MUST have the three steps of `rounding-line` (spec 026) and use its texts. The service gives each number on the line as a decimal, and the app MUST draw the same line, with each language's decimal mark.
- **FR-004**: The visual component MUST be `decimal-round`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same question. As in spec 026, a lesson writes rounding in words, which the gate does not read. So the words MUST NOT give the answer to a question the lesson has no visual of, such as the two that rounding 6.48 in two steps goes through.
- **FR-006**: `numbers.rounding-decimals` MUST come after `numbers.rounding` and `numbers.adding-decimals`, and have three rungs, the families above.
- **FR-007**: Every new learner-visible text MUST exist in both release languages, with the place as a word.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Rounding to hundredths, numbers with three decimals, numbers below the place, negative numbers, and estimating a calculation with rounded numbers are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

# Feature Specification: Subtracting two-digit numbers

**Feature Branch**: `claude/topic-81`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: go on through the day with more topics.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 2 to 4; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.subtracting-two-digit-numbers`, after subtraction within 20 and adding two-digit numbers, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Jumping back, the tens first (Priority: P1)

A learner takes a two-digit number away by jumping back on a number line: the tens first, and then the ones.

**Acceptance Scenarios**:

1. **Given** the lesson "Subtracting two-digit numbers", **Then** it takes away the tens and then the ones; goes by way of whole tens when there are too few ones; does the same from a number above 100; counts up when the numbers are close; checks the answer by adding; and names the usual slips.
2. **Given** 52 − 28:
   - **When** the learner answers 24, **Then** the answer is correct.
   - **When** the learner answers 80, **Then** the feedback says that the learner added.
   - **When** the learner answers 34 or 14, **Then** the feedback says that the answer is 10 off.
   - **When** the learner answers 32 or 44, **Then** the feedback says to take away both the tens and the ones.
   - **When** the learner answers 36, **Then** the feedback says to look at the ones, and to go down to whole tens first.
   - **When** the learner answers 23 or 25, **Then** the feedback says that the answer is one off.
3. **Given** a question, **When** the learner asks for help, **Then** the help draws the jumps one by one, writes each as a subtraction, and gives the answer only on its last step.

### Edge Cases

- The first number is at most 140. The number to take away is 11 to 89 and not whole tens, and at least 1 is left.
- The families: enough ones, from a number below 100, with 10 or more left (1619 questions); too few ones, from a number below 100, with 11 or more left (1260); and from a number from 100 to 140, with 21 to 99 left (2466).
- Numbers that are almost equal, as 71 − 68, are shown in the lesson and may be fixed questions, but no family draws them.
- When the first number has just enough ones, or none, the ones go in one jump.
- The codes are judged by value: correct, added, ten, part, ones, near, and generic. Where two fit, the first is given.

## Requirements

- **FR-001**: The content contract MUST register the question form `two-digit-difference`, with generator `two-digit-difference@1`, validator `two-digit-difference-answer@1`, and codes `twodiff.added`, `twodiff.ten`, `twodiff.part`, `twodiff.ones`, `twodiff.near`, and `twodiff.generic`. A correct answer gets `twodiff.correct`. The generator takes `first` (`a`), `missing`, how many ones `a` lacks to take away those of `b`, and `left`.
- **FR-002**: The questions MUST be those the edge cases allow, and a family's those it is given there. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `jumps-back` MUST give where the jump over the tens lands, `low`; then, when there are too few ones, the whole `ten` on the way; and on the last step only, the answer, `x`. The app MUST say the jumps in words. The figure is not to scale.
- **FR-004**: A lesson MUST be taken to show the answer when it writes the subtraction with what is left, or the addition that checks it; or when a visual shows either. This topic's visual MUST also count as showing each jump, and how many of the ones are left to take away at the whole ten.
- **FR-005**: The visual component MUST be `two-digit-difference`, with `a` and `b`, stepping through one question. `numbers.subtracting-two-digit-numbers` MUST come after `numbers.subtraction-within-20` and `numbers.adding-two-digit-numbers`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Whole tens to take away, three-digit numbers to take away, writing the numbers under each other, and stories are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

# Feature Specification: Counting combinations

**Feature Branch**: `claude/topic-70`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: go on at least to topic 70.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 7 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `statistics.counting-combinations`, after `numbers.multiplication-tables`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – In how many ways (Priority: P1)

A learner finds in how many ways one thing of each kind can be chosen, without writing them all down.

**Acceptance Scenarios**:

1. **Given** the lesson "Counting combinations", **Then** it shows the ways to choose one of 4 sweaters and one of 3 pairs of trousers in a grid; adds 2 hats, with one grid for each; says why the order of choosing does not matter; and names the usual slips.
2. **Given** 4 sweaters and 3 pairs of trousers:
   - **When** the learner answers 12, **Then** the answer is correct.
   - **When** the learner answers 7, 4, or 24, **Then** the feedback says that the learner added, gave the number of one kind, or counted every way twice.
3. **Given** 4 sweaters, 3 pairs of trousers, and 2 hats:
   - **When** the learner answers 24, **Then** the answer is correct.
   - **When** the learner answers 12 or 14, **Then** the feedback says that the learner counted only two of the kinds, or multiplied two numbers and added the third.
4. **Given** a question, **When** the learner asks for help, **Then** the help shows a grid; counts the ways with one sweater, or with one hat when there are three kinds; and gives the number of ways only on its last step.

### Edge Cases

- With two kinds there are 2 to 9 of each. 2 and 2 are left out, since adding them gives the answer.
- With three kinds there are 2 to 6 of the first two and 2 to 4 of the third. Numbers where a usual slip gives the answer, or the number of another slip, are left out.
- The families: few of two kinds (15 questions), more of two kinds (28), and three kinds (36).
- The codes are judged in order, by value: correct; added; one; pair and partly for three kinds; twice; and generic.

## Requirements

- **FR-001**: The content contract MUST register the question form `combinations`, with generator `combinations@1`, validator `combinations-answer@1`, and codes `combo.added`, `combo.one`, `combo.pair`, `combo.partly`, `combo.twice`, and `combo.generic`. A correct answer gets `combo.correct`. The answer is a whole number. The generator takes `first` (`a`), `second` (`b`), and `third` (`c`), which is 1 for two kinds.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`.
- **FR-003**: The representation `choice-grid` MUST show the `first` things across and the `second` down; then the ways with one of the first, `each`, or with one of the `third`, `pair`; and on the last step only, the number of ways, `x`. Marked squares MUST differ from the others by more than colour, and the app MUST describe the grid in words.
- **FR-004**: A lesson MUST be taken to show the answer for two kinds when it shows the same multiplication, and for three when it writes the three numbers multiplied, or two of them and then the third, with the result; or has a visual of the same three numbers multiplied, also as a box. This topic's visual MUST also count for a box with those sides, and for the multiplications and divisions in its working; and so MUST the visual of a box.
- **FR-005**: The visual component MUST be `combinations`, with `a`, `b`, and `c`, stepping through one question. `statistics.counting-combinations` MUST come after `numbers.multiplication-tables`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Choosing several things of the same kind, orders, codes with repeated digits, and probability from combinations are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

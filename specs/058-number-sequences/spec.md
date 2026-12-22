# Feature Specification: Number Sequences

**Feature Branch**: `claude/topic-44`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 140, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places sequences that change by the same amount each time in years 6 to 9; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `functions.number-sequences`, after `numbers.multiplication` and `numbers.order-of-operations`, with one lesson, three exercise families, and one self-check. It is the first topic in sequences, and sits with slope (spec 053) and the y-intercept (spec 055), which build on the same steady change.

## User Scenarios & Testing

### User Story 1 – A term far along a sequence (Priority: P1)

A learner sees the first three terms of a sequence that changes by the same amount each time, and finds a term further along without writing every term. For 4, 7, 10, … term number 8 is $4 + 7 \cdot 3 = 25$. For 70, 66, 62, … term number 9 is $70 - 8 \cdot 4 = 38$.

**Acceptance Scenarios**:

1. **Given** the lesson "Number sequences", **Then** it says what a sequence and a term's number are, works term number 8 of 4, 7, 10, … and term number 9 of 70, 66, 62, …, and says why there is one step fewer than the term's number.
2. **Given** term number 8 of 4, 7, 10, …:
   - **When** the learner answers 25, **Then** the answer is correct.
   - **When** the learner answers 28, **Then** the feedback names one step too many.
   - **When** the learner answers 21, **Then** the feedback names the steps without the first term.
   - **When** the learner answers 24, **Then** the feedback names the change times the term's number.
   - **When** the learner answers 13, **Then** the feedback names the next term, number 4.
3. **Given** a question, **When** the learner asks for help, **Then** the help shows the terms in boxes with the change between them; then the steps from the first term to the one asked for, $8 - 1 = 7$; and only on its last step the term, with the working.

### Edge Cases

- The change is 2 to 10, up or down, the term asked for is number 5 to 20, and the first term is 1 to 200. Every term is above 0, so the topic needs no negative numbers.
- The families: a rising sequence, term number 5 to 8 (144 questions); a rising sequence, number 10 to 15 (378); and a falling sequence, number 5 to 10 (1207). A family covers at most 4500 questions, as for the mean, so the service's seeds reach every one.
- The answer is above 3 and is none of the term's number, the number of steps, and the change, which the figure or the working shows before the last step.
- The answer is never the change times the number of steps or times the term's number, so a sequence such as 3, 6, 9 is not asked: there, leaving out the first term gives the right answer by chance.
- The codes are judged in order: correct, one step too many, the steps without the first term, the change times the term's number, the next term, and generic.
- A falling sequence is worked out with a minus, $70 - 8 \cdot 4$, not with a negative change.
- The three dots in the question are said as "and so on", and the lesson writes the words, since a screen reader may skip the dots.

## Requirements

- **FR-001**: The content contract MUST register the question form `sequence`, term number `d` of the sequence that starts `a`, `b`, `c`, with generator `sequence@1`, validator `sequence-answer@1`, and codes `sequence.extra`, `sequence.start`, `sequence.times`, `sequence.next`, and `sequence.generic`. The generator takes `first`, `change`, which is below 0 in a falling sequence, and `position`, enumerated in that order. A correct answer gets `sequence.correct`. The answer has no unit.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, `c`, and `d`.
- **FR-003**: The representation `sequence-steps` MUST draw the terms, `first`, `second`, and `third`, the `position` asked for, and the `change`; then the `steps`; then, on the last step only, `size`, the change without its sign, `moved`, what the steps come to, and the term `x`. The figure MUST be described in words. The service MUST supply every value; the learner app MUST only draw them.
- **FR-004**: The visual component MUST be `sequence`, with `a`, `b`, `c`, and `d`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same terms and the same term asked for, or writes the first term and all the steps with the result, as $4 + 7 \cdot 3 = 25$, $4 + (8 - 1) \cdot 3 = 25$, $4 + 21 = 25$, or $70 - 8 \cdot 4 = 38$.
- **FR-006**: `functions.number-sequences` MUST come after `numbers.multiplication` and `numbers.order-of-operations` and have three rungs: rising, term number 5 to 8; rising, number 10 to 15; and falling, number 5 to 10.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Whole numbers and a steady change only. Terms below 0, a formula for term number $n$, which number a given term has, sums of terms, sequences that multiply, and figure patterns are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

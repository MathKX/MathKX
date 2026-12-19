# Feature Specification: The missing number from the mean

**Feature Branch**: `claude/topic-29`
**Created**: 2026-12-19
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 123, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the missing number from the mean in years 6 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-19, so this ships as a draft before the educator review.

One new skill, `statistics.mean-missing`, after `statistics.mean`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The third number from the mean (Priority: P1)

A learner is told the mean of three numbers and two of them, and asked for the third. They multiply the mean by 3 to get the sum of all three, and subtract the two they know: three numbers with the mean 6, two of them 3 and 5, add up to $3 \cdot 6 = 18$; the two add up to 8, so the third is $18 - 8 = 10$.

**Acceptance Scenarios**:

1. **Given** the lesson "Det manglende tallet fra gjennomsnittet" / "The missing number from the mean", **Then** it recalls that the mean is the sum divided by 3, so the sum is 3 times the mean; works the mean 6 with 3 and 5, and the mean 10 with 7 and 9, each with its bars; checks the answer; and says to multiply by 3 first, and not to assume that the third number is the mean.
2. **Given** the mean 12 and the numbers 8 and 13:
   - **When** the learner answers 15, **Then** the answer is correct.
   - **When** the learner answers 36, **Then** the feedback names the sum of all three.
   - **When** the learner answers 21, **Then** the feedback names the sum of the two given.
   - **When** the learner answers 12, **Then** the feedback names the mean.
   - **When** the learner answers 8 or 13, **Then** the feedback names a number given.
3. **Given** the mean 6 and the numbers 3 and 5, **When** the learner answers 4, **Then** the feedback names the mean of the two given.
4. **Given** a question, **When** the learner asks for visual help, **Then** the help draws the two numbers given as bars, the third as a "?" on the baseline, and a dashed line at the mean; then writes the sum of all three and of the two given; and only on its last step writes the rest, draws the third bar, and names it.

### Edge Cases

- Every number is a whole number from 1 to 100. The third differs from the mean, from both numbers given, and from their sum, so no number the help shows before its last step is the answer; the sum of all three is always larger than it.
- A generated question gives the smaller of the two numbers first, so the same two are asked once. A fixed question and a lesson's visual may give them in either order.
- The question is written in words, with no unit, and the answer is a whole number.

## Requirements

- **FR-001**: The content contract MUST register the question form `mean-missing`, three numbers with the mean $a$, two of them $b$ and $c$, whose third is asked for, with generator `mean-missing@1`, validator `mean-missing-answer@1`, and codes, in this order, `missing.total` ($3a$), `missing.known` ($b + c$), `missing.mean` ($a$), `missing.pair` ($(b + c) : 2$, when whole), `missing.given` ($b$ or $c$), and `missing.generic`. The generator takes `step`, which the numbers are multiples of, `first` ($b$), `second` ($c$), and `missing` (the answer), enumerated in that order, with the first never more than the second, and gives $a = (b + c + \text{missing}) : 3$ when that is whole. A correct answer gets `missing.correct`.
- **FR-002**: $a$, $b$, $c$, and the third, $3a - b - c$, MUST be whole numbers from 1 to 100, the third unlike $a$, $b$, $c$, and $b + c$. A family MUST cover at most 4500 questions.
- **FR-003**: The representation `mean-missing-bars` MUST draw the two bars given from `values`, the dashed line at `mean`, and the third bar as unknown; then the sum of all three, `together`, and of the two given, `known`; then, on the last step only, the third, `x`. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the bars, the mean, the two sums, and, on the last step, the third.
- **FR-004**: The visual component MUST be `mean-missing`, with `a`, `b`, and `c`, stepping through one question; the service MUST refuse a fourth number rather than ignore it.
- **FR-005**: A lesson MUST be taken to show the answer when it has a `mean-missing` or `mean` visual of the same three numbers, in any order, whichever of them a `mean-missing` visual leaves out; or writes the sum of all three less the two given with its result, as $18 - 3 - 5 = 10$, $18 - 8 = 10$, or $18 - (3 + 5) = 10$, the sum written as $18$ or $3 \cdot 6$.
- **FR-006**: `statistics.mean-missing` MUST come after `statistics.mean` and have three rungs: numbers from 1 to 10, from 1 to 20, and multiples of 5 from 10 to 100.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only three numbers, all whole. More numbers, and a mean that is not whole, are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

# Feature Specification: The interest on an amount

**Feature Branch**: `claude/topic-69`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: go on at least to topic 70.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 8 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.simple-interest`, after `numbers.percent-of-a-number` and `numbers.fraction-of-a-number`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – How much interest it is (Priority: P1)

A learner finds how much interest an amount in the bank gives, for some years or for part of a year.

**Acceptance Scenarios**:

1. **Given** the lesson "Interest", **Then** it says who pays interest to whom; finds the interest for one year, for three years, and for eight months; tells what compound interest is, without asking for it; and names the usual slips.
2. **Given** 2000 kr at 4 % a year for 3 years, with the interest taken out every year:
   - **When** the learner answers 240, with or without kr, **Then** the answer is correct.
   - **When** the learner answers 80, 2240, or 12, **Then** the feedback says that this is the interest for one year, the interest and the amount together, or the percent for the whole time.
   - **When** the learner answers 249.73, **Then** the feedback says that the learner counted interest on the interest.
   - **When** the learner answers 24000 or 24, **Then** the feedback says to divide by 100, or that the digits are right, but the answer is too large or too small.
3. **Given** 3000 kr at 6 % a year for 8 months:
   - **When** the learner answers 120, **Then** the answer is correct.
   - **When** the learner answers 1440 or 144, **Then** the feedback says that the learner multiplied by the months, or worked as if a year had 10 months.
4. **Given** a question, **When** the learner asks for help, **Then** the help says what the interest is a percent of; finds the interest for one year by way of 1 percent; and gives the interest for the whole time only on its last step, from the years or from equal parts of a year.

### Edge Cases

- The amounts are 700, 800, 900, 1200, 1500, 2000, 2500, 3000, 4000, 5000, and 6000 kr, and the rates 2 to 8 percent. With 1000 kr, the percent for the whole time has the digits of the answer.
- The time is 2 to 5 whole years, or 3, 4, 6, 8, or 9 months. For months the amount is at least 1200 kr and the interest is in whole kroner. Rate and months whose product is 12 are left out, since the interest is then 1 percent of the amount, which the help finds on its way.
- The interest is taken out every year. The question says so, since interest on the interest would otherwise be a right reading.
- The families: amounts up to 1500 kr for years (80 questions), larger amounts for years (144), and months (178).
- The codes are judged in order, by value: correct; year; total; compound for years; months and tenths for months; rate; hundred; point; and generic.

## Requirements

- **FR-001**: The content contract MUST register the question form `simple-interest`, with generator `simple-interest@1`, validator `simple-interest-answer@1`, and codes `interest.year`, `interest.total`, `interest.compound`, `interest.months`, `interest.tenths`, `interest.rate`, `interest.hundred`, `interest.point`, and `interest.generic`. A correct answer gets `interest.correct`. The answer is a number of kroner, with or without `kr`. The generator takes `amount` (`a`), `rate` (`b`), and `months` (`c`).
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`.
- **FR-003**: The representation `interest-bar` MUST show the `years`, or one year cut into equal `parts` with those `taken` marked; then a year's interest, `year`; and on the last step only, the interest for the whole time, `x`, with that of one part, `each`, when several are taken. The app MUST describe the bar in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes a calculation with the amount or a year's interest in it equal to the interest, also by way of 1 percent; or the last calculation on its own; or has a visual of either. This topic's visual MUST also count for the multiplications and divisions in its working.
- **FR-005**: The visual component MUST be `simple-interest`, with `a`, `b`, and `c`, stepping through one question. `numbers.simple-interest` MUST come after `numbers.percent-of-a-number` and `numbers.fraction-of-a-number`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Compound interest, finding the rate or the amount, interest for days, and loans with instalments are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

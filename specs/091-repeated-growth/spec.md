# Feature Specification: Growth over several years

**Feature Branch**: `claude/topic-77`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-24: yes, go on.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 10 (1P and 1T); it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.repeated-growth`, after growth factors, powers, and multiplying decimals, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – The same percent every year (Priority: P1)

A learner finds what an amount becomes when it grows or falls by the same percent every year, and sees why it does not change by the same number of kroner.

**Acceptance Scenarios**:

1. **Given** the lesson "Growth over several years", **Then** it says that each year's percent is of the new amount, and that this is called compound interest; works out two years by multiplying by the growth factor twice; writes three years as a power; works out a value that falls; and names the usual slips.
2. **Given** 2000 kr that grow by 5 % a year for 2 years:
   - **When** the learner answers 2205, with or without kr, **Then** the answer is correct.
   - **When** the learner answers 2100, **Then** the feedback says to multiply once for each year.
   - **When** the learner answers 2200, **Then** the feedback says that the change is not the same every year.
   - **When** the learner answers 205, 1805, 4200, or 4500, **Then** the feedback says that this is only the change, that it goes the other way, that the learner multiplied by the number of years, or that percent means hundredths.
3. **Given** a car worth 200 000 kr whose value falls by 10 % a year for 2 years, **When** the learner answers 162 000, **Then** the answer is correct.
4. **Given** a question, **When** the learner asks for help, **Then** the help gives the growth factor; works out every year but the last, with a bar for each; and works out the last year only on its last step.

### Edge Cases

- An amount that grows is 2000 to 20 000 kr in whole thousands, by 2, 3, 4, 5, 6, 8, 10, 15, or 20 percent. A value that falls is 100 000 to 400 000 kr in whole ten thousands, by 5, 10, 15, or 20 percent.
- The amount after every year is in whole kroner, so the learner never has to round, and never has to choose when to.
- The families: two years of growth (76 questions), three years of growth (42), and two or three years of a fall (202).
- The codes are judged in order, by value, and a wrong amount that is not in whole kroner may be rounded: correct; years; simple; change; direction; times; place for a percent below 10; and generic.
- An amount from 10 000 is written with a space between its thousands, 20 000, and a smaller one without, 2000, in the question, the working, the feedback, and the summaries.

## Requirements

- **FR-001**: The content contract MUST register the question form `repeated-growth`, with generator `repeated-growth@1`, validator `repeated-growth-answer@1`, and codes `regrow.years`, `regrow.simple`, `regrow.change`, `regrow.direction`, `regrow.times`, `regrow.place`, and `regrow.generic`. A correct answer gets `regrow.correct`. The answer is a number of kroner, with or without `kr`. The generator takes `amount` (`a`), `rate` (`b`), below 0 for a fall, and `years` (`c`).
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`.
- **FR-003**: The representation `growth-years` MUST show the growth `factor` and the `amounts`: the one now; then those after every year but the last; and on the last step only, the last one, `x`. The app MUST describe the bars in words.
- **FR-004**: A lesson MUST be taken to show the answer when one equality has the last amount and also the amount now, or after any year between, times the factor once for each year left, as a product or a power, or divided back; or the amount a year before with its change, worked out or as a percent of that amount; or when a visual works out the last year. This topic's visual MUST also count for the growth factor of its percent.
- **FR-005**: The visual component MUST be `repeated-growth`, with `a`, `b`, and `c`, stepping through one question. `numbers.repeated-growth` MUST come after `numbers.growth-factors`, `numbers.powers`, and `numbers.multiplying-decimals`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Finding the percent, the first amount, or the number of years, more than three years, a different percent each year, amounts that must be rounded, and saving a fixed amount every year are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

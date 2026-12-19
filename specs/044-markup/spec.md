# Feature Specification: A price raised by a percent

**Feature Branch**: `claude/topic-30`
**Created**: 2026-12-19
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 124, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places a price raised by a percent in years 6 to 8, beside a price cut by a percent ([spec 039](../039-discount/spec.md)); it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-19, so this ships as a draft before the educator review.

One new skill, `numbers.markup`, after `numbers.percent-of-a-number`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – A price raised by a percent (Priority: P1)

A learner is told that a bike costs a number of kroner and that its price is raised by a percent, and asked what it costs now. They find the rise as that percent of the price and add it: 400 kr raised by 25 % is a rise of $400 \cdot 25 : 100 = 100$ kr, so the bike costs $400 + 100 = 500$ kr.

**Acceptance Scenarios**:

1. **Given** the lesson "Prisøkning i prosent" / "A price raised by a percent", **Then** it says the whole old price is 100 %, works 400 kr raised by 25 % and 60 kr raised by 100 %, each with its strip, mentions working with the whole new share, 125 %, and says why the rise, the percent taken as kroner, or a lowered price is wrong.
2. **Given** 400 kr raised by 25 %:
   - **When** the learner answers 500, or 500 kr, **Then** the answer is correct.
   - **When** the learner answers 100, **Then** the feedback names the rise.
   - **When** the learner answers 300, **Then** the feedback names the rise taken away.
   - **When** the learner answers 425, **Then** the feedback names the percent taken as kroner.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws a strip for the old price with a part for the rise added at its end and its percent, then gives the rise in kroner, and only on its last step gives the new price under the whole strip.

### Edge Cases

- The price is a whole number of tens of kroner from 10 to 1000; the percent is a whole number of tens from 10 to 100, or 25 or 75; the rise is a whole number of kroner.
- The new price never equals the percent, as 50 kr raised by 100 % would, nor 100, as 80 kr raised by 25 % would, since the help writes 100 % and : 100; so the help's first steps never show the answer.
- At 50 % the rise is also the price less the rise; such an answer is named as the rise.
- At 100 kr the price plus the percent number is the answer, so that slip cannot be named there.
- The question is said with "prosent" / "percent" and written with the percent sign, kept with its number in Norwegian by a no-break space.
- The answer field says "Svar i kr" / "Answer in kr", and the answer is a whole number, which may be followed by kr, kr., or kroner but not by %.
- The English lesson and help write a division with ÷, the Norwegian with :.

## Requirements

- **FR-001**: The content contract MUST register the question form `markup`, a price of $a$ kr raised by $b$ % and the new price asked for, with generator `markup@1`, validator `markup-answer@1`, and codes `markup.rise` (the rise), `markup.lowered` (the price less the rise), `markup.plus` (the price plus $b$), and `markup.generic`. The generator takes `price` ($a$) and `percent` ($b$), enumerated in that order. A correct answer gets `markup.correct`.
- **FR-002**: $a$ MUST be a multiple of 10 from 10 to 1000, $b$ a multiple of 10 from 10 to 100 or 25 or 75, $a \cdot b$ a multiple of 100, and the new price unlike $b$ and unlike 100. A fixed question and a lesson's visual both give $a$ and $b$.
- **FR-003**: The representation `markup-bar` MUST draw a strip for the old price from `price` and `percent`, with the part for the rise after it; then give the rise, `rise`; then, on the last step only, the new price, `x`. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the strip, the rise, and, on the last step, the new price.
- **FR-004**: The visual component MUST be `markup`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a `markup` visual of the same question, or writes the rise with its result, as $400 \cdot 25 : 100 = 100$, and then the new price with its result, as $400 + 100 = 500$, or writes the whole new share with its result, as $400 \cdot 125 : 100 = 500$, $125 \% \cdot 400 = 500$, or $\frac{125}{100} \cdot 400 = 500$.
- **FR-006**: `numbers.markup` MUST come after `numbers.percent-of-a-number` and have three rungs: prices up to 200 kr raised by up to 50 %, up to 500 kr raised by up to 100 %, and from 100 to 1000 kr raised by up to 100 %.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only a price raised, in whole kroner. Finding the percent from two prices, and finding the old price, are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

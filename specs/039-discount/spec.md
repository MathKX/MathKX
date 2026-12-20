# Feature Specification: A price cut by a percent

**Feature Branch**: `claude/topic-25`
**Created**: 2026-12-19
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 119, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places a price cut by a percent in years 6 to 8; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-19, so this ships as a draft before the educator review.

One new skill, `numbers.discount`, after `numbers.percent-of-a-number`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – A price cut by a percent (Priority: P1)

A learner is told that a jacket costs a number of kroner and that its price is cut by a percent, and asked what it costs now. They find the cut as that percent of the price and take it away: 400 kr cut by 25 % is a cut of $400 \cdot 25 : 100 = 100$ kr, so the jacket costs $400 - 100 = 300$ kr.

**Acceptance Scenarios**:

1. **Given** the lesson "Prisavslag i prosent" / "A price cut by a percent", **Then** it says the whole price is 100 %, works 400 kr cut by 25 % and 80 kr cut by 50 %, each with its strip, mentions working with the part that is left, and says why the cut, the percent taken as kroner, or a raised price is wrong.
2. **Given** 400 kr cut by 25 %:
   - **When** the learner answers 300, or 300 kr, **Then** the answer is correct.
   - **When** the learner answers 100, **Then** the feedback names the cut.
   - **When** the learner answers 500, **Then** the feedback names the cut added.
   - **When** the learner answers 375, **Then** the feedback names the percent taken as kroner.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws a strip for the whole price with the part cut marked at its end and its percent, then gives the cut in kroner, and only on its last step gives the new price. At 50 % the cut is the new price, so the cut and the new price come together on one last step.

### Edge Cases

- The price is a whole number of tens of kroner from 10 to 1000; the percent is a whole number of tens from 10 to 90, or 25 or 75; the cut is a whole number of kroner.
- The new price never equals the percent, as 100 kr cut by 50 % would, nor 100, as 1000 kr cut by 90 % would, since the help writes 100 % and : 100; so the help's first steps never show the answer. This was added after the topic shipped, when the same flaw was found in the price raised by a percent ([spec 044](../044-markup/spec.md)). It narrowed `discount@1` and its three definitions in place, so some seeds of version 1 now give other questions, and the self-check asks its four questions with new seeds. The owner chose this over a version 2 while nobody uses the site; the rules for versioning definitions and generators are still open ([exercise format](../../docs/architecture/exercise-format.md)).
- At 50 % the cut is the answer. A correct answer is judged first, and the help gives the cut on its last step.
- At 100 kr the price less the percent number is the answer, so that slip cannot be named there.
- The question is said with "prosent" / "percent" and written with the percent sign, kept with its number in Norwegian by a no-break space.
- The answer field says "Svar i kr" / "Answer in kr", and the answer is a whole number, which may be followed by kr, kr., or kroner but not by %.
- The English lesson and help write a division with ÷, the Norwegian with :.

## Requirements

- **FR-001**: The content contract MUST register the question form `discount`, a price of $a$ kr cut by $b$ % and the new price asked for, with generator `discount@1`, validator `discount-answer@1`, and codes `discount.cut` (the cut), `discount.raised` (the price with the cut added), `discount.minus` (the price less $b$), and `discount.generic`. The generator takes `price` ($a$) and `percent` ($b$), enumerated in that order. A correct answer gets `discount.correct`.
- **FR-002**: $a$ MUST be a multiple of 10 from 10 to 1000, $b$ a multiple of 10 from 10 to 90 or 25 or 75, $a \cdot b$ a multiple of 100, and the new price unlike $b$ and unlike 100. A fixed question and a lesson's visual both give $a$ and $b$.
- **FR-003**: The representation `discount-bar` MUST draw a strip for the price from `price` and `percent`, with the part cut marked; then give the cut, `cut`; then, on the last step only, the new price, `x`. When the cut equals the new price, `cut` and `x` come on one last step. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the strip, the cut, and, on the last step, the new price.
- **FR-004**: The visual component MUST be `discount`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same question, or writes the cut with its result, as $400 \cdot 25 : 100 = 100$, and then the new price with its result, as $400 - 100 = 300$, or writes the part kept with its result, as $400 \cdot 75 : 100 = 300$. At 50 %, the cut written with its result is enough.
- **FR-006**: `numbers.discount` MUST come after `numbers.percent-of-a-number` and have three rungs: prices up to 200 kr cut by up to 50 %, up to 500 kr cut by up to 90 %, and from 100 to 1000 kr cut by up to 90 %.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only a price cut, in whole kroner. A price raised by a percent, finding the percent from two prices, and finding the old price are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

# Feature Specification: By what percentage is the price cut?

**Feature Branch**: `claude/topic-33`
**Created**: 2026-12-20
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 128, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places finding the percentage a price is cut by in years 7 to 8, after finding the percentage ([spec 045](../045-find-the-percent/spec.md)) and a price cut by a percent ([spec 039](../039-discount/spec.md)); it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-20, so this ships as a draft before the educator review.

One new skill, `numbers.cut-percent`, after `numbers.find-the-percent` and `numbers.discount`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Find the percentage a price is cut by (Priority: P1)

A learner is told a jacket's old and new price and asked by what percentage the price is cut. They find the cut in kroner, write it as a fraction of the old price in lowest terms, and turn it into hundredths: 400 kr is now 300 kr; the cut is $400 − 300 = 100$ kr, $\frac{100}{400} = \frac{1}{4}$, and one quarter of 100 % is $100 \% : 4 = 25 \%$.

**Acceptance Scenarios**:

1. **Given** the lesson "Hvor mange prosent er prisen satt ned?" / "By what percentage is the price cut?", **Then** it says the old price is 100 %, works 400 kr to 300 kr through the cut and the fraction in lowest terms with its strip, works 50 kr to 20 kr, a cut of several parts, shows how to check the answer with a price cut, and says why the cut in kroner, the new price as a percentage, or the cut as a percentage of the new price is wrong.
2. **Given** 160 kr cut to 40 kr:
   - **When** the learner answers 75, 75 %, or 75 prosent, **Then** the answer is correct.
   - **When** the learner answers 120, **Then** the feedback names the cut in kroner.
   - **When** the learner answers 25, **Then** the feedback names the new price as a percentage of the old.
   - **When** the learner answers 300, **Then** the feedback names the cut as a percentage of the new price.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws a strip for the old price, 100 %, with the new price from its left end and the cut coloured at its right end; then gives the cut in kroner and cuts the strip into the equal parts of the fraction in lowest terms; and only on its last step gives the percent each part is and the answer.

### Edge Cases

- Both prices are multiples of 10, the old price from 20 to 1000 kr and the new price from 10 kr below it; the answer is a whole percent.
- The fraction in lowest terms has at most 25 parts, so the strip can draw them.
- The answer never equals the old price, the new price, the cut, the numbers of the fraction in lowest terms, one part's percent when the cut is more than one part, or 100, which the help shows before its last step; so 100 kr cut to 90 kr, which is 10 %, is never asked.
- When the cut is one part, its percent is the answer, and the help gives it only on its last step.
- The cut as a percentage of the new price is named only when it is a whole number.
- The question is said and written in words, with "kroner" and "prosent" / "percentage", so a screen reader hears it as it is shown.
- The answer field says "Svar i %" / "Answer in %", and the answer is a whole number, which may be followed by %, prosent, or percent.
- The English lesson and help write a division with ÷, the Norwegian with :.

## Requirements

- **FR-001**: The content contract MUST register the question form `cut-percent`, an old price $a$ and a new price $b$ and the percentage cut asked for, with generator `cut-percent@1`, validator `cut-percent-answer@1`, and codes `drop.amount` (the cut, $a − b$), `drop.left` (100 less the answer), `drop.newBase` ($(a − b) \cdot 100 : b$), and `drop.generic`. The generator takes `price` ($a$) and `now` ($b$), enumerated in that order. A correct answer gets `drop.correct`.
- **FR-002**: $a$ and $b$ MUST be multiples of 10, $a$ from 20 to 1000 and $b$ from 10 to $a − 10$; $(a − b) \cdot 100$ MUST be a multiple of $a$; $\frac{a − b}{a}$ in lowest terms, $\frac{p}{q}$, MUST have $q \le 25$; and the answer MUST differ from $a$, $b$, $a − b$, $p$, $q$, $100 : q$ when $p > 1$, and 100. A fixed question and a lesson's visual both give $a$ and $b$.
- **FR-003**: The representation `cut-percent-bar` MUST draw a strip for the old price from `price` and `now`, with the cut coloured at its right end; then give `cut` and cut it into `bottom` equal parts, `top` of them coloured; then, on the last step only, give the percent of one part, `each`, and the answer, `x`, writing a percent on both sides of each equality, as $100 \% : 4 = 25 \%$ and $3 \cdot 20 \% = 60 \%$. Every label MUST stay inside the strip's figure. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the strip, the cut, and, on the last step, the answer.
- **FR-004**: The visual component MUST be `cut-percent`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a `cut-percent` visual of the same question; writes the cut as a fraction of the old price, as given or in lowest terms, with its percentage, as $\frac{100}{400} = 25 \%$ or $\frac{1}{4} = \frac{25}{100}$; finds it through equal parts of 100 %, as $100 \% : 4 = 25 \%$; writes the whole calculation with its result, as $100 \cdot 100 : 400 = 25$; takes the new price's percentage from 100, as $100 − 75 = 25$; or writes the whole calculation from both prices, as $(400 − 300) \cdot 100 : 400 = 25$.
- **FR-006**: `numbers.cut-percent` MUST come after `numbers.find-the-percent` and `numbers.discount` and have three rungs, by the old price: up to 200 kr, from 100 to 500 kr, and from 200 to 1000 kr.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only price cuts that are whole percents of prices in whole tens of kroner. A price rise found from two prices, and percentages with decimals, are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

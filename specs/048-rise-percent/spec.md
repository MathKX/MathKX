# Feature Specification: By what percentage is the price raised?

**Feature Branch**: `claude/topic-34`
**Created**: 2026-12-20
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 129, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places finding the percentage a price is raised by in years 7 to 8, after finding the percentage ([spec 045](../045-find-the-percent/spec.md)) and a price raised by a percent ([spec 044](../044-markup/spec.md)), as the sibling of the percentage a price is cut by ([spec 047](../047-cut-percent/spec.md)); it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-20, so this ships as a draft before the educator review.

One new skill, `numbers.rise-percent`, after `numbers.find-the-percent` and `numbers.markup`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Find the percentage a price is raised by (Priority: P1)

A learner is told a bike's old and new price and asked by what percentage the price is raised. They find the rise in kroner, write it as a fraction of the old price in lowest terms, and turn it into hundredths: 400 kr is now 500 kr; the rise is $500 − 400 = 100$ kr, $\frac{100}{400} = \frac{1}{4}$, and one quarter of 100 % is $100 \% : 4 = 25 \%$.

**Acceptance Scenarios**:

1. **Given** the lesson "Hvor mange prosent er prisen satt opp?" / "By what percentage is the price raised?", **Then** it says the old price is 100 %, works 400 kr to 500 kr through the rise and the fraction in lowest terms with its strip, works 50 kr to 80 kr, a rise of several parts, shows how to check the answer with a price rise, and says why the rise in kroner, the new price as a percentage, or the rise as a percentage of the new price is wrong.
2. **Given** 200 kr raised to 250 kr:
   - **When** the learner answers 25, 25 %, or 25 prosent, **Then** the answer is correct.
   - **When** the learner answers 50, **Then** the feedback names the rise in kroner.
   - **When** the learner answers 125, **Then** the feedback names the new price as a percentage of the old.
   - **When** the learner answers 20, **Then** the feedback names the rise as a percentage of the new price.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws a strip for the new price with the old price, 100 %, from its left end and the rise coloured at its right end; then gives the rise in kroner and cuts the old price into the equal parts of the fraction in lowest terms and the rise into parts of the same size; and only on its last step gives the percent each part is and the answer.

### Edge Cases

- Both prices are multiples of 10, the old price from 20 kr and the new price from 10 kr above it to below twice the old price and at most 1000 kr; the answer is a whole percent below 100.
- The fraction in lowest terms has at most 25 parts, so the strip can draw them.
- The answer never equals the old price, the new price, the rise, the numbers of the fraction in lowest terms, one part's percent when the rise is more than one part, or 100, which the help shows before its last step; so 100 kr raised to 110 kr, which is 10 %, is never asked.
- When the rise is one part, its percent is the answer, and the help gives it only on its last step.
- The rise as a percentage of the new price is named only when it is a whole number, which below 100 % happens only for a rise of 25 %.
- The question is said and written in words, with "kroner" and "prosent" / "percentage", so a screen reader hears it as it is shown.
- The answer field says "Svar i %" / "Answer in %", and the answer is a whole number, which may be followed by %, prosent, or percent.
- The English lesson and help write a division with ÷, the Norwegian with :.

## Requirements

- **FR-001**: The content contract MUST register the question form `rise-percent`, an old price $a$ and a new price $b$ and the percentage raised asked for, with generator `rise-percent@1`, validator `rise-percent-answer@1`, and codes `rise.amount` (the rise, $b − a$), `rise.total` (100 more than the answer), `rise.newBase` ($(b − a) \cdot 100 : b$), and `rise.generic`. The generator takes `price` ($a$) and `now` ($b$), enumerated in that order. A correct answer gets `rise.correct`.
- **FR-002**: $a$ and $b$ MUST be multiples of 10, $a \ge 20$, $a < b < 2a$, and $b \le 1000$; $(b − a) \cdot 100$ MUST be a multiple of $a$; $\frac{b − a}{a}$ in lowest terms, $\frac{p}{q}$, MUST have $q \le 25$; and the answer MUST differ from $a$, $b$, $b − a$, $p$, $q$, $100 : q$ when $p > 1$, and 100. A fixed question and a lesson's visual both give $a$ and $b$.
- **FR-003**: The representation `rise-percent-bar` MUST draw a strip for the new price from `price` and `now`, with the old price from its left end and the rise coloured at its right end; then give `rise` and cut the old price into `bottom` equal parts and the rise into `top` parts of the same size; then, on the last step only, give the percent of one part, `each`, and the answer, `x`, writing a percent on both sides of each equality, as $100 \% : 4 = 25 \%$ and $3 \cdot 20 \% = 60 \%$. Every label MUST stay inside the strip's figure, so the answer's percent stands above the rise, apart from the rise in kroner below it. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the strip, the rise, and, on the last step, the answer.
- **FR-004**: The visual component MUST be `rise-percent`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a `rise-percent` visual of the same question; writes the rise as a fraction of the old price, as given or in lowest terms, with its percentage, as $\frac{100}{400} = 25 \%$ or $\frac{1}{4} = \frac{25}{100}$; finds it through equal parts of 100 %, as $100 \% : 4 = 25 \%$; writes the whole calculation with its result, as $100 \cdot 100 : 400 = 25$, also from both prices, as $(500 − 400) \cdot 100 : 400 = 25$; or takes 100 from the new price's percentage, as $125 − 100 = 25$. A fraction written with a grouped slash, as `{500 − 400}/400`, counts as the same fraction.
- **FR-006**: `numbers.rise-percent` MUST come after `numbers.find-the-percent` and `numbers.markup` and have three rungs, by the old price: up to 200 kr, from 100 to 500 kr, and from 200 to 900 kr.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only price rises below 100 % that are whole percents of prices in whole tens of kroner. Rises of 100 % or more, and percentages with decimals, are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

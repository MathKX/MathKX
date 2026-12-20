# Feature Specification: Find the percentage

**Feature Branch**: `claude/topic-31`
**Created**: 2026-12-20
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 126, "Ja fortsett med 31".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places finding what percentage a part is of a whole in years 6 to 8, after a fraction written as a percentage ([spec 017](../017-percent/spec.md)); it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-20, so this ships as a draft before the educator review.

One new skill, `numbers.find-the-percent`, after `numbers.percent` and `numbers.division`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Find the percentage (Priority: P1)

A learner is told that of a number of pupils, some cycle to school, and asked what percentage of the pupils cycle. They write the part as a fraction of the whole, simplify it, and turn it into hundredths: of 60 pupils, 15 cycle; $\frac{15}{60} = \frac{1}{4}$, each quarter of 100 % is $100 \% : 4 = 25 \%$, so 25 % cycle.

**Acceptance Scenarios**:

1. **Given** the lesson "Finn prosenten" / "Find the percentage", **Then** it says the whole is 100 %, works 15 of 60 through the fraction in lowest terms with its strip, works 3 of 10, a fraction that cannot be simplified, shows how to check the answer with a percentage of a number, and says why the count, the percentage of the others, or the whole divided by the part is wrong.
2. **Given** 15 of 60 pupils:
   - **When** the learner answers 25, 25 %, or 25 prosent, **Then** the answer is correct.
   - **When** the learner answers 15, **Then** the feedback names the count.
   - **When** the learner answers 75, **Then** the feedback names the percentage of the pupils who do not cycle.
   - **When** the learner answers 4, **Then** the feedback names the whole divided by the part.
3. **Given** a question, **When** the learner asks for visual help, **Then** the help draws a strip for all the pupils, 100 %, with the part coloured from the left; then cuts it into the equal parts of the fraction in lowest terms; and only on its last step gives the percent each part is and the answer.

### Edge Cases

- The whole is from 3 to 400 pupils, and the part is from 2 pupils below it, so the words never speak of one pupil; the answer is a whole percent.
- The fraction in lowest terms has at most 25 parts, so the strip can draw them.
- The answer never equals the part, the whole, or the numbers of the fraction in lowest terms, which the help shows before its last step; so 1 of 10, which is 10 %, 4 of 20, which is 20 %, and any part of 100 pupils are never asked.
- When the fraction has 1 on top, the percent of one part is the answer, and the help gives it only on its last step.
- When the fraction cannot be simplified, the help says so and cuts the strip into as many parts as there are pupils.
- The whole divided by the part is named only when it is a whole number.
- The question is said and written in words, with "prosent" / "percentage", so a screen reader hears it as it is shown.
- The answer field says "Svar i %" / "Answer in %", and the answer is a whole number, which may be followed by %, prosent, or percent.
- The English lesson and help write a division with ÷, the Norwegian with :.

## Requirements

- **FR-001**: The content contract MUST register the question form `find-percent`, $a$ of $b$ pupils cycling to school and the percentage asked for, with generator `find-percent@1`, validator `find-percent-answer@1`, and codes `portion.count` (the part), `portion.other` (100 less the answer), `portion.flipped` ($b : a$), and `portion.generic`. The generator takes `whole` ($b$) and `part` ($a$), enumerated in that order. A correct answer gets `portion.correct`.
- **FR-002**: $b$ MUST be from 3 to 400 and $a$ from 2 to $b − 1$; $a \cdot 100$ MUST be a multiple of $b$; $\frac{a}{b}$ in lowest terms, $\frac{p}{q}$, MUST have $q \le 25$; and the answer MUST differ from $a$, $b$, $p$, and $q$. A fixed question and a lesson's visual both give $a$ and $b$.
- **FR-003**: The representation `find-percent-bar` MUST draw a strip for the whole from `part` and `whole`, with the part coloured; then cut it into `bottom` equal parts, `top` of them coloured; then, on the last step only, give the percent of one part, `each`, and the answer, `x`, writing a percent on both sides of each equality, as $100 \% : 4 = 25 \%$ and $3 \cdot 25 \% = 75 \%$. Every label MUST stay inside the strip's figure. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the strip, the parts, and, on the last step, the answer.
- **FR-004**: The visual component MUST be `find-percent`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a `find-percent` visual of the same question; writes the fraction, as given or in lowest terms, with its percentage, as $\frac{15}{60} = 25$ % or $\frac{1}{4} = \frac{25}{100}$; finds it through equal parts of 100 %, as $100 \% : 4 = 25 \%$ and, for more than one part, $3 \cdot 25 \% = 75 \%$, with or without the percent signs, and with a percent sign just after the mathematics too; or writes the whole calculation with its result, as $15 \cdot 100 : 60 = 25$.
- **FR-006**: `numbers.find-the-percent` MUST come after `numbers.percent` and `numbers.division` and have three rungs: up to 20 pupils, from 20 to 100 pupils, and from 100 to 400 pupils.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only whole percents of whole numbers of pupils. Percentages with decimals, a percentage rise or cut found from two prices, and the whole found from a part and its percentage are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

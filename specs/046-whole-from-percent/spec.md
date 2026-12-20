# Feature Specification: Find the whole from a percentage

**Feature Branch**: `claude/topic-32`
**Created**: 2026-12-20
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and, after PR 127, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places finding the whole from a part and its percentage in years 7 to 8, after finding the percentage ([spec 045](../045-find-the-percent/spec.md)); it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-20, so this ships as a draft before the educator review.

One new skill, `numbers.whole-from-percent`, after `numbers.find-the-percent`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – Find the whole from a percentage (Priority: P1)

A learner is told that a percentage of the pupils cycle to school, and how many pupils that is, and asked how many pupils there are in all. They write the percentage as a fraction in lowest terms, find one part, and then all the parts: 30 % of the pupils are 12 pupils; $30 \% = \frac{3}{10}$, one part is $12 : 3 = 4$ pupils, and all 10 parts are $10 \cdot 4 = 40$ pupils.

**Acceptance Scenarios**:

1. **Given** the lesson "Finn det hele fra prosenten" / "Find the whole from a percentage", **Then** it says all the pupils are 100 %, works 30 % are 12 pupils through one part and all the parts with its strip, works 25 % are 7 pupils, where the pupils are one part, shows how to check the answer with a percentage of a number, and says why the pupils who cycle, one part, the pupils who do not cycle, or the percentage of the part is wrong.
2. **Given** 35 % of the pupils are 21 pupils:
   - **When** the learner answers 60 or 60 elever, **Then** the answer is correct.
   - **When** the learner answers 21, **Then** the feedback names the pupils who cycle.
   - **When** the learner answers 3, **Then** the feedback names one part.
   - **When** the learner answers 39, **Then** the feedback names the pupils who do not cycle.
3. **Given** 20 % of the pupils are 40 pupils, **When** the learner answers 8, **Then** the feedback names the percentage of the part.
4. **Given** a question, **When** the learner asks for visual help, **Then** the help draws a strip for all the pupils, 100 %, whose number is unknown, with the part coloured from the left; then cuts it into the equal parts of the percentage in lowest terms and gives one part; and only on its last step gives all the pupils.

### Edge Cases

- The percentage is from 1 to 99, the pupils who cycle at least 2, and all the pupils a whole number up to 400.
- The percentage in lowest terms has at most 25 parts, so the strip can draw them, and its numerator divides the pupils who cycle, so one part is a whole number of pupils.
- The answer never equals the pupils who cycle, the percentage, the numbers of the fraction in lowest terms, one part, or 100, which the help shows before its last step; so 25 % are 25 pupils and 40 % are 2 pupils are never asked.
- When the percentage is one part, the pupils who cycle are that part, and the help says so instead of dividing by 1.
- One part is named only when the pupils who cycle are more than one part; the percentage of the part only when it is a whole number.
- The question is said and written in words, with "prosent" / "percent", so a screen reader hears it as it is shown.
- The answer is a whole number, which may be followed by elever or pupils.
- The English lesson and help write a division with ÷, the Norwegian with :.

## Requirements

- **FR-001**: The content contract MUST register the question form `percent-whole`, $b$ % of the pupils being $a$ pupils and all the pupils asked for, with generator `percent-whole@1`, validator `percent-whole-answer@1`, and codes `whole.given` (the part), `whole.one` (one part), `whole.rest` (the answer less the part), `whole.percentOf` ($b$ % of $a$), and `whole.generic`. The generator takes `percent` ($b$) and `part` ($a$), enumerated in that order. A correct answer gets `whole.correct`.
- **FR-002**: $b$ MUST be from 1 to 99 and $a$ from 2 to 400; $a \cdot 100$ MUST be a multiple of $b$ and the answer, $a \cdot 100 : b$, at most 400; $\frac{b}{100}$ in lowest terms, $\frac{p}{q}$, MUST have $q \le 25$ and $p$ dividing $a$; and the answer MUST differ from $a$, $b$, $p$, $q$, $a : p$, and 100. A fixed question and a lesson's visual both give $a$ and $b$.
- **FR-003**: The representation `percent-whole-bar` MUST draw a strip for all the pupils, 100 %, from `part` and `percent`, with the part coloured and the number of all the pupils unknown; then cut it into `bottom` equal parts, `top` of them coloured, and give one part, `each`; then, on the last step only, all the pupils, `x`. Every label MUST stay inside the strip's figure. The service MUST supply every value; the learner app MUST only draw and write them, and a screen reader MUST hear the strip, the parts, and, on the last step, the answer.
- **FR-004**: The visual component MUST be `percent-whole`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a `percent-whole` visual of the same question; writes one part and then all the parts, each with its result, as $12 : 3 = 4$ and $10 \cdot 4 = 40$, or, when the pupils are one part, all the parts alone, as $4 \cdot 7 = 28$; or writes the whole calculation with its result, as $12 \cdot 100 : 30 = 40$, or divides the pupils by the percentage, with or without the percent sign or as a decimal, as $12 : 30 \% = 40$ or $12 : 0,3 = 40$.
- **FR-006**: `numbers.whole-from-percent` MUST come after `numbers.find-the-percent` and have three rungs: 10 to 50 % of up to 10 pupils, 5 to 95 % of up to 40 pupils, and 20 to 200 pupils of up to 400 in all.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Only whole percents and whole numbers of pupils. Percentages with decimals, and percentages over 100, are left for later.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

# Feature Specification: Multiplying and dividing powers

**Feature Branch**: `claude/topic-71`
**Created**: 2026-12-23
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: yes, go on.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 8 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.power-rules`, after `numbers.powers`, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – One power from two (Priority: P1)

A learner writes two powers of the same base, multiplied or divided, as one power, and knows why the exponents are added or subtracted.

**Acceptance Scenarios**:

1. **Given** the lesson "Multiplying and dividing powers", **Then** it writes out and counts the factors of 2³ · 2⁴; crosses out factors in 5⁶ ÷ 5²; says why the base must be the same; and names the usual slips.
2. **Given** 2³ · 2⁴:
   - **When** the learner answers 7, **Then** the answer is correct.
   - **When** the learner answers 12, 1, 3, or 128, **Then** the feedback says that the learner multiplied the exponents, subtracted them, gave the exponent of one of the powers, or gave the value of the whole power.
3. **Given** 5⁶ ÷ 5²:
   - **When** the learner answers 4, **Then** the answer is correct.
   - **When** the learner answers 3 or 8, **Then** the feedback says that the learner divided or added the exponents.
4. **Given** a question, **When** the learner asks for help, **Then** the help writes out the factors; counts them, or crosses out as many over the fraction line as under it; and gives the exponent only on its last step.

### Edge Cases

- The bases are 2 to 10, and the exponents in the question 2 to 9. The answer is at least 2, so the exponents 1 and 0 and negative exponents do not come up.
- Left out are questions whose answer is the base, which the help names from its first step; whose usual slip gives the answer, as in 3² · 3², or the number of another slip; and whose power is a billion or more, too long to read as an answer.
- The families: powers multiplied with exponents from 2 to 5 (50 questions), with a first exponent from 6 to 9 (109), and powers divided (133).
- The codes are judged by value: correct; multiplied and subtracted for powers multiplied; divided, when it comes out whole, and added for powers divided; one; value; and generic.

## Requirements

- **FR-001**: The content contract MUST register the question form `power-rule`, with generator `power-rule@1`, validator `power-rule-answer@1`, and codes `powrule.multiplied`, `powrule.divided`, `powrule.subtracted`, `powrule.added`, `powrule.one`, `powrule.value`, and `powrule.generic`. A correct answer gets `powrule.correct`. The answer is the exponent, a whole number. The generator takes `base` (`a`), `first` (`b`), and `second` (`c`), which is negative when the first power is divided by the second.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a`, `b`, and `c`.
- **FR-003**: The representation `factor-rows` MUST show the `first` and the `second` power as rows of factors, over and under a line when `divide` is 1; then count them, `counted`, or cross out as many over the line as under it, `crossed`; and on the last step only, give the exponent, `x`. Factors crossed out MUST have a line through them, and the app MUST describe the rows in words.
- **FR-004**: A lesson MUST be taken to show the answer when it writes two powers with the same exponents multiplied or divided as one power, whatever the base; or the same exponents added or subtracted, with the result; or has this topic's visual of either. A division and the multiplication it undoes count as the same.
- **FR-005**: The visual component MUST be `power-rule`, with `a`, `b`, and `c`, stepping through one question. `numbers.power-rules` MUST come after `numbers.powers`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages, and a screen reader MUST be given the powers in words: in the question, in the solved equation of the working, in the self-check's summary, and in the notice before a lesson that shows the answer.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- A power of a power, the exponents 1 and 0, negative exponents, and numbers in scientific notation are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

# Feature Specification: Fractions as mixed numbers

**Feature Branch**: `claude/topic-57`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 153, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places mixed numbers in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `numbers.fractions-as-mixed-numbers`, after `numbers.mixed-numbers-as-fractions` and `numbers.division`, with one lesson, three exercise families, and one self-check. It asks the numbers of [spec 070](../070-mixed-numbers-as-fractions/spec.md) the other way, and is the first to be answered with a mixed number.

## User Scenarios & Testing

### User Story 1 – A fraction as a mixed number (Priority: P1)

A learner writes a fraction greater than 1 as a mixed number by taking out the wholes and keeping the parts left over: 11/4 is 8/4 + 3/4 = 2 3/4.

**Acceptance Scenarios**:

1. **Given** the lesson "Fractions as mixed numbers", **Then** it says when a fraction is greater than 1; works one with one whole and one with two on bars; gives the calculation without a drawing, and how to check it; and names the usual slips.
2. **Given** 11/4:
   - **When** the learner answers 2 3/4 or 2 6/8, **Then** the answer is correct.
   - **When** the learner answers 1 7/4, **Then** the feedback says that it is as much, but that there is still a whole to take out.
   - **When** the learner answers 3/4 or 2, **Then** the feedback says what is missing.
   - **When** the learner answers 3 2/4, **Then** the feedback says that two of the numbers have changed places.
   - **When** the learner answers 2 3/11, **Then** the feedback says that the parts are the same size as before.
   - **When** the learner answers 2 1/4 or 1 3/4, **Then** the feedback says which part is right and asks about the other.
   - **When** the learner answers 11/4 again, or 2.75, **Then** the learner gets input guidance on how to write a mixed number.
3. **Given** a question, **When** the learner asks for help, **Then** the help draws all the parts on bars that are 1 each; then counts the full bars and the parts in them; and only on its last step names the parts left over and gives the mixed number.
4. **Given** the self-check's summary, **Then** it writes the learner's answer and the right one as mixed numbers, and a screen reader hears their wholes apart from their numerators.

### Edge Cases

- A fraction is in lowest terms, with a denominator from 2 to 10, and lies between 1 and 6. It is never a whole number.
- The families: between 1 and 2, with 2 to 10 parts (31 questions); between 2 and 4, with 2 to 6 parts (22); and between 2 and 6, with 7 to 10 parts (80).
- The codes are judged in order: correct, improper, rest, wholes, swapped, parts, remainder, count, and generic. `swapped`, `parts`, and `remainder` are recognised by the numbers written, and the others by value.
- 5/4 is 1 1/4, whose wholes and rest are alike, so swapping them is the right answer.

## Requirements

- **FR-001**: The content contract MUST register the question form `fraction-mixed`, with generator `fraction-mixed@1`, validator `fraction-mixed-answer@1`, and codes `fmix.improper`, `fmix.rest`, `fmix.wholes`, `fmix.swapped`, `fmix.parts`, `fmix.remainder`, `fmix.count`, and `fmix.generic`. A correct answer gets `fmix.correct`. The question gives the fraction `a/b`, never the answer. The generator takes `wholes` and `bottom` (`b`).
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`; a fixed question's answer is text such as "2 3/4", with a fraction less than 1.
- **FR-003**: There MUST be a new kind of answer, `mixed`: a whole number, one or more spaces, and a fraction. A whole number or a fraction alone MUST be read too, so that half an answer can be told what it lacks. Anything else, a negative number, and the question's own value without its wholes get `invalid.notAMixedNumber`; a denominator of 0 gets `invalid.zeroDenominator`. An answer MUST be recorded with a no-break space after its wholes, beside the text as the learner wrote it. The service MUST give the right answer as its `wholes` and its fraction, so the app only writes it.
- **FR-004**: The representation `whole-bars` MUST have three steps: the `coloured` parts, `parts` to a bar, which fill `wholes` bars and `top` of the last; then the parts `taken` by the full bars; and on the last step only, the mixed number `x`. The app MUST write 1 beside each full bar once they are counted, and the fraction beside the last one on the last step, and describe the figure in words.
- **FR-005**: A lesson MUST be taken to show the answer when it writes the fraction, or a division of the same value, equal to a mixed number whose fraction is less than 1, or to the sum it stands for; or has a visual of the same number. A visual of either topic MUST count for both.
- **FR-006**: The visual component MUST be `fraction-mixed`, with `a` and `b`, stepping through one question. `numbers.fractions-as-mixed-numbers` MUST come after `numbers.mixed-numbers-as-fractions` and `numbers.division`, and have three rungs, the families above.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, profile, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- The fraction in a right answer need not be in lowest terms, as in specs/016.
- Calculating with mixed numbers, and fractions not in lowest terms, are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

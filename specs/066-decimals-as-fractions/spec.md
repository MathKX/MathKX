# Feature Specification: Decimals as Fractions

**Feature Branch**: `claude/topic-52`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 148, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places decimals as fractions in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `numbers.decimals-as-fractions`, after `numbers.fractions-as-decimals`, with one lesson, three exercise families, and one self-check. It turns [spec 065](../065-fractions-as-decimals/spec.md) round, and is answered with a fraction as in [spec 016](../016-fractions/spec.md).

## User Scenarios & Testing

### User Story 1 – A decimal as a fraction (Priority: P1)

A learner writes a decimal as a fraction, by reading how many tenths, 0.4 = 4/10, or hundredths, 0.35 = 35/100, it is.

**Acceptance Scenarios**:

1. **Given** the lesson "Decimals as fractions", **Then** it works a decimal with tenths, one with hundredths, one with a zero in the tenths place, and one above 1; says that the simplified and the unsimplified fraction are both right; and names the usual slips.
2. **Given** 0.75:
   - **When** the learner answers 75/100, 3/4, or any equal fraction, **Then** the answer is correct.
   - **When** the learner answers 7/5 or 1/75, **Then** the feedback says that the digits of the decimal are not the numerator and the denominator.
   - **When** the learner answers 75/10, **Then** the feedback asks for the place of the last digit.
   - **When** the learner answers 100/75, **Then** the feedback says that the fraction is upside down.
   - **When** the learner answers 75, **Then** the feedback asks for a fraction.
3. **Given** 1.4, **When** the learner answers 4/10, **Then** the feedback says that the wholes are missing.
4. **Given** a question, **When** the learner asks for help, **Then** the help draws squares that are 1 each with the decimal coloured; then cuts each square into tenths or hundredths, by the digits after the point; and only on its last step counts the coloured ones and gives the fraction, also in lowest terms.

### Edge Cases

- The decimal is below 3, has one or two digits after the point, and never ends in a zero: 0.4 is asked as tenths, not as 0.40.
- A decimal typed as the answer, as 0.75, and a mixed number, as 1 4/10, are not read as fractions, so the learner gets input guidance.
- The families: tenths below 1 (9 questions); hundredths below 1 (90); and decimals from 1 to 3 (198).
- The codes are judged in order: correct, count, digits, whole, flipped, place, and generic. `digits` is recognised by the numbers written, and the others by value, so a slip that was simplified is recognised too.

## Requirements

- **FR-001**: The content contract MUST register the question form `decimal-fraction`, with generator `decimal-fraction@1`, validator `decimal-fraction-answer@1`, and codes `dfrac.count`, `dfrac.digits`, `dfrac.whole`, `dfrac.flipped`, `dfrac.place`, and `dfrac.generic`. A correct answer gets `dfrac.correct`. The question gives `a` tenths or hundredths, with `b` 10 or 100, and is shown as the decimal. The generator takes `top` (`a`), `places`, 1 for tenths and 2 for hundredths, and `wholes`, how many wholes the decimal holds. The validator's values give `a` as the decimal the learner sees.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `place-square` MUST have three steps: the `squares`, the `parts` in each, how many are `coloured`, and the `decimal`; then the `cells` in each square, 10 or 100; and on the last step only, the fraction `x`, with `lowest` when it can be simplified. The app MUST describe the figure in words, and give the coloured part an edge and a dot so that its colour does not carry the meaning alone.
- **FR-004**: The visual component MUST be `decimal-fraction`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it writes the decimal equal to a fraction, a division, or a mixed number of the same value, or has a visual of the same decimal or of a fraction equal to it. A visual of the decimal also shows the answers to the questions of spec 065 on the two fractions it names.
- **FR-006**: `numbers.decimals-as-fractions` MUST come after `numbers.fractions-as-decimals`, and have three rungs, the families above.
- **FR-007**: Every new learner-visible text MUST exist in both release languages, with each language's decimal mark.
- **FR-008**: Choosing a new question MUST tell a fraction of spec 065 from the same fraction turned round, as 4/5 and 5/4.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-008.

## Assumptions

- Mixed numbers as answers, thousandths, recurring decimals, and practice in simplifying are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

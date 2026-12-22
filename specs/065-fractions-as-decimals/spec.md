# Feature Specification: Fractions as Decimals

**Feature Branch**: `claude/topic-51`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 147, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places fractions as decimals in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `numbers.fractions-as-decimals`, after `numbers.equal-fractions` and `numbers.adding-decimals`, with one lesson, three exercise families, and one self-check. It uses the decimal answers of [spec 061](../061-adding-decimals/spec.md).

## User Scenarios & Testing

### User Story 1 – A fraction as a decimal (Priority: P1)

A learner writes a fraction as a decimal, by changing it to tenths, 2/5 = 4/10 = 0.4, or hundredths, 3/4 = 75/100 = 0.75.

**Acceptance Scenarios**:

1. **Given** the lesson "Fractions as decimals", **Then** it works a fraction in tenths, one in hundredths, and one above 1; says that the fraction bar means divide; and names the usual slips.
2. **Given** 3/4:
   - **When** the learner answers 0,75 or 0.75, **Then** the answer is correct in either language.
   - **When** the learner answers 3.4 or 0.34, **Then** the feedback says that the numerator and the denominator are not the digits of the decimal.
   - **When** the learner answers 0.3, **Then** the feedback says that the parts are not tenths or hundredths yet.
   - **When** the learner answers 0.25, **Then** the feedback says that this is one part.
   - **When** the learner answers 7.5, **Then** the feedback says that the point is in the wrong place.
3. **Given** 4/5, **When** the learner answers 1.25, **Then** the feedback says that 5 was divided by 4.
4. **Given** a question, **When** the learner asks for help, **Then** the help draws squares that are 1 each, cut into the parts of the fraction, with the counted parts coloured; then cuts each square into tenths or hundredths; and only on its last step counts the coloured ones and gives the decimal.

### Edge Cases

- The denominator is 2, 5, or 10, which gives tenths, or 4, 20, 25, or 50, which gives hundredths. Eighths, which need thousandths, and thirds, which have no exact decimal, are left out.
- The fraction is below 3 and never a whole number. It need not be in lowest terms: 2/4 is asked too.
- When the hundredths end in a zero, as 2/4 = 50/100 = 0.50, the last step says that the zero can be left out. Both 0.5 and 0.50 are correct.
- The families: tenths below 1 (14 questions); hundredths below 1 (95); and fractions from 1 to 3 with a denominator up to 25 (120).
- The codes are judged in order: correct, digits, rest, part, flipped, point, and generic. For 3/10, 0.3 is right, not the slip `rest`. A slip is recognised by its exact value, so 1.33 for 3/4 gets the generic feedback.

## Requirements

- **FR-001**: The content contract MUST register the question form `fraction-decimal`, $a/b = ?$, with generator `fraction-decimal@1`, validator `fraction-decimal-answer@1`, and codes `fdec.digits`, `fdec.rest`, `fdec.part`, `fdec.flipped`, `fdec.point`, and `fdec.generic`. A correct answer gets `fdec.correct`. The question gives the numerator `a` and the denominator `b` as they are. The generator takes `bottom`, `top`, `places`, 1 for tenths and 2 for hundredths, and `wholes`, how many wholes the fraction holds. An answer is read as in spec 061.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `decimal-square` MUST have three steps: the `squares`, the `parts` in each, and how many are `coloured`; then the `cells` in each square, 10 or 100; and on the last step only, the `count` of coloured cells and the answer `x`, with `shorter` when `x` ends in a zero. The app MUST describe the figure in words, and mark each coloured part with a dot so that its colour does not carry the meaning alone.
- **FR-004**: The visual component MUST be `fraction-decimal`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same fraction, writes the fraction, also as a division or a mixed number, equal to its decimal, or writes the decimal times `b` equal to `a`. An equal fraction, as 6/8 for 3/4, is another question.
- **FR-006**: `numbers.fractions-as-decimals` MUST come after `numbers.equal-fractions` and `numbers.adding-decimals`, and have three rungs, the families above.
- **FR-007**: Every new learner-visible text MUST exist in both release languages, with each language's decimal mark and division sign.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- A decimal as a fraction, thousandths, recurring decimals, and rounding are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

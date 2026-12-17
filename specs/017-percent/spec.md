# Feature Specification: A Part of a Number, and Percent

**Feature Branch**: `claude/percent`
**Created**: 2026-12-17
**Status**: Draft
**Sources**:
- The owner, 2026-12-17: the content is too thin; percent comes after fractions.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng), read on 2026-12-17. The aims after [year 5](https://www.udir.no/lk20/mat01-06/kompetansemaal-og-vurdering/kv1024?lang=eng) ask for fractions as part of a quantity, and for how fractions, decimals, and percentages are related. Those after [year 6](https://www.udir.no/lk20/mat01-06/kompetansemaal-og-vurdering/kv1025?lang=eng) and [year 7](https://www.udir.no/lk20/mat01-06/kompetansemaal-og-vurdering/kv1026?lang=eng) go on to problems with percentages and to strategies for calculating with them.
- [Spec 016](../016-fractions/spec.md), which left a fraction of a quantity to this topic.

Three lessons, six exercise families, and three self-checks. They follow one idea: a part of a whole is found by cutting the whole into equal parts, finding one part, and taking as many as the question asks for. Percent is the same idea with a whole of 100.

## User Scenarios & Testing

### User Story 1 – A fraction of a number (Priority: P1)

A learner works out $\frac{1}{4}$ of 12 and $\frac{3}{4}$ of 12.

1. **Given** $\frac{3}{4}$ of 12, **When** the learner answers 3, **Then** the feedback says that this is one part, and how many they need. **When** the learner answers 9, **Then** the answer is correct.
2. **Given** either question, **When** the learner asks for visual help, **Then** a bar that stands for the whole number is cut into equal parts. The answer is not written before the last step, also when one part is the answer.

### User Story 2 – What percent is (Priority: P1)

A learner colours squares in a grid of 100, reads a grid as a percentage, and writes a fraction as a percentage.

1. **Given** the lesson, **When** the learner colours squares one at a time or ten at a time, **Then** the percentage and the fraction with 100 below the line are written and said.
2. **Given** a grid with 34 squares coloured, **When** the learner answers 34, 34 %, or 34%, **Then** the answer is correct.
3. **Given** $\frac{3}{4} = ?\ \%$, **When** the learner answers 25, 3, or 30, **Then** the feedback names the likely slip.

### User Story 3 – Percent of a number (Priority: P1)

A learner works out 25 % of 80 and 75 % of 80.

1. **Given** 20 % of 40, **When** the learner answers 2, **Then** the feedback says that they divided by the percentage.
2. **Given** either question, **When** the learner asks for visual help, **Then** the steps go from 100 % to equal parts, to one part, and to the answer.

### User Story 4 – Check my understanding (Priority: P2)

Each skill has a four-question self-check, as spec 006 describes.

### User Story 5 – The same for everyone (Priority: P1)

As in spec 016, and:
- the grid question is described in words as it looks, with full rows and squares over, not as a finished number of squares;
- a percentage is written the way the language writes it, 25 % in Norwegian and 25% in English;
- every number in a figure is also in the figure's description.

### Edge Cases

- $\frac{1}{4}$ of 12: one part is the answer, so the step that cuts the bar asks for the calculation and does not give its result.
- 10 % of 60: dividing by 10 is also dividing by the percentage, and it is right. The answer comes first.
- 20 % of 100: 20 is the answer and the percentage. The answer comes first.

## Requirements

- **FR-001**: The content contract MUST register these question forms, each judged by one validator. Every answer is a whole number.

  | Form | Question | Answer |
  |---|---|---|
  | `fraction-of` | $\frac{a}{b}$ of $c$ | $a \cdot c / b$ |
  | `hundred-grid` | a grid of `b` = 100 squares, `a` coloured | $a$ |
  | `fraction-percent` | $\frac{a}{b} = ?\ \%$ | $100 a / b$ |
  | `percent-of` | $a\ \%$ of $b$ | $a \cdot b / 100$ |

- **FR-002**: The bar MUST have 2 to 12 parts for a fraction of a number. For percent it MUST have 2, 4, 5, or 10, so that one part is a whole number of percent and the percentage is one of 10, 20, 25, and so on. One part of a number MUST be 2 to 20.
- **FR-003**: An answer in percent MUST be read with or without a percent sign. Another answer with a percent sign gets input guidance.
- **FR-004**: The generators MUST be `fraction-of@1`, `hundred-grid@1`, `fraction-percent@1`, and `percent-of@1`. They MUST list questions by the number of parts, then the parts asked for, then the size of one part, all ascending. `percent-of@1` takes the percentage as parts of a bar (`coloured` of `parts`, in lowest terms), so that 10 % is drawn as often as 50 %.
- **FR-005**: A wrong answer MUST get exactly one code, in this precedence:
  - `share.`: `onePart`, `rest`, `notShared` (multiplied only), `subtracted`, `offByOne`, `generic`;
  - `grid.`: `rest`, `rows` (counted the full rows), `offByOne`, `generic`;
  - `convert.`: `onePart`, `rest`, `number` (wrote a number from the fraction), `tenths` (took the parts for tenths), `generic`;
  - `percent.`: `percentage` (wrote the percentage), `onePart`, `rest`, `divided` (by the percentage), `subtracted`, `offByOne`, `generic`.
- **FR-006**: The representations MUST be `part-bar`, `percent-bar`, and `hundred-grid`. A step that does not reveal the answer MUST NOT carry it or write it on the figure.
- **FR-007**: The visual components MUST be `percent-explorer` (`coloured`), `percent-bar-explorer` (`whole`), and the stepped `fraction-of` (`a`, `b`, `c`), `fraction-percent` (`a`, `b`), and `percent-of` (`a`, `b`).
- **FR-008**: A lesson MUST be taken to show the answer in any of these cases:
  - for the grid, it has a percent explorer;
  - for a part of a number, it writes the division that finds one part with its result, and, when more than one part is asked for, the multiplication with its result; or it steps through the question; or its percent-bar explorer passes it;
  - for a fraction as a percentage, it writes both in one equality, or the same two calculations with 100, or steps through it.
- **FR-009**: The lesson notation MUST have the percent sign and a division sign. Norwegian writes `12 : 4` and English `12 ÷ 4`; the content check and the disclosure rule MUST take them for the same mathematics, as they do 2,5 and 2.5.
- **FR-010**: There MUST be three skills, each with a lesson and a self-check: `numbers.fraction-of-a-number` after `numbers.fractions`, `numbers.percent` after `numbers.equal-fractions`, and `numbers.percent-of-a-number` after the other two.
- **FR-011**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all six families with help, and take the three self-checks, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-011.

## Assumptions

- Other percentages (15 %, 1 %), percentages above 100, increase and decrease, finding the percentage or the whole, and decimals come later.
- The lessons, their practice, and their checks are drafts; the educator review is still owed.

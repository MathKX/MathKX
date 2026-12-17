# Feature Specification: Fractions on a Bar and a Number Line

**Feature Branch**: `claude/fractions`
**Created**: 2026-12-17
**Status**: Draft
**Sources**:
- The owner, 2026-12-17: the content is too thin; fractions come after negative numbers.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng), in force from 1 August 2026, read on 2026-12-17. Its [aims after year 5](https://www.udir.no/lk20/mat01-06/kompetansemaal-og-vurdering/kv1024?lang=eng) ask for fractions as part of a whole, of a quantity, and of a division, and as numbers on the number line, for moving between representations, and for strategies for calculating with fractions.
- [Skill graph](../../docs/learning/skill-graph.md), [exercise experience](../../docs/design/exercise-experience.md): fraction bars for fractions.
- [Spec 015](../015-negative-numbers/spec.md): the pattern for a topic with several forms.
- DL-044: extended by the owner on 2026-12-17, so this ships as a draft before the educator review.

Three lessons, six exercise families, and three self-checks, and the first answer that is not a whole number.

## The order of the topics

The same curriculum places the topics the owner chose, and equations, like this. Skills stay independent of school years (ADR 0002); the table only checks that the order to build them in is sensible.

| Topic | Year in MAT01-06 |
|---|---|
| Fractions | 5 (calculation continues in 7 and 8) |
| Percent | 5 to 7 |
| Area and perimeter | 6 |
| Negative numbers | 7 |
| Powers and square roots | 8 |
| Pythagoras | 9 |

Negative numbers were built before topics that come earlier in school. Nothing depends on that: they share no prerequisite with fractions except addition. The rest of the order stands.

## User Scenarios & Testing

### User Story 1 – What a fraction is (Priority: P1)

A learner colours parts of a bar in a lesson, and then reads fractions off a bar and off a number line.

**Acceptance Scenarios**:

1. **Given** the lesson "What is a fraction?", **When** the learner chooses how many parts the bar has and colours some, **Then** the fraction is written and said in words, and the same number is shown on a line from 0 to 1.
2. **Given** a bar with 4 equal parts, 3 of them coloured:
   - **When** the learner answers 3/4 or 6/8, **Then** the answer is correct.
   - **When** the learner answers 4/3, 1/4, 3/1, or 3, **Then** the feedback names the likely slip.
3. **Given** a point on a number line from 0 to 1, **When** the learner has counted the marks instead of the spaces, **Then** the feedback says so.
4. **Given** either question, **When** the learner asks for visual help, **Then** the steps say what to count and where the number goes. Only the last step names the fraction.

### User Story 2 – Equivalent fractions (Priority: P1)

A learner works out $\frac{1}{2} = \frac{?}{6}$ and $\frac{6}{8} = \frac{?}{4}$.

1. **Given** the lesson, **When** the learner cuts every part of the bar into 2, 3, or more, **Then** the new fraction is written, and the coloured length stays the same.
2. **Given** $\frac{1}{2} = \frac{?}{6}$, **When** the learner answers 5 or 1, **Then** the feedback says that they added instead of multiplying, or kept the number.

### User Story 3 – Add and subtract with the same denominator (Priority: P1)

A learner works out $\frac{2}{5} + \frac{1}{5}$ and $\frac{5}{8} - \frac{2}{8}$.

1. **Given** $\frac{1}{4} + \frac{1}{4}$, **When** the learner answers 2/4 or 1/2, **Then** the answer is correct. **When** the learner answers 2/8, **Then** the feedback says that the parts are still quarters.

### User Story 4 – Check my understanding (Priority: P2)

Each skill has a four-question self-check, as spec 006 describes. Its summary writes each question and its answer.

### User Story 5 – The same for everyone (Priority: P1)

As in spec 015, and:
- a question that is a picture has the same information in words, with the number of parts and the number coloured, but not the fraction;
- coloured, added, and removed parts differ by pattern as well as by colour;
- fractions up to twelfths are read as words, "3 firedeler" and "3 quarters";
- a fraction is typed with a slash, which the field says, and the keyboard offers one.

### Edge Cases

- $\frac{1}{4} + \frac{3}{4}$ is a whole: 4/4 and 1 are both correct.
- 1/0 is no number. It gets input guidance, not a judgement.
- $\frac{1}{2} = \frac{?}{6}$: 3 is both the answer and the factor. The answer comes first.

## Requirements

- **FR-001**: The content contract MUST register these question forms, each judged by one validator:

  | Form | Question | Answer |
  |---|---|---|
  | `fraction-part` | a bar with `b` equal parts, `a` coloured | $\frac{a}{b}$ |
  | `fraction-point` | a line from 0 to 1 in `b` equal parts, a point after `a` | $\frac{a}{b}$ |
  | `equal-fraction` | $\frac{a}{b} = \frac{?}{c}$ | a whole number |
  | `fraction-sum` | $\frac{a}{c} + \frac{b}{c}$ | $\frac{a+b}{c}$, at most 1 |
  | `fraction-difference` | $\frac{a}{c} - \frac{b}{c}$ | $\frac{a-b}{c}$, above 0 |

- **FR-002**: A fraction answer MUST be read as a whole number, or as two whole numbers with a slash between. It MUST be compared as an exact number, so an equivalent fraction is correct. A lowest-terms answer is never demanded.
- **FR-003**: The generators MUST be `fraction-part@1` (for the first two forms), `equal-fraction@1`, `fraction-sum@1`, and `fraction-difference@1`. They MUST list questions by denominator, then by the other numbers, all ascending.
- **FR-004**: A wrong answer MUST get exactly one code, in this precedence:
  - `part.`: `count` (a whole number), `flipped`, `rest` (the part not coloured), `toRest` (coloured against not coloured), `generic`;
  - `point.`: `count`, `flipped`, `fromEnd`, `marks`, `generic`;
  - `same.`: `kept`, `added`, `factor`, `offByOne`, `generic`;
  - `fsum.` and `fdiff.`: `count`, `denominators` (sum only), `operation`, `offByOne`, `generic`.
- **FR-005**: The representations MUST be `fraction-bar`, `fraction-line`, `fraction-cut`, and `fraction-parts`, for 2 to 12 parts. A step that does not reveal the answer MUST NOT carry it or write it on the figure.
- **FR-006**: The visual components MUST be `fraction-explorer` (`parts`), `equal-fractions-explorer` (`a`, `b`), and the stepped `equal-fraction`, `fraction-sum`, and `fraction-difference` (`a`, `b`, `c`).
- **FR-007**: A lesson MUST be taken to show the answer in any of these cases:
  - for a picture question, it has a fraction explorer, with which the learner can make every such picture;
  - for $\frac{a}{b} = \frac{?}{c}$, it writes both fractions in one equality, steps through them, or has an explorer that passes both;
  - for a sum or difference, it writes the calculation and then a fraction equal to its result, or steps through it. A sum counts in either order.
- **FR-008**: There MUST be three skills, each with a lesson and a self-check: `numbers.fractions` after `numbers.addition-within-20`, and `numbers.equal-fractions` and `numbers.adding-fractions`, both after `numbers.fractions`.
- **FR-009**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all six families with help, and take the three self-checks, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-009.

## Assumptions

- A fraction of a quantity ($\frac{3}{4}$ of 12) comes with percent, which asks the same question.
- Different denominators, numbers above 1, and multiplication come later.
- The lessons, their practice, and their checks are drafts; the educator review is still owed.

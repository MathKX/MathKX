# Feature Specification: Multiplication and Division

**Feature Branch**: `claude/multiplication`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: the times tables are the sixth topic. No skill for multiplication or division of whole numbers exists yet, though area, powers, and a fraction of a number build on them.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng), read on 2026-12-18. The [aims after year 3](https://www.udir.no/lk20/mat01-06/kompetansemaal-og-vurdering/kv1022?lang=eng) ask for multiplication explored through counting and grouping, for representing it with numerals, text, tables, drawings, and objects, and for its properties, among them that the order of the factors does not matter. Those after [year 4](https://www.udir.no/lk20/mat01-06/kompetansemaal-og-vurdering/kv1023?lang=eng) ask for division by grouping and by sharing, and for division strategies, among them multiplication turned round.
- [Exercise capability model](../../docs/architecture/exercise-capability-model.md), scenario S1: a multiplication fact as an exact whole number, with equal groups and the link to division as help, and no timer.
- [Spec 018](../018-area-and-perimeter/spec.md): the rows of squares on a grid that this topic draws products with.
- DL-044: extended by the owner, so this ships as a draft before the educator review.

Three lessons, five exercise families, and three self-checks. They follow one picture: $4 \cdot 3$ is 4 groups of 3, or 4 rows of 3 squares; turned, it is 3 rows of 4, the same number; and $12 : 3$ asks how many rows of 3 make 12.

## User Scenarios & Testing

### User Story 1 – Multiplication as equal groups (Priority: P1)

A learner works out how many there are in equal groups, and then products from the 2, 3, 4, and 5 tables.

1. **Given** a picture of 4 groups with 3 in each, **When** the learner answers 7, **Then** the feedback says that the numbers were added, not the groups. **When** the learner answers 3 or 4, **Then** the feedback says that this is one group, or the number of groups. **When** the learner answers 9 or 15, **Then** the feedback says that a group is missing or extra.
2. **Given** the lesson, **When** the learner adds and removes rows and squares in each row, **Then** the product is written and said, with the same product turned round: $4 \cdot 3 = 12$ and $3 \cdot 4 = 12$.

### User Story 2 – The times tables (Priority: P1)

A learner works out any product of two numbers from 2 to 10.

1. **Given** $7 \cdot 8$, **When** the learner asks for visual help, **Then** 7 rows of 8 squares are drawn, the rows are marked one at a time, and the last step writes the running totals and $7 \cdot 8 = 56$.
2. **When** the learner answers 15, **Then** the feedback says that the numbers were added. **When** the learner answers 48 or 49, **Then** the feedback says that a row is missing or extra.

### User Story 3 – Division (Priority: P1)

A learner divides a number from a times table by one of its factors.

1. **Given** $12 : 3$, **When** the learner asks for visual help, **Then** 12 squares are laid in rows of 3, the rows are counted, and the last step writes $4 \cdot 3 = 12$, so $12 : 3 = 4$.
2. **When** the learner answers 36, **Then** the feedback says that the numbers were multiplied. **When** the learner answers 9, **Then** the feedback says that 3 was taken away once. **When** the learner answers 3, **Then** the feedback says that 3 is how many there are in each row, and the answer is the number of rows.

### User Story 4 – Check my understanding (Priority: P2)

Each skill has a four-question self-check, as spec 006 describes.

### User Story 5 – The same for everyone (Priority: P1)

As in spec 018, and:
- a product and a division are written in MathML and said in words: "4 ganger 3" and "12 delt på 3", "4 times 3" and "12 divided by 3";
- equal groups that are a question are described in words with their number and size;
- a screen reader can count the groups and the rows a step asks the learner to count, one item each, as in spec 019.

### Edge Cases

- $2 \cdot 2 = 2 + 2 = 4$: answering 4 is correct, so no slip is named.
- $16 : 4 = 4$: the answer is also the divisor; it is correct.
- $1 \cdot 7$: one row of 7; a row too many or too few is still named.
- The order of the factors does not matter for the answer, and the figure draws $a$ rows of $b$, as written.

## Requirements

- **FR-001**: The content contract MUST register these question forms, each judged by one validator. Every answer is a whole number.

  | Form | Prompt | Question | Answer |
  |---|---|---|---|
  | `groups-of` | `a`: the groups, `b`: in each | a picture of $a$ equal groups | $a \cdot b$ |
  | `times` | `a`, `b` | $a \cdot b$ | $a \cdot b$ |
  | `quotient` | `a`: the number divided, `b`: the divisor | $a : b$, in English $a ÷ b$ | $a / b$, a whole number |

- **FR-002**: Equal groups MUST have 2 to 5 groups of 1 to 6, so they fit a phone. A factor MUST be 1 to 10, so its rows fit a grid of 10 by 10. A division MUST have a divisor of 2 to 10 and an answer of 1 to 10.
- **FR-003**: An answer MUST be read as a whole number, with no unit.
- **FR-004**: The generators MUST be `product@1` (`a`, `b`: the factors) and `quotient@1` (`divisor`, `quotient`, giving the number divided and the divisor). They MUST list questions by their first parameter, then the second, both ascending.
- **FR-005**: A wrong answer MUST get exactly one code, in this precedence:
  - `groups.`: `added` ($a + b$), `count` (the number of groups), `size` (one group), `extra` (a group too many or too few), `offByOne`, `generic`;
  - `times.`: `added` ($a + b$), `row` (a row too many or too few, of either factor), `offByOne`, `generic`;
  - `quotient.`: `multiplied` ($a \cdot b$), `subtracted` ($a - b$), `divisor` ($b$ itself), `offByOne`, `generic`.
- **FR-006**: The representations MUST be `equal-groups` (for `groups-of`), `times-array` (for `times`), and `division-array` (for `quotient`). A step that does not reveal the answer MUST NOT carry it or write it; the running totals come on the last step only.
- **FR-007**: The visual components MUST be `times-explorer` (`width`: the squares in each row, `height`: the rows, 1–10), which adds and removes a row, or a square in each row, as the area explorer does, and the stepped `groups-of`, `times`, and `quotient` (`a`, `b`).
- **FR-008**: A lesson MUST be taken to show the answer in any of these cases:
  - for $a \cdot b$, it writes $a \cdot b$ or $b \cdot a$, with any multiplication sign, or $b$ added $a$ times, with the result; it steps through the same product, turned or not, as groups or as rows, or through a division of the product by $a$ or $b$; or its explorer can make it;
  - for $a : b$, it writes $a : b$ or $a ÷ b$ with the result, or the answer times $b$, either way round, with $a$; it steps through the same division, or the product of $b$ and the answer, turned or not; or its explorer can make it.
- **FR-009**: There MUST be three skills, each with a lesson and a self-check: `numbers.multiplication` after `numbers.addition-within-20`, `numbers.multiplication-tables` after `numbers.multiplication`, and `numbers.division` after `numbers.multiplication-tables`. `geometry.area` MUST also come after `numbers.multiplication`, and `numbers.fraction-of-a-number` after `numbers.division`.
- **FR-010**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all five families with help, and take the three self-checks, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-010.

## Assumptions

- Multiplying by 0, factors above 10, division with a remainder, and written methods come later.
- No question is timed and speed is not scored (scenario S1).
- The times-table lesson names strategies (doubling, 5 as half of 10, 9 as 10 less one row, turning the factors) without making the learner use one.
- The lessons, their practice, and their checks are drafts; the educator review is still owed.

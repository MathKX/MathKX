# Feature Specification: Powers, Square Roots, and Pythagoras

**Feature Branch**: `claude/powers-pythagoras`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-16 and 2026-12-18: the content is too thin; powers, square roots, and Pythagoras come after area and perimeter, as the fifth topic.
- [Spec 016](../016-fractions/spec.md), whose reading of MAT01-06 places powers and square roots in year 8 and Pythagoras in year 9.
- [Spec 018](../018-area-and-perimeter/spec.md): the squares on a grid that this topic starts from.
- DL-044: extended by the owner, so this ships as a draft before the educator review.

Three lessons, five exercise families, and three self-checks. They follow one idea, from area: $7^2$ is the area of a square 7 by 7, $\sqrt{49}$ is the side of a square of 49 squares, and Pythagoras compares the squares on the sides of a right triangle.

## User Scenarios & Testing

### User Story 1 – Powers (Priority: P1)

A learner works out square numbers, and then powers with other exponents.

1. **Given** the lesson, **When** the learner makes a square on a grid larger or smaller, **Then** its side, its area as a square number, and the square root of that area are written and said.
2. **Given** $7^2$, **When** the learner answers 14, **Then** the feedback says that $7^2$ is 7 times 7, not 7 times 2. **When** the learner answers 9, **Then** the feedback says that they added. **When** the learner answers 42 or 56, **Then** the feedback says that a row is missing or extra.
3. **Given** $3^4$, **When** the learner answers 12, **Then** the feedback says that the exponent counts factors. **When** the learner answers 64, **Then** the feedback says that the base and the exponent were swapped. **When** the learner answers 27 or 243, **Then** the feedback says that there is one factor too few or too many.

### User Story 2 – Square roots (Priority: P1)

A learner finds the square root of a square number.

1. **Given** $\sqrt{49}$, **When** the learner asks for visual help, **Then** a square of 49 squares is drawn, its rows are counted, and the last step writes $7 \cdot 7 = 49$.
2. **Given** $\sqrt{36}$, **When** the learner answers 18, **Then** the feedback says that the square root is not half the number. **When** the learner answers 36, **Then** the feedback says that the answer is a side, not the area.

### User Story 3 – The Pythagorean theorem (Priority: P1)

A learner works out the longest side of a right triangle from the two shorter sides, and a shorter side from the other two.

1. **Given** a triangle with sides of 6 cm and 8 cm around the right angle, **When** the learner asks for help, **Then** a square is drawn on each short side with its area, then the square on the longest side with their sum, and the last step takes its square root. **When** the learner answers 10, 10 cm, or 10cm, **Then** the answer is correct.
2. **When** the learner answers 14, **Then** the feedback says that the sides were added, not their squares. **When** the learner answers 100, **Then** the feedback says that this is the area of the square, and its side is the answer.
3. **Given** a triangle whose longest side is 13 cm and one short side 5 cm, **When** the learner answers 8, **Then** the feedback says that the sides were subtracted, not their squares. **When** the learner answers 144, **Then** the feedback says to take the square root.

### User Story 4 – Check my understanding (Priority: P2)

Each skill has a four-question self-check, as spec 006 describes.

### User Story 5 – The same for everyone (Priority: P1)

As in spec 018, and:
- an exponent and a square root are written in MathML and said in words: "7 opphøyd i 2" and "kvadratroten av 49", "7 to the power of 2" and "the square root of 49";
- a triangle that is a question is described in words with its known sides, and the square on each side is marked by its number as well as by colour.

### Edge Cases

- $2^2 = 2 \cdot 2 = 2 + 2 = 4$: answering 4 is correct whatever the reasoning, so no slip is named.
- $\sqrt{4} = 2$ is also half of 4; the answer is correct.
- A square on a grid shows its side, as a rectangle shows its rows; no step before the last writes the side as the answer.
- A triangle has its right angle at the bottom left, so the two short sides are across and up, and either may be the longer.

## Requirements

- **FR-001**: The content contract MUST register these question forms, each judged by one validator. Every answer is a whole number.

  | Form | Prompt | Question | Answer |
  |---|---|---|---|
  | `square-number` | `a`, `b` = 2 | $a^2$ | $a \cdot a$ |
  | `power` | `a`, `b` | $a^b$ | $a$ multiplied by itself $b$ times |
  | `square-root` | `a`, `b` = 2 | $\sqrt{a}$ | the whole number whose square is $a$ |
  | `hypotenuse` | `a`, `b`: the short sides, in cm | a right triangle | $\sqrt{a^2 + b^2}$ cm |
  | `leg` | `a`: a short side, `b`: the longest, in cm | a right triangle | $\sqrt{b^2 - a^2}$ cm |

- **FR-002**: A square number MUST have a side of 1 to 10, and a square root a root of 1 to 10, so the square fits a grid. A power MUST have a base of 2 to 10, an exponent of 2 to 6, and a value of at most 1000. A triangle MUST have whole sides of at most 30 cm, and short sides of at least 3 cm.
- **FR-003**: A side in cm MUST be read with or without `cm` after it, as in spec 018.
- **FR-004**: The generators MUST be `power@1` (`base`, `exponent`), `square-root@1` (`root`, giving the square and 2), `right-triangle@1` (`a`, `b`: the short sides), and `right-triangle-leg@1` (`a`: a short side, `b`: the longest side). They MUST list questions by `a`, then `b`, both ascending.
- **FR-005**: A wrong answer MUST get exactly one code, in this precedence:
  - `square.`: `doubled` ($2a$), `added` ($a + 2$), `row` (a row too many or too few), `offByOne`, `generic`;
  - `power.`: `multiplied` ($a \cdot b$), `added` ($a + b$), `swapped` ($b^a$), `factor` (one factor too few or too many), `offByOne`, `generic`;
  - `root.`: `halved`, `same` (the square itself), `offByOne`, `generic`;
  - `hypotenuse.`: `squares` (the sum of the squares, with no root), `added` ($a + b$), `subtracted` (one leg taken from the other, $|a − b|$), `offByOne`, `generic`;
  - `leg.`: `squares` (the difference of the squares, with no root), `subtracted` ($b - a$), `added` (the root of the sum of the squares, or $a + b$), `offByOne`, `generic`.
- **FR-006**: The representations MUST be `grid-square` (for `square-number` and `square-root`), `repeated-factors` (for `power`), and `right-triangle` (for `hypotenuse` and `leg`). A step that does not reveal the answer MUST NOT carry it or write it.
- **FR-007**: The visual components MUST be `square-explorer` (`side`), which makes a square on a grid one square larger or smaller, and the stepped `square-number`, `power`, `square-root` (`a`, `b`), `hypotenuse`, and `leg` (`a`, `b`).
- **FR-008**: A lesson MUST be taken to show the answer in any of these cases:
  - for $a^b$, it writes $a^b$ or the $b$ factors of $a$ with the result; it steps through the same power; or, for $b = 2$, its square explorer can make it;
  - for $\sqrt{a}$, it writes $\sqrt{a}$ with the result, or the root times itself or squared with $a$; it steps through the same square root, or the square of the same root as a square number or a power; or its square explorer can make it;
  - for a triangle, it writes $\sqrt{x^2} = x$ for the side $x$ asked, the last step of either form; it works out the whole triangle, the square of each short side and $\sqrt{c^2} = c$, which also gives a short side from the other; or it steps through the same triangle, mirrored or not, with either form;
  - an exponent may be written with or without braces: $3^{4}$ is $3^4$.
- **FR-009**: There MUST be three skills, each with a lesson and a self-check: `numbers.powers` after `geometry.area`, `numbers.square-roots` after `numbers.powers`, and `geometry.pythagorean-theorem` after `numbers.square-roots` and `geometry.area-perimeter`. They replace the placeholders of the same ids; `numbers.powers` no longer has `numbers.integer-operations` as a prerequisite.
- **FR-010**: The lesson notation MUST take $\sqrt{a}$, written `\sqrt{a}`, rendered as MathML `msqrt`.
- **FR-011**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all five families with help, and take the three self-checks, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-011.

## Assumptions

- Negative bases, an exponent of 0 or 1, roots that are not whole, cube roots, and the converse of the theorem come later.
- In help and lessons, triangles are drawn to scale, and the squares on their sides too, so the squares' sizes agree with their areas. For a leg the service sends the missing side's size to draw, as it sends the side of the square-root grid; the figure marks that side "?" and only the last step names it. The question's own triangle for a leg is a sketch, because the question alone gives no size for the missing side; the hypotenuse's question is drawn to scale.
- The lessons, their practice, and their checks are drafts; the educator review is still owed.

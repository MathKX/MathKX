# Feature Specification: Area and Perimeter

**Feature Branch**: `claude/area-perimeter`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-16 and 2026-12-18: the content is too thin; area and perimeter come after percent.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng), read on 2026-12-18. The [aims after year 6](https://www.udir.no/lk20/mat01-06/kompetansemaal-og-vurdering/kv1025?lang=eng) ask for strategies for measuring and calculating area and perimeter, and for area through partitioning. Those after [year 3](https://www.udir.no/lk20/mat01-06/kompetansemaal-og-vurdering/kv1022?lang=eng) start measuring area with units.
- [Spec 016](../016-fractions/spec.md), which placed area and perimeter in year 6, after percent in the owner's order.

Three lessons, six exercise families, and three self-checks. They follow one idea: perimeter is the way around a figure, counted in lengths; area is what covers it, counted in squares. A rectangle is counted in rows, and a figure that is not a rectangle is cut into rectangles.

## User Scenarios & Testing

### User Story 1 – Perimeter (Priority: P1)

A learner works out the perimeter of a rectangle on a grid, and of one with its side lengths given in centimetres.

1. **Given** the lesson, **When** the learner makes the rectangle wider, narrower, taller, or lower, **Then** the sum of its four sides is written and said.
2. **Given** a rectangle 5 squares wide and 3 high, **When** the learner answers 8, **Then** the feedback says that they went only half the way around. **When** the learner answers 15, **Then** the feedback says that this is the area. **When** the learner answers 12, **Then** the feedback says that they counted the squares along the edge, not their sides.
3. **Given** a rectangle of 7 cm by 4 cm, **When** the learner answers 22, 22 cm, or 22cm, **Then** the answer is correct. **When** the learner answers 18 or 15, **Then** the feedback says that one side is missing.

### User Story 2 – Area (Priority: P1)

A learner works out the area of a rectangle on a grid, and of one with its side lengths given.

1. **Given** the lesson, **When** the learner changes the rectangle, **Then** the number of rows, the squares in each, and the area are written and said.
2. **Given** a rectangle 6 squares wide and 4 high, **When** the learner answers 20, **Then** the feedback says that this is the perimeter. **When** the learner answers 10, **Then** the feedback says that they added the sides. **When** the learner answers 18 or 30, **Then** the feedback says that a row is missing or extra.
3. **Given** a rectangle of 7 cm by 4 cm, **When** the learner answers 28, 28 cm², or 28 cm2, **Then** the answer is correct.

### User Story 3 – Area and perimeter of a composite figure (Priority: P1)

A learner works out the area and the perimeter of an L-shaped figure on a grid: a rectangle with a rectangle cut from one corner.

1. **Given** the figure, **When** the learner asks for visual help with the area, **Then** the figure is cut into two rectangles, each area is found, and the two are added.
2. **Given** the figure, **When** the learner answers with the area of the whole rectangle, **Then** the feedback says that the corner is cut away.
3. **Given** the figure, **When** the learner asks for help with the perimeter, **Then** each of its six sides is counted, and the sides are added. **When** the learner leaves out the sides of the cut, **Then** the feedback says so.

### User Story 4 – Check my understanding (Priority: P2)

Each skill has a four-question self-check, as spec 006 describes.

### User Story 5 – The same for everyone (Priority: P1)

As in spec 017, and:
- a figure that is a question is described in words with its sizes, but not its area or perimeter;
- the sides a step names are marked by pattern and number as well as by colour, and rows by pattern;
- a unit after the answer field is written and said, and may also be typed.

### Edge Cases

- A square is a rectangle: 3 by 3 is asked, and its sides are named as for any rectangle.
- 2 by 2 on a grid: the area, half the way around, and the squares along the edge are all 4. The feedback names the area, which comes first.
- 2 by n on a grid: every square is on the edge, so counting them gives the area, not a slip.
- An L-shape always has its perimeter equal to that of the rectangle around it. The lesson says so; the help counts the six sides.

## Requirements

- **FR-001**: The content contract MUST register these question forms, each judged by one validator. Every answer is a whole number. `a` is the width and `b` the height; an L-shape has a rectangle `c` wide and `d` high cut from its top right corner.

  | Form | Question | Answer |
  |---|---|---|
  | `grid-perimeter` | a rectangle on a grid | $2(a + b)$ |
  | `side-perimeter` | a rectangle with its sides in cm | $2(a + b)$ cm |
  | `grid-area` | a rectangle on a grid | $ab$ squares |
  | `side-area` | a rectangle with its sides in cm | $ab$ cm² |
  | `l-area` | an L-shape on a grid | $ab - cd$ squares |
  | `l-perimeter` | an L-shape on a grid | $2(a + b)$ |

- **FR-002**: A rectangle on a grid MUST be 1 to 10 squares each way, and one with sides in cm 1 to 20 cm. An L-shape MUST be 3 to 10 wide and high, and its cut at least 1 and less than each side.
- **FR-003**: A perimeter in cm MUST be read with or without `cm` after it, and an area in cm² with or without `cm²`, `cm2`, or `cm^2`. Another unit gets input guidance.
- **FR-004**: The generators MUST be `rectangle@1` (for the first four forms) and `l-shape@1`. They MUST list questions by the width, then the height, then the cut's width and height, all ascending.
- **FR-005**: A wrong answer MUST get exactly one code, in this precedence:
  - `around.`: `area`, `half` (two sides), `squares` (the squares along the edge, when both sides are at least 3, so not every square is on it), `offByOne`, `generic`;
  - `perimeter.`: `area`, `half`, `threeSides`, `offByOne`, `generic`;
  - `squares.`: `perimeter`, `added`, `edge` (only the squares along the edge, when both sides are at least 3), `row` (a row or column too many or too few), `offByOne`, `generic`;
  - `area.`: `perimeter`, `added`, `row`, `offByOne`, `generic`;
  - `split.`: `whole` (the rectangle without the cut), `cut`, `added` (the cut added), `onePart` (one of the two rectangles, cut either way), `perimeter`, `offByOne`, `generic`;
  - `outline.`: `area` (the L-shape's area, or the area of the rectangle around it when that is no missed side), `missed` (one or both sides of the cut left out), `offByOne`, `generic`.
- **FR-006**: The representations MUST be `grid-rectangle`, `side-rectangle`, and `grid-l-shape`, each with steps for its perimeter and its area. A step that does not reveal the answer MUST NOT carry it or write it on the figure.
- **FR-007**: The visual components MUST be `perimeter-explorer` and `area-explorer` (`width`, `height`), which change a rectangle on a grid one square at a time, and the stepped `grid-perimeter`, `side-perimeter`, `grid-area`, `side-area` (`a`, `b`), `l-area`, and `l-perimeter` (`a`, `b`, `c`, `d`).
- **FR-008**: A lesson MUST be taken to show the answer in any of these cases:
  - for a perimeter of `a` by `b`, it writes the four sides added in one of the orders the steps use, or $2 \cdot (a + b)$, with the result; it steps through the perimeter of the same rectangle, either way round; or its perimeter explorer can make it. An L-shape's perimeter counts as that of the rectangle around it, and also when the lesson steps through the same L-shape;
  - for an area of `a` by `b`, it writes $a \cdot b$ in either order with the result; it steps through the area of the same rectangle, either way round; or its area explorer can make it;
  - for the area of an L-shape, it writes $ab - cd$, or the two rectangles of either cut added, each with its factors in either order, with the result; or it steps through the same L-shape.
- **FR-009**: There MUST be three skills, each with a lesson and a self-check: `geometry.perimeter` and `geometry.area`, both after `numbers.addition-within-20`, and `geometry.area-perimeter` after both. The last replaces the placeholder of the same id, whose prerequisite `numbers.integer-operations` it no longer has.
- **FR-010**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all six families with help, and take the three self-checks, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-010.

## Assumptions

- Figures with sides in cm are sketches, not drawn to scale; figures on a grid are.
- Other units (m, mm, m²), converting between them, triangles, circles, a missing side, and figures with more than one cut come later.
- The lessons, their practice, and their checks are drafts; the educator review is still owed.

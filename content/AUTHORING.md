# Authoring guide: lessons, exercise definitions, skill names, ladders, and self-checks

This guide documents every field, directive, and attribute the content check enforces. It is the pilot contract (`schemaVersion` `0.1-pilot`), defined by [spec 001](../specs/001-pilot-content-contract/spec.md); it is not Exercise Format v1. When the check reports something this guide does not explain, the guide has a defect: please open an issue.

Run the check with:

```bash
npm run validate
```

It never stops at the first problem. Each line reads `path[:line] field: message (expected)`; fix what it names, run again.

## 1. Add a lesson

1. Copy `content/_templates/lesson/` to `content/lessons/<lesson-id>/`. The folder name is the lesson's `id`.
2. Fill in `lesson.json`, then write `nb.md` and `en.md`. Delete the `_comment` line and every `<placeholder>`.
3. Put images under `assets/` and give each one alternative text in both languages.
4. Run `npm run validate`.

### `lesson.json`

| Field | Required | Type and rule |
| --- | --- | --- |
| `$schema` | yes | `../../../schemas/lesson.schema.json` |
| `schemaVersion` | yes | `"0.1-pilot"` |
| `id` | yes | Lowercase letters, digits, `.` and `-`; equals the folder name; unique across lessons |
| `version` | yes | Integer ≥ 1; raise it when the lesson changes meaningfully |
| `status` | yes | `draft`, `pilot`, or `released`; `released` requires both translations |
| `skills` | yes | One or more skill IDs from `content/skills/`; the skills this lesson teaches |
| `prerequisites` | no | Skill IDs a learner should know first |
| `relatedSkills` | no | Skill IDs this lesson connects to |
| `relatedLessons` | no | Lesson IDs (folder names) |
| `practice` | yes (may be empty) | List of `{ "definition": "<id>", "version": <int> }`; each must exist under `content/exercises/`, and each must have a `:::practice` directive in every language file |
| `visuals` | no | Registered visual component types the body may embed (see section 5); every `:::visual` must use a listed type |
| `translations` | yes | Exactly `{ "nb": "nb.md", "en": "en.md" }` |

A lesson has no `check` field: a self-check names its skill in its own file under `content/checks/` (section 10), and the check tells you to remove the line. A `practice` entry whose definition serves a skill not listed in `skills` is a warning, not an error: a lesson may send learners to a related skill.

### `nb.md` and `en.md`

Front matter between `---` fences with exactly two keys:

```yaml
---
title: Tiervenner – tall som blir 10
objective: Du lærer hvilke tallpar som sammen blir 10.
---
```

The body is CommonMark with GitHub tables. Rules the check enforces:

- **Headings.** Level 2 and 3 headings carry an anchor: `## Alle tiervennene {#pairs}`. Anchors are unique in a file, and the two languages have the same set of anchors; their order may differ.
- **Tables** need the delimiter row under the header, or generic renderers show them as text:

  ```markdown
  | Par | Regnestykke |
  | --- | --- |
  | 3 og 7 | $3 + 7 = 10$ |
  ```

- **Images** are `![alternative text](assets/file.svg)`; the file must exist and the alternative text must not be empty.
- **Links** to files or `#anchors` must resolve; external links are not checked.
- **Mathematics** goes in `$…$` (inline) or `$$…$$` (display) and must use the pilot grammar (section 6).
- **Prose is free.** Wording, sentence order, and paragraph structure may differ between languages. What must agree is listed in section 4.
- Only `nb.md` and `en.md` may exist; another `*.md` in the folder is reported as unsupported until that language is a release requirement.

## 2. Directives

Interactive elements are container directives: an opening line `:::name{attr="value" …}`, an optional body, and a closing `:::` line. Attribute values are always double-quoted.

| Directive | Attributes | Body | Translated? |
| --- | --- | --- | --- |
| `:::visual{type="…" …}` | `type`: a registered component; then the component's own attributes (section 5) | empty | no attribute is translated; all must be identical in both languages |
| `:::example{title="…" id="…"}` | `title`: non-empty, written in that language; `id`: unique in the file, heading anchors included, shared by both languages | Markdown, may contain mathematics and lists | `title` only |
| `:::practice{definition="…" version="…"}` | `definition` and `version` of an exercise definition that is listed in `lesson.json` `practice` | empty | no |

Unknown directive names and unknown or out-of-range attributes are reported with the registered set.

## 3. The pilot lesson

`content/lessons/number-bonds-to-ten/` is the reference: a ten-frame explorer, a worked example with display mathematics, a make-ten visual, a table, an image with alternative text, and two practice entry points.

## 4. What the two languages must share

The check compares `nb.md` and `en.md` by structure and mathematics, never by prose:

| Compared | Rule |
| --- | --- |
| Anchors | Same set (order free) |
| Directives | Same multiset by identity: `visual` by `type`, `example` by `id`, `practice` by `definition` and `version`; matched visuals must have identical attributes |
| Mathematics | Per section (between anchored headings), the same multiset of expressions after normalization: `2,5` equals `2.5`, whitespace is ignored, `*` equals `·`, `-` equals `−`, `x²` equals `x^2`; `3 + 7` and `7 + 3` are different expressions because the author chose the order |
| `example` titles | Present and non-empty in each language; otherwise free |

A divergence names the file, the line, the element, and the value in the other language, for example `en.md:32 directive visual{type="ten-frame-explorer"}: attribute start is "4" here and "3" in nb.md`.

## 5. Registries: what the code provides

`content/registry/` holds reviewed lists of what tested code implements. They carry names, versions, bounds, and shapes, never logic. Change a registry only together with the code it describes.

| File | Entries | Used by |
| --- | --- | --- |
| `generators.json` | `name`, `version`, optional `relation` (a named quantity relation the tooling implements: `sum-of-two-operands`, `unknown-addend` for $x + a = b$, `unknown-factor` for $ax = b$, `two-step` for $ax + c = b$, `both-sides` for $ax + c = dx + b$, `missing-part-to-ten` for $a + ? = 10$, `integer-sum` and `integer-difference` for $a + b$ and $a − b$ with numbers that may be negative, `fraction-part`, `equal-fraction`, `fraction-sum`, and `fraction-difference` for fractions, and `fraction-of`, `hundred-grid`, `fraction-percent`, and `percent-of` for a part of a whole, `rectangle` and `l-shape` for figures, `power` and `square-root` for $a^b$ and $\sqrt{a}$, `right-triangle` and `right-triangle-leg` for the sides of a right triangle, `product` and `quotient` for $a \cdot b$ and $a : b$, and `signed-product` and `signed-quotient` for the same with a negative number, `unlike-fraction-sum` and `unlike-fraction-difference` for $\frac{a}{b} \pm \frac{c}{d}$, `signed-equation` for $ax + c = b$ with negative numbers, `plus-times`, `minus-times`, and `brackets-times` for the order of operations, `common-factor` and `common-multiple` for the greatest common factor and the least common multiple, `round` for rounding to the nearest ten or hundred, `place-value` for what a digit is worth, `length-unit` for a length in another unit, `time-unit` for a time in another unit, `volume-unit` for a volume in another unit, `mass-unit` for a mass in another unit, `missing-angle` for the missing angle of a figure, `mean` for the mean of three numbers, `cuboid` for the volume of a box, `cuboid-surface` for its surface area, `triangle-area` for the area of a triangle, `parallelogram-area` for the area of a parallelogram, `trapezoid-area` for the area of a trapezoid, `circle-circumference` for the circumference of a circle, `cylinder-volume` for the volume of a cylinder, `circle-diameter` for the diameter or the radius of a circle from its circumference, `circle-area` for the area of a circle, `substitution` for putting a number in an expression, `distance` for how far a car goes at a speed for some hours, `slope` for the slope of the line through two points, `intercept` for where that line crosses the y axis, `range` for the range of four numbers, `median` for the median of four numbers, `probability` for the probability of drawing a red ball from a bag, `sequence` for a term of a sequence that changes by the same amount each time, `fraction-product` for a fraction times a fraction, `fraction-quotient` for a fraction divided by a fraction, `decimal-sum` for a decimal plus a decimal, `decimal-difference` for a decimal taken from a decimal, `decimal-product` for a decimal times a number, `decimal-quotient` for a decimal divided by a number, `fraction-decimal` for a fraction as a decimal, `decimal-fraction` for a decimal as a fraction, `decimal-shift` for a decimal times 10 or 100, `place-quotient` for a number divided by 10 or 100, `decimal-round` for a decimal to round, `mixed-fraction` for a mixed number as one fraction, `fraction-mixed` for a fraction as a mixed number, `simplify-fraction` for a fraction in lowest terms, `fraction-times` for a whole number times a fraction, `fraction-share` for a fraction divided by a whole number, `whole-by-fraction` for a whole number divided by a fraction, `unit-rate` for going through one, `ratio-share` for sharing in a ratio, `discount` for a price cut by a percent, `markup` for a price raised by a percent, `find-percent` for the percentage a part is of a whole, `percent-whole` for the whole from a part and its percent, `cut-percent` for the percentage a price is cut by, `rise-percent` for the percentage a price is raised by, `perimeter-side` for a side from the perimeter, `area-side` for a side from the area, `box-height` for a box's height from its volume, and `mean-missing` for the missing number from the mean), optional `constraints` (names), `parameters` (parameter → `{ quantity, min, max }` domain), `produces` | generated definitions |
| `validators.json` | `name`, `version`, `form` (the question form it judges: `addition`, `unknown-addend`, `unknown-factor`, `two-step`, `both-sides`, `missing-part`, `integer-sum`, `integer-difference`, `fraction-part`, `fraction-point`, `equal-fraction`, `fraction-sum`, `fraction-difference`, `fraction-of`, `hundred-grid`, `fraction-percent`, `percent-of`, `grid-perimeter`, `side-perimeter`, `grid-area`, `side-area`, `l-area`, `l-perimeter`, `square-number`, `power`, `square-root`, `hypotenuse`, `leg`, `groups-of`, `times`, `quotient`, `signed-product`, `signed-quotient`, `unlike-fraction-sum`, `unlike-fraction-difference`, `signed-equation`, `plus-times`, `minus-times`, or `brackets-times`; a generated definition's generator must make that form), `artifact` (the response shape; `{ "type": "integer", "min", "max" }` `{ "type": "fraction" }`, `{ "type": "decimal" }`, or `{ "type": "mixed" }`), `emits` (misconception codes) | every definition |
| `representations.json` | `name`, `role` (`help`, `explanation`), `forms` (question forms whose steps it draws), `reads` (quantities it needs), `supports` (quantity → `{ min, max }` it can show) | definitions, visual components |
| `visual-components.json` | `type`, `attributes` (name → `{ type: integer or string, min, max, required }`), optional `representation` link, optional `form` (the question form its numbers make; absent means addition) | `:::visual` directives and `lesson.json` `visuals` |
| `misconception-codes.json` | `code`, `validator` | definitions |

Pilot components: `ten-frame-explorer` (`start` 0–10), `groups` (`a`, `b` 1–9, sum 2–10), `make-ten` (`a`, `b` 1–9, sum 11–18). For `groups` and `make-ten`, `a` and `b` are checked together against the linked representation's bounds, so `groups` with `a="9" b="9"` is rejected.

`balance-explorer` (`a` 1–9, `b` 2–15) shows $x + a = b$ on a balance scale; the learner takes weights off either pan and sees the scale tip or stay level (specs/008). `b` must be greater than `a`, so that $x$ is at least 1; `a="5" b="5"` is rejected.

Equations (specs/009): the generator `unknown-addend@1` makes $x + a = b$ from the parameters `addend` ($a$), `unknown` ($x$), and `total` ($b$); the validator `equation-answer@1` judges $x$ and emits `eq.added`, `eq.total`, `eq.addend`, `eq.offByOne`, and `eq.generic`; the representation `balance` (addend 1–9, unknown 1–14, total 2–15) gives the help and explanation. The validator decides how practice asks the question, so an equation definition needs no other field; pairing a validator with a generator of another form is an error. A self-check may list equation definitions of any form ([spec 013](../specs/013-equation-checks/spec.md)). `content/exercises/algebra/within-10.json` is the reference.

Equations $ax = b$ (specs/010): the generator `unknown-factor@1` (parameters `factor`, `unknown`, `product`), the validator `factor-answer@1` (form `unknown-factor`; codes `fac.multiplied`, `fac.total`, `fac.subtracted`, `fac.factor`, `fac.offByOne`, `fac.generic`), and the representation `balance-sharing` (factor 2–4, unknown 1–5, product 2–20) for help and explanation; `content/exercises/algebra/times.json` is the reference. `balance-sharing-explorer` (`a` 2–4, `b` 2–20) shows $ax = b$ as $a$ boxes and $b$ weights that the learner shares into equal groups; `b` must be `a` times a whole number from 1 to 5, so `a="3" b="10"` is rejected.

Two-step equations $ax + c = b$ (specs/011): the generator `two-step@1` (parameters `factor`, `addend`, `unknown`, `total`; it produces `a`, `b`, and `c`), the validator `two-step-answer@1` (form `two-step`; codes `two.notShared`, `two.addedFirst`, `two.divideFirst`, `two.factorAsAddend`, `two.offByOne`, `two.generic`), and the representation `balance-two-step` (factor 2–3, addend 1–6, unknown 1–5, total 3–20) for help and explanation; `content/exercises/algebra/two-step.json` is the reference. A fixed task gives `a`, `b`, and `c` in its prompt, and `b − c` must be a positive multiple of `a`. `balance-two-step-explorer` (`a` 2–3, `c` 1–6, `b` 3–20) shows $ax + c = b$ as $a$ boxes and $c$ loose weights against $b$ weights: the learner takes the loose weights off both pans, then shares; `b − c` must be `a` times a whole number from 1 to 5, so `a="2" c="3" b="10"` is rejected.

Equations with $x$ on both sides, $ax + c = dx + b$ (specs/012): the generator `both-sides@1` (parameters `factor` for $a − d$, the boxes left once the boxes on the right are off, `rightBoxes` for $d$, `addend`, `unknown`, `total`; it produces `a`, `b`, `c`, and `d`), the validator `both-sides-answer@1` (form `both-sides`; codes `both.notShared`, `both.ignoredRight`, `both.addedBoxes`, `both.addedWeights`, `both.offByOne`, `both.generic`), and the representation `balance-both-sides` (factor 2–3, rightBoxes 1–2, addend 1–5, unknown 1–5, total 3–20) for help and explanation; `content/exercises/algebra/both-sides.json` is the reference. A fixed task gives `a`, `b`, `c`, and `d` in its prompt, with $d$ at least 1, $a − d$ at least 1, and $b − c$ a positive multiple of $a − d$. `balance-both-sides-explorer` (`a` 3–5, `c` 1–5, `d` 1–2, `b` 3–20) shows $ax + c = dx + b$ as boxes and weights on both pans: the learner takes boxes and loose weights off both pans, in either order, then shares; `a − d` must be 2 or 3 and `b − c` must be `a − d` times a whole number from 1 to 5, so `a="3" c="2" d="2" b="8"` is rejected.

The missing part that makes ten, $a + ? = 10$ (specs/014): the generator `missing-part-to-ten@1` (one parameter, `part`, within 0–10; the whole is always 10, and it produces `a` and `b`), the validator `missing-part-answer@1` (form `missing-part`; codes `bond.total`, `bond.added`, `bond.part`, `bond.offByOne`, `bond.generic`), and the representation `ten-frame` (part 0–10, whole 10) for help and explanation; `content/exercises/numbers/missing-part-to-ten.json` is the reference. A fixed task gives `a` and `b` with $a$ at least 0 and $b$ at least $a$; the ten-frame draws it only when $b$ is 10. A lesson with a `ten-frame-explorer` shows every missing part of ten, so a practice question opened from such a lesson passes through the lesson gate.

Adding and subtracting with numbers that may be negative, $a + b$ and $a − b$ (specs/015): the generators `integer-sum@1` and `integer-difference@1` (parameters `first` for $a$ and `second` for $b$, both −20 to 20, and `result`, −40 to 40; $b = 0$ is never asked), the validators `integer-sum-answer@1` and `integer-difference-answer@1` (forms `integer-sum` and `integer-difference`; codes `sum.` or `diff.` followed by `sign`, `direction`, `droppedSign`, `offByOne`, and `generic`), and the representation `number-line` (start and end −10 to 10) for help and explanation of both. `content/exercises/numbers/add-a-negative.json` is the reference. A new family with whole numbers on the line needs content files only: choose the bounds. A fixed task gives `a` and `b` with $b$ other than 0.

`number-line-explorer` (`start` −10 to 10) lets the learner move one step at a time and writes the calculation so far. `number-line-sum` and `number-line-difference` (`a`, `b`) step through one calculation; the result must stay within −10 to 10. An explorer shows every $a + n$ and $a − n$ from its `start`, so a practice question that starts there passes through the lesson gate, and so does one that the lesson writes with its result, also with steps between, as in $5 + (−3) = 5 − 3 = 2$. Write a negative number after an operator in brackets.

Fractions (specs/016) have five forms, each with a validator named after it, such as `fraction-sum-answer@1`:

| Form | Question | Generator and parameters | Representation | Codes |
| --- | --- | --- | --- | --- |
| `fraction-part` | a bar with $b$ equal parts, $a$ coloured | `fraction-part@1`: `coloured`, `parts` | `fraction-bar` | `part.`: `count`, `flipped`, `rest`, `toRest`, `generic` |
| `fraction-point` | a number line from 0 to 1 in $b$ equal parts, a point after $a$ | `fraction-part@1` | `fraction-line` | `point.`: `count`, `flipped`, `fromEnd`, `marks`, `generic` |
| `equal-fraction` | $\frac{a}{b} = \frac{?}{c}$ | `equal-fraction@1`: `from` for $b$, `to` for $c$ | `fraction-cut` | `same.`: `kept`, `added`, `factor`, `offByOne`, `generic` |
| `fraction-sum` | $\frac{a}{c} + \frac{b}{c}$, at most 1 | `fraction-sum@1`: `parts` for $c$ | `fraction-parts` | `fsum.`: `count`, `denominators`, `operation`, `offByOne`, `generic` |
| `fraction-difference` | $\frac{a}{c} − \frac{b}{c}$, above 0 | `fraction-difference@1`: `parts` for $c$ | `fraction-parts` | `fdiff.`: `count`, `operation`, `offByOne`, `generic` |

Every denominator is from 2 to 12, also in a fixed task. `equal-fraction` asks for a whole number; the others ask for a fraction, which the learner writes as `3/4`, and every equivalent fraction is correct. A fixed task gives `a`, `b`, and `c` where the form has one, and writes its answer as text: `"validation": { "answer": "3/4" }`. `content/exercises/numbers/read-a-bar.json` is the reference.

`fraction-explorer` (`parts` 2–12) lets the learner choose the number of parts and colour them, with the same number on a line from 0 to 1. `equal-fractions-explorer` (`a`, `b`, with $\frac{a}{b}$ between 0 and 1 and $b$ at most 6) cuts every part into more pieces. `equal-fraction`, `fraction-sum`, and `fraction-difference` (`a`, `b`, `c`) step through one question. A practice question passes through the lesson gate when the lesson has a fraction explorer and the question is a picture, or when the lesson writes the question with its result or passes both fractions in a visual. Write fractions in lessons as `\frac{3}{4}`.

A part of a whole, and percent (specs/017), have four forms, each with a validator named after it, such as `percent-of-answer@1`. Every answer is a whole number; an answer in percent may be written with its sign.

| Form | Asks | Generator and parameters | Representation | Codes |
|---|---|---|---|---|
| `fraction-of` | $\frac{a}{b}$ of $c$ | `fraction-of@1`: `coloured` for $a$, `parts` for $b$, `each` for one part of the number | `part-bar` | `share.`: `onePart`, `rest`, `notShared`, `subtracted`, `offByOne`, `generic` |
| `hundred-grid` | a grid of $b = 100$ squares, $a$ coloured | `hundred-grid@1`: `coloured` | `hundred-grid` | `grid.`: `rest`, `rows`, `offByOne`, `generic` |
| `fraction-percent` | $\frac{a}{b} = ? %$ | `fraction-percent@1`: `coloured`, `parts` | `percent-bar` | `convert.`: `onePart`, `rest`, `number`, `tenths`, `generic` |
| `percent-of` | $a %$ of $b$ | `percent-of@1`: `coloured`, `parts`, `each` | `percent-bar` | `percent.`: `percentage`, `onePart`, `rest`, `divided`, `subtracted`, `offByOne`, `generic` |

A bar for percent has 2, 4, 5, or 10 parts, so the percentages are 10, 20, 25, 30, 40, 50, 60, 70, 75, 80, and 90. `percent-of@1` takes the percentage as parts of that bar in lowest terms: `coloured` 3 of `parts` 4 is 75 %. One part of a number is 2 to 20, also in a fixed task. `content/exercises/numbers/several-parts-percent.json` is the reference.

`percent-explorer` (`coloured` 0–100) lets the learner colour squares in a grid of 100. `percent-bar-explorer` (`whole` 20–200, a multiple of 10) colours a bar for that number, 10 % at a time. `fraction-of` (`a`, `b`, `c`), `fraction-percent` (`a`, `b`), and `percent-of` (`a`, `b`) step through one question. A practice question passes through the lesson gate when the lesson has a percent explorer and the question is a grid; when the lesson writes the division that finds one part and, for more than one part, the multiplication, each with its result; when it writes the fraction and its percentage in one equality; or when a visual shows it.

Area and perimeter (specs/018) have six forms, each with a validator named after it, such as `side-area-answer@1`. Every answer is a whole number; a perimeter in cm may be written with `cm`, and an area in cm² with `cm²`, `cm2`, or `cm^2`. A figure on a grid is counted in squares and takes no unit.

| Form | Asks | Generator and parameters | Representation | Codes |
|---|---|---|---|---|
| `grid-perimeter` | the perimeter of a rectangle $a$ by $b$ on a grid | `rectangle@1`: `width` for $a$, `height` for $b$ | `grid-rectangle` | `around.`: `area`, `half`, `squares`, `offByOne`, `generic` |
| `side-perimeter` | the perimeter of a rectangle $a$ cm by $b$ cm | `rectangle@1` | `side-rectangle` | `perimeter.`: `area`, `half`, `threeSides`, `offByOne`, `generic` |
| `grid-area` | the area of a rectangle $a$ by $b$ on a grid | `rectangle@1` | `grid-rectangle` | `squares.`: `perimeter`, `added`, `edge`, `row`, `offByOne`, `generic` |
| `side-area` | the area of a rectangle $a$ cm by $b$ cm | `rectangle@1` | `side-rectangle` | `area.`: `perimeter`, `added`, `row`, `offByOne`, `generic` |
| `l-area` | the area of an L-shape: $a$ by $b$ with $c$ by $d$ cut from its top right corner | `l-shape@1`: `width`, `height`, `cutWidth` for $c$, `cutHeight` for $d$ | `grid-l-shape` | `split.`: `whole`, `cut`, `added`, `onePart`, `perimeter`, `offByOne`, `generic` |
| `l-perimeter` | the perimeter of that L-shape | `l-shape@1` | `grid-l-shape` | `outline.`: `area`, `missed`, `offByOne`, `generic` |

A grid has at most 10 squares each way, so a phone can show it; a rectangle with its sides in cm has sides of at most 20 cm and is drawn as a sketch, not to scale. An L-shape has sides of 3 to 10 squares, and its cut is at least 1 and less than the side. The content check holds every question to these sizes, with or without help, because the service draws the question itself. `content/exercises/geometry/l-area.json` is the reference.

`perimeter-explorer` and `area-explorer` (`width` and `height`, 1–10) let the learner make a rectangle on a grid wider, narrower, taller, or lower, one square at a time, and say its perimeter or its area. `grid-perimeter`, `side-perimeter`, `grid-area`, and `side-area` (`a`, `b`), and `l-area` and `l-perimeter` (`a`, `b`, `c`, `d`) step through one question. A practice question passes through the lesson gate when the lesson has the explorer for what is asked and the rectangle fits its grid; when the lesson writes the four sides added, or twice their sum, or the two sides multiplied, with the result; for an L-shape, when it writes $ab − cd$, or the two rectangles of either cut added, with the result; or when a visual steps through the same figure. An L-shape's perimeter is that of the rectangle around it.

Powers, square roots, and Pythagoras (specs/019) have five forms, each with a validator named after it, such as `leg-answer@1`. Every answer is a whole number; a side of a triangle may be written with `cm`.

| Form | Asks | Generator and parameters | Representation | Codes |
|---|---|---|---|---|
| `square-number` | $a^2$, the area of a square with side $a$ | `power@1`: `base` for $a$, `exponent` for $b$, fixed at 2 | `grid-square` | `square.`: `doubled`, `added`, `row`, `offByOne`, `generic` |
| `power` | $a^b$ | `power@1` | `repeated-factors` | `power.`: `multiplied`, `added`, `swapped`, `factor`, `offByOne`, `generic` |
| `square-root` | $\sqrt{a}$, the side of a square of $a$ squares | `square-root@1`: `root`, which gives $a$ = root² and $b$ = 2 | `grid-square` | `root.`: `halved`, `same`, `offByOne`, `generic` |
| `hypotenuse` | the hypotenuse of a right triangle with legs $a$ cm and $b$ cm | `right-triangle@1`: `a`, `b` | `right-triangle` | `hypotenuse.`: `squares`, `added`, `subtracted`, `offByOne`, `generic` |
| `leg` | the other leg of a right triangle with a leg of $a$ cm and a hypotenuse of $b$ cm | `right-triangle-leg@1`: `a`, `b` | `right-triangle` | `leg.`: `squares`, `subtracted`, `added`, `offByOne`, `generic` |

A square has a side of 1 to 10, so a phone can show its grid. A power has a base of 2 to 10, an exponent of 2 to 6, and a value of at most 1000. A square root is the root of a square number up to 100. A triangle has whole sides of 3 to 30 cm, so the generators keep only the triangles whose third side is whole; the hypotenuse's help draws the triangle to scale with a square on each side, and so does the leg's, with the size of the missing side sent by the service and the side marked "?" until the last step. The question's own triangle for a leg is a sketch, because the question alone gives no size for it. `content/exercises/geometry/leg.json` is the reference.

`square-explorer` (`side`, 1–10) lets the learner make a square on a grid larger or smaller, one square at a time, and says its side, its area, and that the square root of the area is the side. `square-number`, `power`, and `square-root` (`a`, `b`), and `hypotenuse` and `leg` (`a`, `b`) step through one question. A practice question passes through the lesson gate when the lesson has the square explorer and the question is a square number or a square root up to 10 · 10; when the lesson writes $a^b$, or the factors multiplied, with the result; for a root, when it writes $\sqrt{n}$ with the root, or the root times itself with $n$; for a triangle, when it writes the root of the asked side's square with the side, or works out the whole triangle (the square of each short side and the root of the hypotenuse's square); or when a visual steps through the same power, square, or triangle. An exponent counts the same with or without braces.

Multiplication and division (specs/020) have three forms, each with a validator named after it, such as `times-answer@1`. Every answer is a whole number with no unit.

| Form | Asks | Generator and parameters | Representation | Codes |
|---|---|---|---|---|
| `groups-of` | how many there are in $a$ equal groups of $b$, shown as a picture | `product@1`: `a`, `b` | `equal-groups` | `groups.`: `added`, `count`, `size`, `extra`, `offByOne`, `generic` |
| `times` | $a \cdot b$ | `product@1` | `times-array` | `times.`: `added`, `row`, `offByOne`, `generic` |
| `quotient` | $a : b$, written $a ÷ b$ in English | `quotient@1`: `divisor` and `quotient`, which give $a$ = divisor · quotient and $b$ = divisor | `division-array` | `quotient.`: `multiplied`, `subtracted`, `divisor`, `offByOne`, `generic` |

Equal groups are 2 to 5 groups of 1 to 6, so a phone can show them. A factor is 1 to 10, and a division has a divisor of 2 to 10 and a whole answer of 1 to 10, so the rows fit a grid of 10 by 10. The help draws a product as $a$ rows of $b$ squares and a division as rows of the divisor; it marks the rows, and writes the running totals beside them on the last step only. `content/exercises/numbers/times-tables.json` is the reference.

`times-explorer` (`width`, `height`, 1–10) is the area explorer's grid read as rows: the learner adds or takes away a row, or a square in each row, and it writes the product both ways round. `groups-of`, `times`, and `quotient` (`a`, `b`) step through one question. A practice question passes through the lesson gate when the lesson has the times explorer and the question is a product or a division up to 10 · 10; when it writes $a \cdot b$ or $b \cdot a$, with any multiplication sign, or one factor added the other's number of times, with the result; for a division, when it writes $a : b$ or $a ÷ b$ with the result, or the answer times the divisor, either way round, with $a$; or when a visual steps through the same product, turned or not, as groups or as rows, or the division of that product by one of its factors.

Multiplying and dividing negative numbers (specs/021) have two forms, each with a validator named after it, such as `signed-product-answer@1`. Every answer is a whole number and may be negative, written with a hyphen, a minus sign, or an en dash.

| Form | Asks | Generator and parameters | Representation | Codes |
|---|---|---|---|---|
| `signed-product` | $a \cdot b$ with a negative factor | `signed-product@1`: `first` and `second` | `sign-pattern` | `negtimes.`: `sign`, `added`, `factor`, `generic` |
| `signed-quotient` | $a : b$ with a negative number, written $a ÷ b$ in English | `signed-quotient@1`: `divisor` and `quotient`, which give $a$ = divisor · quotient and $b$ = divisor | `sign-rule` | `negdivide.`: `sign`, `multiplied`, `divisor`, `generic` |

Every factor, divisor, and quotient lies within −10 to 10 and is not 0, so a number divided lies within −100 to 100; a divisor is at least 2 away from 0, and a question with no negative number is left out, since specs/020 asks it. The help for a product is a list of products in which the negative factor counts down from 2, past 0, to itself, with the asked product last (for −1, the second step adds no row); for a division it is a table of the signs of a product, with the answer's row and the product's cell marked before the answer comes. `content/exercises/numbers/negative-times.json` is the reference.

`signed-product` and `signed-quotient` (`a`, `b`) step through one question. A practice question passes through the lesson gate when the lesson writes the product, in either order, or the division, or the answer times the divisor, with its result on either side; when a list of products writes it on any of its rows; or when a division's visual writes it turned round.

Adding and subtracting fractions with different denominators (specs/022) have two forms, each with a validator named after it, such as `unlike-fraction-sum-answer@1`. An answer is a fraction, compared as an exact number.

| Form | Asks | Generator and parameters | Representation | Codes |
|---|---|---|---|---|
| `unlike-fraction-sum` | $\frac{a}{b} + \frac{c}{d}$, at most 1 | `unlike-fraction-sum@1`: `first` and `second`, the bounds of $b$ and $d$ | `common-parts` | `usum.`: `count`, `parts`, `numerators`, `generic` |
| `unlike-fraction-difference` | $\frac{a}{b} - \frac{c}{d}$, above 0 | `unlike-fraction-difference@1`: `first` and `second` | `common-parts` | `udiff.`: `count`, `parts`, `numerators`, `generic` |

Both fractions are proper and in lowest terms, $b \ne d$, both denominators lie within 2 to 12, and their least common multiple is at most 12, so every bar can be drawn. The help shows two bars, cuts both into the common number of parts, and then puts the parts on one bar. `content/exercises/numbers/add-unlike.json` is the reference.

`unlike-fraction-sum` and `unlike-fraction-difference` (`a`, `b`, `c`, `d`) step through one question. A practice question passes through the lesson gate when the lesson writes the calculation, a sum in either order, and then a fraction equal to its result in the same equality, or has a visual for the same calculation.

Equations with negative numbers (specs/023) have one form, `signed-equation`, $ax + c = b$, with the validator `signed-equation-answer@1`. An answer is a whole number, perhaps negative.

| Form | Asks | Generator and parameters | Representation | Codes |
|---|---|---|---|---|
| `signed-equation` | $ax + c = b$ for $x$ | `signed-equation@1`: `factor` ($a$, −10 to 10), `addend` ($c$, −20 to 20), and `unknown` ($x$, −10 to 10), which give $b = ax + c$ | `inverse-steps` | `lineq.`: `sign`, `addend`, `multiplied`, `order`, `generic` |

$a$ and $x$ are not 0, there is something to undo, and a negative number is in the equation or its answer; an equation with only positive numbers belongs to `two-step`. `factor` 1 to 1 asks $x + c = b$, and `addend` 0 to 0 asks $ax = b$. The constraint `two-operations` keeps only equations with both an addend and a factor other than 1 to undo. The help writes each equation of the working on its own line, with what is done to both sides beside it. `content/exercises/algebra/signed-two-steps.json` is the reference.

`signed-equation` (`a`, `b`, `c`, for $ax + c = b$) steps through one equation. A practice question passes through the lesson gate when the lesson writes the equation and then $x$ and its value, perhaps with $ax = b − c$ between, before another equation begins; or has a visual for the same equation.

The order of operations (specs/024) has three forms, each with its own generator and validator. An answer is a whole number.

| Form | Asks | Generator and validator | Codes |
|---|---|---|---|
| `plus-times` | $a + b \cdot c$ | `plus-times@1`, `plus-times-answer@1` | `addtimes.leftToRight`, `addtimes.generic` |
| `minus-times` | $a − b \cdot c$ | `minus-times@1`, `minus-times-answer@1` | `subtimes.leftToRight`, `subtimes.generic` |
| `brackets-times` | $(a + b) \cdot c$ | `brackets-times@1`, `brackets-times-answer@1` | `brackets.ignored`, `brackets.generic` |

Every generator takes `first` ($a$, 1 to 50), `second` ($b$, 1 to 10), and `third` ($c$, 2 to 10); $a − b \cdot c$ is never below 0, and in $(a + b) \cdot c$ the sum $a + b$ is at most 10, so every product comes from the times tables. The representation is `order-steps`: the question with the part worked first marked, the question with that part's value, and the answer last. `content/exercises/numbers/plus-times.json` is the reference.

`plus-times`, `minus-times`, and `brackets-times` (`a`, `b`, `c`) step through one question. A practice question passes through the lesson gate when one line writes it and its value, as in $3 + 4 \cdot 2 = 3 + 8 = 11$, or when a visual shows the same question.

Common factors and multiples (specs/025) have two forms. A question is written in words, and its answer is a whole number.

| Form | Asks | Generator and validator | Codes |
|---|---|---|---|
| `common-factor` | the greatest common factor of $a$ and $b$ | `common-factor@1`, `common-factor-answer@1` | `gcd.multiple`, `gcd.notLargest`, `gcd.generic` |
| `common-multiple` | the least common multiple of $a$ and $b$ | `common-multiple@1`, `common-multiple-answer@1` | `lcm.product`, `lcm.factor`, `lcm.notLeast`, `lcm.generic` |

Both generators take `first` ($a$) and `second` ($b$) with $2 \le a < b$: up to 60 with a common factor other than 1 for `common-factor`, and up to 12 for `common-multiple`, so each list of multiples up to $a \cdot b$ has at most 12 numbers. The representation is `common-lists`: the factors of each number, or their multiples up to $a \cdot b$, with the numbers in both and the answer marked on the last step. `content/exercises/numbers/common-factor.json` is the reference.

`common-factor` and `common-multiple` (`a`, `b`) step through one question. A practice question passes through the lesson gate when a visual shows the same question, or when the lesson writes both lists: every factor of $a$ and of $b$, or the multiples of each from the number itself far enough to reach the answer, as in $4, 8, 12$ and $6, 12$. The gate does not read words, so a lesson states an answer in words only for its own visuals' and lists' numbers.

Rounding (specs/026) has one form, `round`: $a$ rounded to the nearest $b$, ten or hundred. A question is written in words, with the place as a word, and its answer is a whole number.

| Form | Asks | Generator and validator | Codes |
|---|---|---|---|
| `round` | $a$ rounded to the nearest $b$ | `round@1`, `round-answer@1` | `round.half`, `round.chained`, `round.wrongWay`, `round.place`, `round.generic` |

The generator takes `number` ($a$) and `digits`, the place $b = 10^{digits}$: 1 for tens, 2 for hundreds, with $b < a \le 999$ and $a$ no multiple of $b$. A number exactly halfway rounds up. The representation is `rounding-line`: a number line between the two nearest multiples of the place, with halfway marked, and the answer on the last step only. `content/exercises/numbers/round-to-ten.json` is the reference.

`round` (`a`, `b`) steps through one question. A practice question passes through the lesson gate only when a visual shows the same question: the gate does not read words, so a lesson states an answer in words only for its own visuals' numbers and its examples, and a self-check asks none of them.

Place value (specs/027) has one form, `place-value`: what the digit $c$ is worth in $a$, standing in the place $b$. A question is written in words, and its answer is a whole number.

| Form | Asks | Generator and validator | Codes |
|---|---|---|---|
| `place-value` | what the digit $c$ in $a$ is worth | `place-value@1`, `place-value-answer@1` | `place.digit`, `place.shifted`, `place.tail`, `place.generic` |

The generator takes `number` ($a$) and `digits`, the place $b = 10^{digits}$: 1 to 3 for tens to thousands, and produces the digit as $c$. The digit is not 0 and stands once in $a$, and $a \le 9999$. A fixed question gives $a$, $b$, and $c$; a lesson's visual `place-value` gives `a` and `b` alone. The representation is `place-table`: the digits in a table of places, the column marked, and its worth on the last step only. `content/exercises/numbers/place-three-digit.json` is the reference.

A practice question passes through the lesson gate when a visual shows the same number and place, or when the lesson takes the number apart, as $347 = 300 + 40 + 7$.

Units of length (specs/028) have one form, `length-unit`: the length $a$ in the unit $b$, written in the unit $c$. A unit is its length in millimetres: mm 1, cm 10, dm 100, m 1000, and km 1000000. A question is written in words with the units' symbols, "Gjør om 3 m til cm.", and its answer is a whole number.

| Form | Asks | Generator and validator | Codes |
|---|---|---|---|
| `length-unit` | $a$ in the unit $b$, in the unit $c$ | `length-unit@1`, `length-unit-answer@1` | `length.same`, `length.wrongWay`, `length.factor`, `length.generic` |

The generator takes `direction` (0 down the ladder to the smaller unit, 1 up to the larger), the exponents `large` and `small` of the two units (0, 1, 2, 3, or 6), and `amount`, the length in the larger unit, 2 to 1000: 1 m in cm is the fact the ladder states. The units are 10, 100, or 1000 apart, so km goes to m only, and the length is whole in both. A fixed question and a lesson's visual `length-unit` both give `a`, `b`, and `c`. The representation is `unit-ladder`: the units marked on the ladder, then the factor and which way, and the new length on the last step only. `content/exercises/geometry/length-to-smaller.json` is the reference.

Units of time (specs/029) work the same way with one form, `time-unit`: the time $a$ in the unit $b$, written in the unit $c$, a unit given in seconds: a second 1, a minute 60, an hour 3600, and a day 86400. The units stand next to each other, 60 or 24 apart. A question is written with the units in words, one or many, "Hvor mange minutter er 3 timer?". The generator `time-unit@1` takes `direction`, `large` (1 a minute, 2 an hour, 3 a day, over the unit below it), and `amount`, 2 to 100 of the larger unit; the validator `time-unit-answer@1` emits `time.same`, `time.wrongWay`, `time.decimal` (100 or 10 for 60 or 24), and `time.generic`. The representation is `time-ladder`, and the visual `time-unit` gives `a`, `b`, and `c`. The service names the units in its step texts as `s`, `min`, `h`, and `d`, which the app writes as words. `content/exercises/geometry/time-to-smaller.json` is the reference.

Units of volume (specs/030) climb the length ladder from m to mm under other names: the form `volume-unit`, a unit given in millilitres, ml 1, cl 10, dl 100, and l 1000. The generator `volume-unit@1` takes the parameters of `length-unit@1` with exponents 0 to 3; the validator `volume-unit-answer@1` emits `volume.same`, `volume.wrongWay`, `volume.factor`, and `volume.generic`. The representation is `volume-ladder`, and the visual `volume-unit` gives `a`, `b`, and `c`. The questions and step texts are those of lengths, with the symbols l, dl, cl, and ml. `content/exercises/geometry/volume-to-smaller.json` is the reference.

Units of mass (specs/031) climb the length ladder's mm, dm, m, and km under the names g, hg, kg, and t: the form `mass-unit`, a unit given in grams, g 1, hg 100, kg 1000, and t 1 000 000, so the steps are 1000, 10, and 100 from the top. The generator `mass-unit@1` takes the parameters of `length-unit@1` with exponents 0, 2, 3, and 6; the validator `mass-unit-answer@1` emits `mass.same`, `mass.wrongWay`, `mass.factor`, and `mass.generic`. The representation is `mass-ladder`, and the visual `mass-unit` gives `a`, `b`, and `c`. `content/exercises/geometry/mass-to-smaller.json` is the reference.

Angles (specs/032) use the form `missing-angle`: the angles `a` and `b` of the figure `c`, 0 a straight line, 1 a triangle, or 2 a point. A line gives one angle, so its `b` is 0; the angles make 180°, or 360° around a point, and every angle, the missing one too, is at least 30°, so the figure has room for each size. The generator `missing-angle@1` takes `kind`, the figure, `step`, which the angles given are multiples of, and `first` and `second`, the angles, in that order, and covers at most 4500 questions, each counted once whatever steps give it; the validator `missing-angle-answer@1` emits `angle.total`, `angle.one`, `angle.added`, `angle.same`, and `angle.generic`. The representation is `angle-figure`, which draws the figure to scale, and the visual `missing-angle` gives `a`, `b`, and `c`. A practice question passes through the lesson gate when a visual shows the same figure with the same angles, whichever of them it asks for. `content/exercises/geometry/angle-triangle.json` is the reference.

The mean (specs/033) uses the form `mean`: three whole numbers `a`, `b`, and `c`, each from 1 to 1000, not all the same, whose sum 3 divides, so the mean is whole. The generator `mean@1` takes `step`, which the numbers are multiples of, and `first`, `second`, and `third`, the numbers, in that order, and covers at most 4500 questions, each counted once whatever steps give it; the validator `mean-answer@1` emits `mean.sum`, `mean.half`, `mean.middle`, `mean.range`, and `mean.generic`. The representation is `mean-bars`, three bars and, on its last step, the line where they even out, and the visual `mean` gives `a`, `b`, and `c`. A practice question passes through the lesson gate when a visual shows the same three numbers in any order. The exercises live in `content/exercises/statistics/`; `mean-small.json` is the reference.

The volume of a box (specs/034) uses the form `cuboid-volume`: a box `a` cm long, `b` cm wide, and `c` cm high, each from 1 to 10, more than one cube in all; the answer is `a · b · c` cm³. The generator `cuboid-volume@1`, with the relation `cuboid`, takes `length`, `width`, and `height`, in that order; the validator `cuboid-volume-answer@1` emits `cuboid.face`, `cuboid.added`, `cuboid.surface`, and `cuboid.generic`. The representation is `cuboid-layers`, the box with a cube for each cm³ and, on its second step, the bottom layer marked, and the visual `cuboid-volume` gives `a`, `b`, and `c`. A practice question passes through the lesson gate when a visual shows a box with the same three sides, whichever way it stands. `content/exercises/geometry/cuboid-small.json` is the reference.

The surface area of a box (specs/035) uses the form `cuboid-surface`, for the same boxes; the answer is `2 · (a · b + a · c + b · c)` cm². The generator `cuboid-surface@1`, with the relation `cuboid-surface`, takes `length`, `width`, and `height`, in that order; the validator `cuboid-surface-answer@1` emits `surface.half`, `surface.volume`, `surface.face`, `surface.pair`, and `surface.generic`. The representation is `cuboid-faces`, the box with the top, the front, and the right end marked in turn, and the visual `cuboid-surface` gives `a`, `b`, and `c`. A practice question passes through the lesson gate when a `cuboid-surface` visual shows a box with the same three sides, whichever way it stands. `content/exercises/geometry/surface-small.json` is the reference.

The area of a triangle (specs/036) uses the form `triangle-area`: a base `a` from 2 to 12 cm and a height `b` from 2 to 10 cm whose product is even; the answer is `a · b : 2` cm². The generator `triangle-area@1`, with the relation `triangle-area`, takes `base` and `height`, in that order; the validator `triangle-area-answer@1` emits `triangle.whole`, `triangle.sum`, and `triangle.generic`. The representation is `triangle-half`, the triangle on a centimetre grid, then the rectangle around it, then its halves, and the visual `triangle-area` gives `a` and `b`. A practice question passes through the lesson gate when a `triangle-area` visual shows the same base and height, either way round, or the lesson writes `a · b : 2` or the rectangle halved with the result. `content/exercises/geometry/triangle-small.json` is the reference.

The area of a parallelogram (specs/049) uses the form `parallelogram-area`: a base `a` from 2 to 12 cm and a height `b` from 2 to 10 cm; the answer is `a · b` cm². The generator `parallelogram-area@1`, with the relation `parallelogram-area`, takes `base` and `height`, in that order; the validator `parallelogram-area-answer@1` emits `para.half`, `para.sum`, and `para.generic`. The representation is `parallelogram-move`, the parallelogram on a centimetre grid leaning a third of its base, then the triangle left of its height shaded, then that triangle moved to make a rectangle, and the visual `parallelogram-area` gives `a` and `b`. A practice question passes through the lesson gate when a `parallelogram-area` visual shows the same base and height, either way round, or the lesson writes `a · b` with the result. `content/exercises/geometry/parallelogram-small.json` is the reference.

The area of a trapezoid (specs/050) uses the form `trapezoid-area`: a bottom `a` from 3 to 12 cm, a shorter top `b` from 1 cm, and a height `c` from 2 to 10 cm, with `(a + b) · c` even and an area that is none of `a`, `b`, `c`, `a + b`, or where the top starts; the answer is `(a + b) · c : 2` cm². The generator `trapezoid-area@1`, with the relation `trapezoid-area`, takes `bottom`, `top`, and `height`, in that order; the validator `trapezoid-area-answer@1` emits `trap.whole`, `trap.side`, `trap.height`, and `trap.generic`. The representation is `trapezoid-double`, the trapezoid on a centimetre grid, then a copy upside down beside it making a parallelogram, then that parallelogram's area, then half of it, and the visual `trapezoid-area` gives `a`, `b`, and `c`. A practice question passes through the lesson gate when a `trapezoid-area` visual shows the same trapezoid, or the lesson writes `(a + b) · c : 2`, `(a + b) : 2 · c`, or the parallelogram halved with the result. `content/exercises/geometry/trapezoid-small.json` is the reference.

Putting a number in an expression (specs/051) uses the form `substitution`: a coefficient `a` from 2 to 10, a constant `b` from 1 to 50, and a value `c` of `x` from 2 to 10; the answer is `a · c + b`, a whole number with no unit. The generator `substitution@1`, with the relation `substitution`, takes `coefficient`, `constant`, and `value`, in that order; the validator `substitution-answer@1` emits `subst.joined`, `subst.added`, `subst.product`, and `subst.generic`. The representation is `substitute-steps`, the expression with `x` swapped for its value, then the product, then the sum, and the visual `substitution` gives `a`, `b`, and `c`. A practice question passes through the lesson gate when a `substitution` visual shows the same expression and value, or the lesson writes `a · c + b`, the product plus `b`, or `ax + b` with the result. `content/exercises/algebra/substitute-small.json` is the reference.

The distance from a speed and a time (specs/052) uses the form `distance`: a car drives at `a` km/h, a multiple of 5 from 20 to 120, for `b` whole hours, from 2 to 6; the answer is `a · b` km, and may end in km or kilometres. The generator `distance@1`, with the relation `distance`, takes `speed` and `hours`, in that order; the validator `distance-answer@1` emits `distance.added`, `distance.speed`, `distance.divided`, and `distance.generic`. The representation is `distance-bar`, a road of one equal part for each hour with the hours marked, then each part's kilometres, then the whole distance, and the visual `distance` gives `a` and `b`. A practice question passes through the lesson gate when a `distance` visual shows the same speed and hours, or the lesson writes `a · b` either way round, with `\cdot`, `·`, `×`, or `\times`, or `a` added `b` times, with the result. `content/exercises/numbers/distance-small.json` is the reference.

The slope of a line through two points (specs/053) uses the form `slope`: the line goes through (`a`, `b`) and (`c`, `d`), every coordinate a whole number from 0 to 10, with `c` 2 to 5 more than `a`; the answer, `(d − b) / (c − a)`, is a whole number from −5 to 5, not 0, and none of `a`, `b`, `c`, `d`, and `c − a`, so no step of the working names it before the last. The answer has no unit. The generator `slope@1`, with the relation `slope`, takes `x`, `y`, `run`, and `slope`, in that order, and gives the points (`x`, `y`) and (`x + run`, `y + slope · run`); the validator `slope-answer@1` emits `slope.rise`, `slope.run`, `slope.sign`, `slope.point`, and `slope.generic`. The representation is `slope-grid`, the two points on a grid with the line through them, then the steps from one to the other, then the slope, and the visual `slope` gives `a`, `b`, `c`, and `d`. A practice question passes through the lesson gate when a `slope` visual shows the same two points in the same order, or the lesson writes the change in y divided by the change in x, as `6 : 3`, `6/3`, `\frac{6}{3}`, or with the coordinates' differences, with the result. `content/exercises/functions/slope-small.json` is the reference.

Where a line through two points crosses the y axis (specs/055) uses the form `intercept`: the points (`a`, `b`) and (`c`, `d`), every coordinate a whole number from 0 to 10, with `a` at least 1 and `c` 2 to 5 more than `a`, a whole slope from −5 to 5, not 0, and a whole intercept from 1 to 10, so the help's grid holds both points and the crossing. The intercept is none of the coordinates, `c − a`, `d − b`, and the slope, so the working never names it before its last step. The answer has no unit. The generator `intercept@1`, with the relation `intercept`, takes `x`, the first point's x, `run`, `slope`, and `intercept`, in that order; the points are (`x`, `intercept + slope · x`) and (`x + run`, `intercept + slope · (x + run)`). On a grid from 0 to 10, almost every such line has a slope of 1, −1, −2, or −3. The validator `intercept-answer@1` emits `intercept.point`, `intercept.slope`, `intercept.direction`, `intercept.onestep`, and `intercept.generic`. The representation is `intercept-grid`, the grid with the two points, then the steps between them and the slope, then the way back along the line to the y axis, and the visual `intercept` gives `a`, `b`, `c`, and `d`. A practice question passes through the lesson gate when an `intercept` visual shows the same two points in the same order, or the lesson writes the way back from either point with its result, as `6 - 2 \cdot 1 = 4` or `6 - 2 = 4`, or, for a falling line, `7 - 1 \cdot (-2) = 9` or `7 + 2 = 9`. `content/exercises/functions/intercept-small.json` is the reference.

The range (specs/054) uses the form `range`: four different whole numbers `a`, `b`, `c`, and `d`, each from −20 to 100, whose range, the largest less the smallest, is none of them, so the number line in the working never names it before its last step. The answer has no unit and is never below 0. The generator `range@1`, with the relation `range`, takes `step`, which the numbers are multiples of, and `first`, `second`, `third`, and `fourth`, the numbers in the order the question gives them, in that order; a question two steps both give counts once, and a family may cover at most 4500 questions. The validator `range-answer@1` emits `range.largest`, `range.sign`, `range.sum`, `range.ends`, and `range.generic`. The representation is `range-line`, the four numbers on a number line, then the smallest and the largest marked, then the distance between them, and the visual `range` gives `a`, `b`, `c`, and `d`. A practice question passes through the lesson gate when a `range` visual shows the same four numbers in the same order, or the lesson writes the largest less the smallest with the result, as `10 - 3 = 7`, or, when the smallest is below 0, `6 - (-4) = 10` or `6 + 4 = 10`. `content/exercises/statistics/range-small.json` is the reference.

The median (specs/056) uses the form `median`: four different whole numbers `a`, `b`, `c`, and `d`, each from −20 to 100, whose median, midway between the two in the middle when they stand in order, is whole, not 0, and not their mean; it lies between the two in the middle, so it is none of the four and the number line in the working never names it before its last step. The answer has no unit and may be below 0. The generator `median@1`, with the relation `median`, takes `step`, `first`, `second`, `third`, and `fourth`, as for the range; a question two steps both give counts once, and a family may cover at most 4500 questions. The validator `median-answer@1` emits `median.middle`, `median.sum`, `median.unsorted`, `median.mean`, and `median.generic`. The representation is `median-line`, the number line with the four numbers, then the two in the middle, then the median, and the visual `median` gives `a`, `b`, `c`, and `d`. A practice question passes through the lesson gate when a `median` visual shows the same four numbers in the same order, or the lesson writes the two in the middle added and halved with its result, as `(5 + 9) : 2 = 7`, `\frac{5 + 9}{2} = 7`, or `14 : 2 = 7`. `content/exercises/statistics/median-small.json` is the reference.

The probability of one draw (specs/057) uses the form `probability`: a bag with `a` red and `b` blue balls, at least 2 of each and at most 20 together; the answer is the fraction `a/(a + b)`, and any equal fraction is correct. The generator `probability@1`, with the relation `probability`, takes `total`, all the balls, and `red`, in that order. The validator `probability-answer@1` reads a fraction and emits `chance.count`, `chance.toOther`, `chance.other`, `chance.flipped`, `chance.one`, and `chance.generic`. The representation is `probability-balls`, every ball with the letter of its colour, then all of them counted, then the probability, and the visual `probability` gives `a` and `b`. A practice question passes through the lesson gate when a `probability` visual shows the same bag, or the lesson writes the red balls over all the balls added with its result, as `\frac{4}{4 + 2} = \frac{4}{6}` or `\frac{4}{4 + 2} = \frac{2}{3}`. A fixed question gives its answer as text, `"4/6"`. `content/exercises/statistics/probability-small.json` is the reference.

A term of a sequence (specs/058) uses the form `sequence`: the sequence starts `a`, `b`, `c` and changes by the same amount each time, 2 to 10 up or down, and the question asks for term number `d`, from 5 to 20; the answer is `a + (d − 1) · (b − a)`. Every term is above 0. The answer is above 3, is not `d`, `d − 1`, or the change, which the help shows before its last step, and is not the change times `d − 1` or `d`, so leaving out the first term is never right by chance. The generator `sequence@1`, with the relation `sequence`, takes `first`, `change`, below 0 for a falling sequence, and `position`, in that order; a family may cover at most 4500 questions. The validator `sequence-answer@1` emits `sequence.extra`, `sequence.start`, `sequence.times`, `sequence.next`, and `sequence.generic`. The representation is `sequence-steps`, the terms in boxes with the change between them, then the steps to the term asked for, then the term, and the visual `sequence` gives `a`, `b`, `c`, and `d`. A practice question passes through the lesson gate when a `sequence` visual shows the same terms and the same `d`, or the lesson writes the first term and all the steps with the result, as `4 + 7 \cdot 3 = 25`, `4 + 21 = 25`, or `70 - 8 \cdot 4 = 38`. `content/exercises/functions/sequence-small.json` is the reference.

A fraction times a fraction (specs/059) uses the form `fraction-product`, `a/b · c/d`: both proper and in lowest terms, with denominators from 2 to 8, but never a half times a half, which is right by chance when the denominators are added. The generator `fraction-product@1`, with the relation `fraction-product`, takes `firstTop` and `first`, the numerator and denominator of the first fraction, and `secondTop` and `second`, those of the second. The validator `fraction-product-answer@1` accepts every equal fraction and emits `fprod.count`, `fprod.denominators`, `fprod.parts`, `fprod.sum`, `fprod.crossed`, and `fprod.generic`. The representation is `product-grid`, a rectangle with the first fraction as shaded columns, then cut across into the second's rows, then the parts taken, and the visual `fraction-product` gives `a`, `b`, `c`, and `d`. A practice question passes through the lesson gate when a `fraction-product` visual shows the same two fractions in either order, or the lesson writes the product with its result, as `\frac{2}{3} \cdot \frac{4}{5} = \frac{8}{15}` or `\frac{2 \cdot 4}{3 \cdot 5} = \frac{8}{15}`. `content/exercises/numbers/fraction-product-small.json` is the reference.

A fraction divided by a fraction (specs/060) uses the form `fraction-quotient`, `a/b : c/d`: two different proper fractions in lowest terms, with denominators from 2 to 8 and a least common denominator of at most 24, and an answer that is none of the numbers or fractions the help shows before its last step. The generator `fraction-quotient@1`, with the relation `fraction-quotient`, takes `first` and `second`, the denominators, and `cuts`, how finely the common denominator cuts their parts: 1 when the denominators are the same, 2 to 4 when one goes into the other, and from 6 when neither does. The validator `fraction-quotient-answer@1` accepts every equal fraction, and a whole number, and emits `fquot.product`, `fquot.flipped`, `fquot.numerators`, `fquot.kept`, and `fquot.generic`. A fixed question with a whole answer writes it alone, as `"3"`. The representation is `quotient-bars`, two bars that are cut into the same equal parts, then how often the second fits, and the visual `fraction-quotient` gives `a`, `b`, `c`, and `d`. A practice question passes through the lesson gate when a `fraction-quotient` visual shows the same two fractions in the same order, or the lesson writes the quotient with its result, as `\frac{3}{4} : \frac{2}{3} = \frac{9}{8}` or `\frac{3}{4} \cdot \frac{3}{2} = \frac{9}{8}`. `content/exercises/numbers/fraction-quotient-small.json` is the reference.

A decimal plus a decimal (specs/061) uses the form `decimal-sum`, `a + b`, and gives both numbers in **hundredths**: 0.3 is 30 and 1.25 is 125. Neither may be a whole number, and the sum must be at most 999. The generator `decimal-sum@1`, with the relation `decimal-sum`, takes `first` and `second`, and `firstPlaces` and `secondPlaces`, how many decimals each has: 1 or 2. Its bounds may give at most 4500 questions. The validator `decimal-sum-answer@1` judges an answer of the kind `decimal`, which may have a point or a comma, and emits `decsum.wholes`, `decsum.lined`, `decsum.carry`, `decsum.point`, and `decsum.generic`. A fixed question writes its answer as text with a point, such as `"0.55"`. The visual `:::visual{type="decimal-sum" a="30" b="25"}` steps through the columns. In a lesson, write decimals with a comma in Norwegian and a point in English.

A decimal taken from a decimal (specs/062) uses the form `decimal-difference`, `a − b`, with both numbers in hundredths as above. `a` must be greater than `b`, but not twice as great, since the answer would then be `b`, which the question shows. The generator `decimal-difference@1`, with the relation `decimal-difference`, takes the same parameters as `decimal-sum@1` and has the same limit. The validator `decimal-difference-answer@1` emits `decdiff.added`, `decdiff.turned`, `decdiff.lined`, `decdiff.exchange`, `decdiff.point`, and `decdiff.generic`. The visual `:::visual{type="decimal-difference" a="80" b="35"}` steps through the columns.

A decimal times a number (specs/063) uses the form `decimal-product`, `a · b`, with both numbers in hundredths as above, each a multiple of ten from 20 to 500. `a` has tenths; `b` has tenths or is whole, but not 1. The product may not also be the sum, as for 1.5 and 3, since adding would then be right. The generator `decimal-product@1`, with the relation `decimal-product`, takes `first`, `second`, and `secondPlaces`: 0 for a whole `b` and 1 for tenths. The validator `decimal-product-answer@1` emits `decprod.tenths`, `decprod.joined`, `decprod.added`, `decprod.parts`, `decprod.point`, and `decprod.generic`. The visual `:::visual{type="decimal-product" a="30" b="60"}` steps through the area. A decimal divided by a number (specs/064) uses the form `decimal-quotient`, `a : b`, with both numbers in hundredths, each a multiple of ten, `a` from 40 to 990 and `b` from 20 to 900 but not 100. When `b` is whole, `a` has tenths and each part is a whole number of tenths, at least 2; when `b` has tenths, it goes a whole number of times into `a`, at least 2. The answer may be neither the number of tenths in `b`, which the help shows, nor `a − b`. The generator `decimal-quotient@1`, with the relation `decimal-quotient`, takes the same parameters as `decimal-product@1`. The validator `decimal-quotient-answer@1` emits `decquot.tenths`, `decquot.kept`, `decquot.turned`, `decquot.multiplied`, `decquot.subtracted`, `decquot.point`, and `decquot.generic`. The visual `:::visual{type="decimal-quotient" a="240" b="400"}` steps through the bar. A fraction as a decimal (specs/065) uses the form `fraction-decimal`: `a` over `b`, as they are and not in hundredths, where `b` is 2, 4, 5, 10, 20, 25, or 50, and `a` is below 3 · `b` and not a multiple of `b`. The generator `fraction-decimal@1`, with the relation `fraction-decimal`, takes `bottom` (`b`), `top` (`a`), `places`, 1 for tenths and 2 for hundredths, and `wholes`, 0 for a fraction below 1. The validator `fraction-decimal-answer@1` emits `fdec.digits`, `fdec.rest`, `fdec.part`, `fdec.flipped`, `fdec.point`, and `fdec.generic`. The visual `:::visual{type="fraction-decimal" a="3" b="4"}` steps through the squares. A decimal as a fraction (specs/066) uses the form `decimal-fraction`: `a` tenths or hundredths, with `b` 10 or 100, so 0.35 is `a` 35 and `b` 100. `a` is below 3 · `b` and not a multiple of 10. The generator `decimal-fraction@1`, with the relation `decimal-fraction`, takes `top` (`a`), `places`, 1 for tenths and 2 for hundredths, and `wholes`, 0 for a decimal below 1. The validator `decimal-fraction-answer@1` accepts any equal fraction and emits `dfrac.count`, `dfrac.digits`, `dfrac.whole`, `dfrac.flipped`, `dfrac.place`, and `dfrac.generic`. The visual `:::visual{type="decimal-fraction" a="35" b="100"}` steps through the squares. A decimal times 10 or 100 (specs/067) uses the form `decimal-shift`, with `a` and `b` in hundredths: `a` from 1 to 999 and not a whole number, and `b` 1000 for 10 or 10000 for 100, so 3.5 · 10 is `a` 350 and `b` 1000. The generator `decimal-shift@1`, with the relation `decimal-shift`, takes `first` (`a`), `places`, 1 for tenths and 2 for hundredths, and `zeros`, 1 for 10 and 2 for 100. The validator `decimal-shift-answer@1` emits `decshift.unchanged`, `decshift.smaller`, `decshift.places`, `decshift.parts`, `decshift.added`, and `decshift.generic`. The visual `:::visual{type="decimal-shift" a="350" b="1000"}` steps through the table. A number divided by 10 or 100 (specs/068) uses the form `place-quotient`, with `a` and `b` in hundredths: `a` has at most three digits and no zero last, and is whole or, by 10 only, has one decimal, so 24.6 : 10 is `a` 2460 and `b` 1000. The generator `place-quotient@1`, with the relation `place-quotient`, takes `first` (`a`), `places`, 0 for a whole number and 1 for tenths, and `zeros`, 1 for 10 and 2 for 100. The validator `place-quotient-answer@1` emits `placequot.unchanged`, `placequot.greater`, `placequot.places`, `placequot.zero`, `placequot.dropped`, `placequot.subtracted`, and `placequot.generic`. The representation is `place-shift-right`, and the visual `:::visual{type="place-quotient" a="2460" b="1000"}` steps through it. Rounding a decimal (specs/069) uses the form `decimal-round`, with the number `a` and the place `b` in hundredths: `b` is 10, a tenth, or 100, a whole number, and `a` is above it, has at most three digits, and has a decimal to round away, so 3.47 to the nearest tenth is `a` 347 and `b` 10. The generator `decimal-round@1`, with the relation `decimal-round`, takes `number` (`a`), `places`, how many decimals it has, 1 or 2, and `kept`, how many are left, 0 or 1. The validator `decimal-round-answer@1` emits `decround.half`, `decround.chained`, `decround.wrongWay`, `decround.unchanged`, `decround.place`, `decround.point`, and `decround.generic`. The representation is `rounding-line-decimal`, and the visual `:::visual{type="decimal-round" a="347" b="10"}` steps through it. A mixed number as one fraction (specs/070) uses the form `mixed-fraction`: `a` wholes, from 1 to 5, and the fraction `b/c`, proper, in lowest terms, and with `c` from 2 to 10, so 2 3/4 is `a` 2, `b` 3, and `c` 4. The generator `mixed-fraction@1`, with the relation `mixed-fraction`, takes `wholes` (`a`) and `bottom` (`c`). The validator `mixed-fraction-answer@1` takes any fraction equal to the number and emits `mixed.count`, `mixed.rest`, `mixed.added`, `mixed.multiplied`, `mixed.joined`, `mixed.wholes`, `mixed.flipped`, and `mixed.generic`; a family with one whole can never give `mixed.multiplied`. The representation is `mixed-bars`, and the visual `:::visual{type="mixed-fraction" a="2" b="3" c="4"}` steps through it. A fraction as a mixed number (specs/071) uses the form `fraction-mixed`: the fraction `a/b`, in lowest terms, between 1 and 6, and with `b` from 2 to 10. The generator `fraction-mixed@1`, with the relation `fraction-mixed`, takes `wholes`, the wholes in the answer, and `bottom` (`b`). The validator `fraction-mixed-answer@1` takes a mixed number, so its artifact is of the type `mixed` and a fixed question's answer is text such as `"2 3/4"`; it emits `fmix.improper`, `fmix.rest`, `fmix.wholes`, `fmix.swapped`, `fmix.parts`, `fmix.remainder`, `fmix.count`, and `fmix.generic`. The representation is `whole-bars`, and the visual `:::visual{type="fraction-mixed" a="11" b="4"}` steps through it. A fraction in lowest terms (specs/072) uses the form `simplify-fraction`: the fraction `a/b`, below 1, with `b` up to 36 and a greatest common factor from 2 to 12. The generator `simplify-fraction@1`, with the relation `simplify-fraction`, takes `factor`, the greatest common factor, and `bottom` (`b`). The validator `simplify-fraction-answer@1` takes a fraction, but only the one in lowest terms is correct, and a fixed question's answer must be that one, such as `"2/3"`; it emits `simp.partly`, `simp.kept`, `simp.factor`, `simp.oneSide`, `simp.flipped`, `simp.different`, `simp.subtracted`, and `simp.generic`. The representation is `joined-bar`, and the visual `:::visual{type="simplify-fraction" a="8" b="12"}` steps through it. A whole number times a fraction (specs/073) uses the form `fraction-times`: `a · b/c`, with `a` from 2 to 6, `c` from 2 to 10, and `b/c` below 1 and in lowest terms. `a` is not a multiple of `c`, and `a` and `b` are not both 2. The generator `fraction-times@1`, with the relation `fraction-times`, takes `times` (`a`), `top` (`b`), and `bottom` (`c`). The validator `fraction-times-answer@1` takes any fraction equal to the answer, and emits `ftimes.count`, `ftimes.both`, `ftimes.denominator`, `ftimes.added`, `ftimes.sum`, `ftimes.flipped`, and `ftimes.generic`. The representation is `repeated-bars`, and the visual `:::visual{type="fraction-times" a="3" b="2" c="5"}` steps through it. A fraction divided by a whole number (specs/074) uses the form `fraction-share`: `a/b : c`, with `a/b` below 1 and in lowest terms, `b` up to 10, and `c` from 2 to 5. `b` and `c` are not both 2, and `a` is not 4 when `c` is 2. The generator `fraction-share@1`, with the relation `fraction-share`, takes `top` (`a`), `bottom` (`b`), `shares` (`c`), and `cut`, which is 1 when `c` does not go into `a` and 0 when it does. The validator `fraction-share-answer@1` takes any fraction equal to the answer, and emits `fshare.count`, `fshare.multiplied`, `fshare.same`, `fshare.subtracted`, `fshare.added`, `fshare.flipped`, and `fshare.generic`. The representation is `shared-grid`, and the visual `:::visual{type="fraction-share" a="3" b="4" c="2"}` steps through it. A whole number divided by a fraction (specs/075) uses the form `whole-by-fraction`: `a : b/c`, with `a` from 2 to 10, `b/c` below 1 and in lowest terms, `c` up to 10, `a` and `b` not equal, and `a · c` at most 40. The generator `whole-by-fraction@1`, with the relation `whole-by-fraction`, takes `wholes` (`a`), `top` (`b`), `bottom` (`c`), and `rest`, which is 0 when the fraction fits a whole number of times and 1 when something is left over. The validator `whole-by-fraction-answer@1` takes any fraction equal to the answer, or a whole number when it is one, and emits `wfrac.parts`, `wfrac.multiplied`, `wfrac.numerator`, `wfrac.flipped`, `wfrac.subtracted`, `wfrac.wholes`, `wfrac.remainder`, and `wfrac.generic`. The representation is `fit-bar`, and the visual `:::visual{type="whole-by-fraction" a="2" b="3" c="4"}` steps through it. The circumference of a circle (specs/076) uses the form `circle-circumference`: `a` is a length in whole centimetres, the diameter when `b` is 1, from 3 to 30 and not 4 or 8, or the radius when `b` is 2, from 3 to 15. The generator `circle-circumference@1`, with the relation `circle-circumference`, takes `length` (`a`) and `given` (`b`). The question says to use 3.14 for π, and the validator `circle-circumference-answer@1` takes only the exact decimal, and emits `circ.radius`, `circ.doubled`, `circ.area`, `circ.three`, `circ.added`, `circ.point`, `circ.near`, and `circ.generic`. The representation is `circle-unroll`, and the visual `:::visual{type="circle-circumference" a="3" b="2"}` steps through it. The volume of a cylinder (specs/079) uses the form `cylinder-volume`: `a` is the radius of the bottom in centimetres, from 3 to 9, with `c` 2, or its diameter, even and from 6 to 18, with `c` 1; `b` is the height, from 2 to 20 cm, but not the radius, half of it, or 10 cm. The generator `cylinder-volume@1`, with the relation `cylinder-volume`, takes `length` (`a`), `height` (`b`), and `given` (`c`). The validator `cylinder-volume-answer@1` emits `cyl.side`, `cyl.once`, `cyl.diameter`, `cyl.base`, `cyl.pi`, `cyl.three`, `cyl.added`, `cyl.point`, `cyl.near`, and `cyl.generic`. The representation is `cylinder-base`, and the visual `:::visual{type="cylinder-volume" a="4" b="5" c="2"}` steps through it. A circle's diameter or radius from its circumference (specs/078) uses the form `circle-diameter`: `a` is the circumference in hundredths of a centimetre, 3.14 times a whole diameter from 3 to 30 cm, and `b` is 1 when the diameter is asked for, or 2 when the radius is, of an even diameter from 6. The generator `circle-diameter@1`, with the relation `circle-diameter`, takes `diameter` and `asked` (`b`). The validator `circle-diameter-answer@1` emits `cdiam.other`, `cdiam.multiplied`, `cdiam.three`, `cdiam.subtracted`, `cdiam.point`, `cdiam.near`, and `cdiam.generic`. The representation is `circle-measure`, and the visual `:::visual{type="circle-diameter" a="3140" b="1"}` steps through it. The area of a circle (specs/077) uses the form `circle-area`, with the same `a` and `b`: an even diameter from 6 to 30 and not 20, or a radius from 3 to 19 and not 10. The generator `circle-area@1`, with the relation `circle-area`, takes `length` (`a`) and `given` (`b`). The validator `circle-area-answer@1` takes only the exact decimal for 3.14, and emits `carea.circumference`, `carea.once`, `carea.diameter`, `carea.pi`, `carea.three`, `carea.point`, `carea.near`, and `carea.generic`. The representation is `circle-sectors`, and the visual `:::visual{type="circle-area" a="3" b="2"}` steps through it.

Going through one (specs/037) uses the form `unit-rate`: `a` tickets, from 2 to 10, cost `b` kr, where `b : a` is a whole price from 1 to 50 kr, and the question asks what `c` tickets cost, `c` from 2 to 12 and not `a`; the answer is `c · (b : a)` kr. The generator `unit-rate@1`, with the relation `unit-rate`, takes `count`, `price` (the price of one), and `asked`, in that order, and gives `b` as `count · price`; the validator `unit-rate-answer@1` emits `rate.unit`, `rate.times`, `rate.added`, and `rate.generic`. The representation is `rate-table`, a table of numbers and prices, then a row for one, then the price asked about, and the visual `unit-rate` gives `a`, `b`, and `c`. A practice question passes through the lesson gate when a `unit-rate` visual shows the same question, or the lesson writes `b : a` and then `c` times the price of one, each with its result. `content/exercises/numbers/rate-small.json` is the reference.

Sharing in a ratio (specs/038) uses the form `ratio-share`: Ada and Ben share `c` kr in the ratio `a : b`, where `a` and `b` are different, from 1 to 7, and have no common factor, and one part, `c : (a + b)`, is a whole number from 1 to 50 kr; the answer is Ada's share, `a · c : (a + b)` kr. The generator `ratio-share@1`, with the relation `ratio-share`, takes `first`, `second`, and `part`, in that order, and gives `c` as `(first + second) · part`; the validator `ratio-share-answer@1` emits `ratio.other`, `ratio.part`, `ratio.half`, and `ratio.generic`. The representation is `ratio-bar`, a strip of equal parts, then the size of one part, then Ada's share, with the part and the share on one last step when `a` is 1; the visual `ratio-share` gives `a`, `b`, and `c`. A practice question passes through the lesson gate when a `ratio-share` visual shows the same question, or the lesson writes one part and then Ada's share, each with its result. `content/exercises/numbers/ratio-small.json` is the reference.

A price cut by a percent (specs/039) uses the form `discount`: a jacket costs `a` kr, a multiple of 10 from 10 to 1000, and its price is cut by `b` %, a multiple of 10 from 10 to 90 or 25 or 75, where `a · b` is a multiple of 100 and the new price differs from `b` and from 100, since the help writes both before its last step; the answer is the new price, `a − a · b : 100` kr. The generator `discount@1`, with the relation `discount`, takes `price` and `percent`, in that order; the validator `discount-answer@1` emits `discount.cut`, `discount.raised`, `discount.minus`, and `discount.generic`. The representation is `discount-bar`, a strip for the price with the part cut marked, then the cut in kroner, then the new price, with the cut and the new price on one last step at 50 %; the visual `discount` gives `a` and `b`. A practice question passes through the lesson gate when a `discount` visual shows the same question, or the lesson writes the cut and then the new price, each with its result, or the part kept with its result. `content/exercises/numbers/discount-small.json` is the reference.

A price raised by a percent (specs/044) uses the form `markup`: a bike costs `a` kr, a multiple of 10 from 10 to 1000, and its price is raised by `b` %, a multiple of 10 from 10 to 100 or 25 or 75, where `a · b` is a multiple of 100 and the new price differs from `b` and from 100; the answer is the new price, `a + a · b : 100` kr. The generator `markup@1`, with the relation `markup`, takes `price` and `percent`, in that order; the validator `markup-answer@1` emits `markup.rise`, `markup.lowered`, `markup.plus`, and `markup.generic`. The representation is `markup-bar`, a strip for the old price with a part for the rise after it, then the rise in kroner, then the new price under the whole strip; the visual `markup` gives `a` and `b`. A practice question passes through the lesson gate when a `markup` visual shows the same question, or the lesson writes the rise and then the new price, each with its result, or the whole new share with its result. `content/exercises/numbers/markup-small.json` is the reference.

Finding the percentage (specs/045) uses the form `find-percent`: of `b` pupils, from 3 to 400, `a` cycle to school, where `2 ≤ a < b`, `a · 100` is a multiple of `b`, the fraction `a/b` in lowest terms, `p/q`, has `q` at most 25, and the answer differs from `a`, `b`, `p`, and `q`; the answer is `a · 100 : b` %. The generator `find-percent@1`, with the relation `find-percent`, takes `whole` and `part`, in that order; the validator `find-percent-answer@1` reads a whole number, perhaps followed by %, prosent, or percent, and emits `portion.count`, `portion.other`, `portion.flipped`, and `portion.generic`. The representation is `find-percent-bar`, a strip for the whole with the part coloured, then cut into `q` equal parts, then the percent of one part and the answer; the visual `find-percent` gives `a` and `b`. A practice question passes through the lesson gate when a `find-percent` visual shows the same question, or the lesson writes the fraction, as given or in lowest terms, with its percentage, finds it through equal parts of 100, or writes the whole calculation with its result. `content/exercises/numbers/find-percent-small.json` is the reference.

The whole from a percent (specs/046) uses the form `percent-whole`: `b` % of the pupils, from 1 to 99, cycle to school, which is `a` pupils, from 2, and the answer is all the pupils, `a · 100 : b`, a whole number up to 400. The percent as a fraction in lowest terms, `p/q`, has `q` at most 25 and `p` dividing `a`, so one part, `a : p`, is a whole number of pupils, and the answer differs from `a`, `b`, `p`, `q`, one part, and 100, which the working shows before its last step. The generator `percent-whole@1` takes `percent` and `part`; the validator `percent-whole-answer@1` reads an integer, which may end in elever or pupils, and names the pupils who cycle (`whole.given`), one part (`whole.one`), the pupils who do not cycle (`whole.rest`), `b` % of `a` (`whole.percentOf`), or anything else (`whole.generic`). The help is `percent-whole-bar`, and the visual `percent-whole` takes `a` and `b`.

The percentage a price is cut by (specs/047) uses the form `cut-percent`: a jacket cost `a` kr and now costs `b` kr, both multiples of 10, `a` from 20 to 1000 and `b` from 10 to `a − 10`, and the answer is the cut as a percentage of the old price, `(a − b) · 100 : a`, a whole percent. The cut as a fraction of the old price in lowest terms, `p/q`, has `q` at most 25, and the answer differs from `a`, `b`, the cut, `p`, `q`, one part's percent when the cut is more than one part, and 100, which the working shows before its last step. The generator `cut-percent@1` takes `price` and `now`; the validator `cut-percent-answer@1` reads an integer, which may end in %, prosent, or percent, and names the cut in kroner (`drop.amount`), the new price as a percentage of the old (`drop.left`), the cut as a percentage of the new price (`drop.newBase`), or anything else (`drop.generic`). The help is `cut-percent-bar`, and the visual `cut-percent` takes `a` and `b`.

The percentage a price is raised by (specs/048) uses the form `rise-percent`: a bike cost `a` kr and now costs `b` kr, both multiples of 10, `a` from 20 and `b` from `a + 10` to below `2a` and at most 1000, and the answer is the rise as a percentage of the old price, `(b − a) · 100 : a`, a whole percent below 100. The rise as a fraction of the old price in lowest terms, `p/q`, has `q` at most 25, and the answer differs from `a`, `b`, the rise, `p`, `q`, one part's percent when the rise is more than one part, and 100, which the working shows before its last step. The generator `rise-percent@1` takes `price` and `now`; the validator `rise-percent-answer@1` reads an integer, which may end in %, prosent, or percent, and names the rise in kroner (`rise.amount`), the new price as a percentage of the old (`rise.total`), the rise as a percentage of the new price (`rise.newBase`), or anything else (`rise.generic`). The help is `rise-percent-bar`, and the visual `rise-percent` takes `a` and `b`.

A side from the perimeter (specs/040) uses the form `perimeter-side`: a rectangle has a perimeter of `a` cm and one side of `b` cm, and the answer is the other side, `a : 2 − b` cm; both sides are whole numbers from 1 to 25 that differ. The generator `perimeter-side@1`, with the relation `perimeter-side`, takes `side` (`b`) and `other` (the answer), in that order, and gives `a = 2 · (side + other)`; the validator `perimeter-side-answer@1` emits `side.oneSide`, `side.notHalved`, `side.half`, `side.given`, and `side.generic`. The representation is `perimeter-side-figure`, a sketch of the rectangle, not to scale, then half the perimeter marked, then the other side; the visual `perimeter-side` gives `a` and `b`. A practice question passes through the lesson gate when a `perimeter-side` visual shows the same question, or the lesson writes half the perimeter and then the other side, each with its result, or the perimeter less both sides given, halved, with its result. `content/exercises/geometry/perimeter-side-small.json` is the reference.

A side from the area (specs/041) uses the form `area-side`: a rectangle has an area of `a` cm² and one side of `b` cm, and the answer is the other side, `a : b` cm; both sides are whole numbers from 1 to 12 that differ. The generator `area-side@1`, with the relation `area-side`, takes `side` (`b`) and `other` (the answer), in that order, and gives `a = side · other`; the validator `area-side-answer@1` emits `width.minus`, `width.perimeter`, `width.times`, `width.given`, and `width.generic`. The representation is `area-side-grid`, the rectangle dashed with a sketched height, then one row of squares, then all the rows to scale; the visual `area-side` gives `a` and `b`. A practice question passes through the lesson gate when an `area-side` visual shows the same rectangle, whichever of its sides it gives, or the lesson writes the area divided by either side with its result. `content/exercises/geometry/area-side-small.json` is the reference.

A box's height from its volume (specs/042) uses the form `box-height`: a box has a volume of `a` cm³ and a bottom `b` cm long and `c` cm wide, and the answer is its height, `a : (b · c)` cm; the sides of the bottom are whole numbers from 1 to 10, and the height a whole number from 2 to 10 unlike `b`, `c`, and `b · c`. The generator `box-height@1`, with the relation `box-height`, takes `length` (`b`), `width` (`c`), and `height` (the answer), in that order, with the length never less than the width, and gives `a = length · width · height`; the validator `box-height-answer@1` emits `height.base`, `height.oneSide`, `height.minus`, `height.given`, and `height.generic`. The representation is `box-height-layers`, the box with a sketched height, then its bottom layer shaded, then all the layers to scale; the visual `box-height` gives `a`, `b`, and `c`. A practice question passes through the lesson gate when a `box-height` or `cuboid-volume` visual shows the same box, whichever way it stands, or the lesson writes the volume divided by the bottom layer with its result. `content/exercises/geometry/box-height-small.json` is the reference.

The missing number from the mean (specs/043) uses the form `mean-missing`: three numbers have the mean `a`, two of them are `b` and `c`, and the answer is the third, `3 · a − b − c`; every number is a whole number from 1 to 100, and the third differs from `a`, `b`, `c`, and `b + c`. The generator `mean-missing@1`, with the relation `mean-missing`, takes `step`, `first` (`b`), `second` (`c`), and `missing` (the answer), in that order, with the first never more than the second, and gives `a` as the mean of the three; a family may cover at most 4500 questions. The validator `mean-missing-answer@1` emits `missing.total`, `missing.known`, `missing.mean`, `missing.pair`, `missing.given`, and `missing.generic`. The representation is `mean-missing-bars`, the two bars given and a dashed line at the mean, then the sum of all three and of the two given, then the third bar; the visual `mean-missing` gives `a`, `b`, and `c`. A practice question passes through the lesson gate when a `mean-missing` or `mean` visual shows the same three numbers, or the lesson writes the sum less the two given with its result. `content/exercises/statistics/mean-missing-small.json` is the reference.

The lesson grammar has no units, so a lesson writes lengths, times, volumes, and masses in words. A practice question passes through the lesson gate only when a visual shows the same two lengths, either way round: the ladder from 3 m to 300 cm answers both 3 m in cm and 300 cm in m. A self-check asks none of a lesson's examples.

## 6. Notation grammar

Inside `$…$` and `$$…$$` the pilot accepts:

| Category | Accepted |
| --- | --- |
| Numbers | Digits with an optional decimal part using `.` or `,` |
| Identifiers | Single Latin letters, `Δ`, and `π`; function application such as `f(x)` |
| Operators | `+ − - = × · * : ÷ % < > ≤ ≥ ≠ ≈ ? □ ( ) [ ] , →` |
| Powers and indices | `x^2`, `x^{n-1}`, `x²`, `x³`, `a_1` |
| Fractions | `\frac{a}{b}` and `a/b` |
| Square roots | `\sqrt{a}` |
| Primes and commands | `f'(x)`, `\Delta`, `\pi`, `\cdot`, `\approx`, `\le`, `\ge`, `\neq`, `\to`, `\lim` |

Write a division as `12 : 4` in Norwegian and `12 ÷ 4` in English; the check takes them for the same mathematics. The learner app sets a percent sign as the language does, 25 % or 25%.

Anything else, for example `\int`, matrices, or alignment, is reported as unsupported with the offending text and the section. It is never rendered or dropped silently. The grammar grows with the contract; the renderer and the check share it.

## 7. Add an exercise definition

Definitions live under `content/exercises/` and describe either a generated family or one fixed task. They name code by registry name and version; they never contain formulas.

```json
{
  "$schema": "../../../schemas/exercise-definition.pilot.schema.json",
  "schemaVersion": "0.1-pilot",
  "id": "numbers.addition.within-10",
  "version": 1,
  "skill": "numbers.addition-within-20",
  "source": "generated",
  "validator": { "name": "integer-answer", "version": 1 },
  "generator": { "name": "addition-pair", "version": 1, "parameters": { "operand": { "min": 1, "max": 9 }, "sum": { "min": 2, "max": 10 } } },
  "representations": { "help": ["groups"], "explanation": ["groups"] },
  "misconceptionCodes": ["add.oneGroup", "add.concat", "add.offByOne", "add.subtracted", "add.generic"]
}
```

| Field | Rule |
| --- | --- |
| `id`, `version` | The pair is unique across all definitions, including the exploratory `0.1` example; both are part of every generated instance's identity together with a seed |
| `skill` | A skill from `content/skills/` |
| `source` | `generated` (needs `generator`, no `instance`) or `fixed` (needs `instance`, no `generator`) |
| `validator` | Registered name and version |
| `generator.parameters` | Every key is a parameter the generator declares; each `{ min, max }` lies within the generator's domain with `min ≤ max`; the bounds must admit at least one task (for `addition-pair`, some pair of operands in the operand range has a sum in the sum range; for `unknown-addend`, some addend and unknown in their ranges give a total in the total range) |
| `generator.constraints` | Optional names from the generator's declared list (the pilot generator declares none) |
| `instance.prompt` | For fixed tasks: the values the representations read, as integers (`{ "a": 4, "b": 4 }`) |
| `instance.validation` | For fixed tasks: the validator's private data in its artifact shape (`{ "answer": 8 }` for `integer-answer`) |
| `representations.help`, `.explanation` | Registered representations offering that role, drawing the validator's question form, whose supported ranges cover the definition's whole range (a generated family's bounds, or a fixed task's values); the check names the quantity and both ranges when they do not |
| `misconceptionCodes` | Registered codes that the named validator emits |

The retired `arithmetic.*` skill IDs from the prototype are reported with a hint: the registry uses `numbers.*`.

## 8. Name a skill

Every file in `content/skills/` carries the skill's learner-facing name in both release languages, next to its ID ([spec 004](../specs/004-progress-view/contracts/skill-name.md)):

```json
"id": "numbers.addition-within-20",
"name": { "nb": "Addisjon opp til 20", "en": "Addition within 20" },
```

Both languages are required and must contain text; the check reports a missing or blank one as `name.nb` or `name.en`. Learners see the name, for example as a heading in "My work", so review it like lesson text. It is never an identity: records refer to the skill's `id`, and a name can change without changing anything they mean.

## 9. Add a ladder

A skill may list its definitions from easiest to hardest in `content/skills/<id>.json`; "Make it easier" and "More challenge" move along it:

```json
"ladder": [
  { "definition": "numbers.addition.within-10", "version": 1, "description": { "nb": "Summen er høyst 10.", "en": "The sum is at most 10." } },
  { "definition": "numbers.addition.crossing-ten", "version": 1, "description": { "nb": "To ensifrede tall der summen går over 10.", "en": "Two single-digit numbers whose sum goes past 10." } }
]
```

Entries are unique, each definition exists at that version and belongs to this skill, and both sentences are present.

## 10. Add a self-check

A self-check ("Check my understanding", [spec 006](../specs/006-self-checks/spec.md)) is a short list of questions on one skill. Add one file per check version under `content/checks/<domain>/`:

```json
{
  "$schema": "../../../schemas/self-check.pilot.schema.json",
  "schemaVersion": "0.1-pilot",
  "id": "numbers.addition.check-within-20",
  "version": 1,
  "skill": "numbers.addition-within-20",
  "title": { "nb": "Tiervenner og addisjon", "en": "Number bonds and addition" },
  "scope": { "nb": "Addisjon innenfor ti og over tieren", "en": "Addition within ten and across ten" },
  "questions": [
    { "definition": "numbers.addition.within-10", "version": 1, "seed": "22" },
    { "definition": "numbers.addition.within-10", "version": 1, "seed": "24" },
    { "definition": "numbers.addition.crossing-ten", "version": 1, "seed": "105" },
    { "definition": "numbers.addition.crossing-ten", "version": 1, "seed": "62" }
  ]
}
```

| Field | Rule |
| --- | --- |
| `id`, `skill` | Lowercase IDs, as for definitions |
| `version` | Integer, at least 1 |
| `title`, `scope` | Both `nb` and `en`, with text; learners see them on the check's start screen, so review them like lesson text |
| `questions` | 1 to 10, in the order the learner meets them |
| `questions[].definition`, `.version` | A pilot exercise definition at that version |
| `questions[].seed` | For a generated definition, the decimal seed of the question; omitted for a fixed task |

A question is an identity, never operands or an answer. Any question form may be listed: the check screens and the summary write each question as practice and My work do (specs/013). `content/checks/algebra/both-sides-equations.json` is an equation check.

**Finding a seed.** Read the definition's pool from the service, `GET /api/definitions/{id}/{version}/pool`. It lists every question the definition admits, each with the smallest seed that gives it. Pick the questions you want and copy their seeds. In the pilot, seed `22` of `numbers.addition.within-10@1` is 7 + 3, and seed `105` of `numbers.addition.crossing-ten@1` is 8 + 5. A fixed task such as `numbers.addition.four-plus-four@1` is one question and takes no seed.

**Rules across files.** The content check (`npm run validate`) reports each of these with the file and the field:

| Rule | Diagnostic |
| --- | --- |
| `id` and `version` together are unique | `duplicate check identity <id> version <v>; also defined in <file>` |
| `skill` is a defined skill | `skill: skill <id> is not a defined skill` |
| Each question names a pilot definition at that version | `questions[i].definition: <id>@<v> is not a pilot exercise definition` |
| Each definition serves the check's skill | `questions[i].definition: <id>@<v> serves <other>, not <skill>; a check covers one skill` |
| A generated definition has a seed | `questions[i]: <id>@<v> is generated; give the seed of the question` |
| A fixed task has no seed | `questions[i].seed: <id>@<v> is a fixed task; remove the seed` |
| A seed fits in 64 bits (at most 18446744073709551615) | `questions[i].seed: seed is outside the unsigned 64-bit range` |
| No question is listed twice (the same definition, version, and seed) | `questions[i]: the same question as questions[j]` |

The service checks the skill, the definitions, and the seeds again when it loads content, and does not start if one is wrong.

**Two seeds, one question.** The content check runs no generator, so it cannot tell that two different seeds give the same operands. The domain tests (`CheckQuestionsTests`, run by `dotnet test`) resolve every question of every check and fail when two give the same question. They also pin the pilot to 7 + 3, 5 + 4, 8 + 5, and 9 + 4, and each equation check to its four reviewed equations. An equation's third and fourth numbers count, so $3x + 4 = 13$ and $3x + 1 = 13$ are different questions. Seeds from the pool never collide, because the pool lists each question once.

**A new version.** A changed question list is a new version of the check, as for a definition. Add a file with the next `version` instead of editing the released one. Runs already taken keep their own copy of the questions, and the service offers the newest version to new runs.

## 11. Reading a diagnostic

```text
content/lessons/number-bonds-to-ten/en.md:24 anchor: {#pairs} is missing in nb.md (anchors must match across languages)
content/exercises/numbers/addition-within-20.json representations.help[0]: make-ten supports sum 11–18 but the definition allows sum 11–20
content/skills/numbers.addition-within-20.json ladder[1]: definition algebra.one-step@1 belongs to skill algebra.one-step-equations, not numbers.addition-within-20
content/checks/numbers/addition-within-20.json questions[3]: numbers.addition.crossing-ten@1 is generated; give the seed of the question
warning: content/lessons/x/lesson.json practice[0]: definition numbers.addition.within-10@1 serves skill numbers.addition-within-20, which is not among this lesson's skills
```

Path, then line when there is one, then the field or element, then what is wrong, then in parentheses what was expected. Warnings do not fail the check. The last line summarizes: `Content validation passed: 20 file(s), 9 skill(s), 1 lesson(s), 4 definition(s), 1 check(s), 5 registries.`

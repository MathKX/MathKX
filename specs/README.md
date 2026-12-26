# Feature specifications

Specifications are written with GitHub Spec Kit and governed by the ratified [constitution](../.specify/memory/constitution.md). Each specification cites its requirement sources and the [decision-log](../docs/reviews/round-01/decision-log.md) rows it depends on, and treats the round-04 verification reports as evidence rather than restating them. A specification may not change an established requirement or an accepted ADR; a conflict goes back to the decision log.

## Order

Specifications follow the backlog order recorded in the decision log (feature verdicts of 2026-10-18):

| Spec | Decision-log feature | Scope |
| --- | --- | --- |
| [001-pilot-content-contract](001-pilot-content-contract/spec.md) | F1 | Schemas, folder layout, directive and notation rules, and validator checks for lessons, exercise definitions, and skill ladders (implemented, PR 20) |
| [002-practice-flow](002-practice-flow/spec.md) | F2, F3, F4 | The first learner-visible practice loop: domain generator and validator, thin service, web practice flow with help-first feedback, the ladder transitions between the two milestone definitions, and the minimum guest session record with derived outcomes; establishes the application layout |
| [003-lesson-rendering](003-lesson-rendering/spec.md) | F5 | Lesson rendering and the detour back to an exercise, with the honest answer-reveal notice and recording (implemented: first release PR 30, then US4, US5, and polish) |
| [004-progress-view](004-progress-view/spec.md) | F6 | The progress view across skills and lessons, "Lesson viewed" history, and replay of recorded deliveries; adds localized skill names to the content contract (implemented: PRs 36, 38, 40, and 41, then polish) |
| [005-repeats-and-sessions](005-repeats-and-sessions/spec.md) | F7 | Repeat avoidance, "Repeat this question", and further session controls (implemented: PRs 44, 45, 46, and 48, then polish) |
| [006-self-checks](006-self-checks/spec.md) | F8 | Self-checks ("Check my understanding"): an independent, bounded check from an authored list, the one-way switch to supported practice, the three-group summary, and checks in "My work"; milestone one is closed (DL-041, [close-out](../docs/reviews/2026-10-31-milestone-one-close-out.md)) (implemented: PRs 52, 53, 54, 55, and 56, then polish) |
| [007-profiles-and-persistence](007-profiles-and-persistence/spec.md) | F9 | Profiles, recovery, and persistence: setup without personal details, sign-in and sessions on shared devices, recovery by codes and optional email, the signed-in record on the server, guest work on sign-in, settings, deletion, retention, export, and the privacy notice, from the accepted [design](../docs/architecture/proposals/profiles-recovery-and-persistence.md) and ADRs 0012 and 0013 (draft) |
| [008-one-step-equations](008-one-step-equations/spec.md) | DL-006 milestone two | One-step equations: the lesson "Equations and the balance" and its interactive balance explorer for $x + a = b$; practice follows in a later change (implemented in one PR) |
| [009-equations-practice](009-equations-practice/spec.md) | DL-006 milestone two; DL-044 | Practice for one-step equations: the question form $x + a = b$ beside $a + b = ?$, a generator, a validator with five misconception codes, balance help and explanation, a two-rung ladder, and the lesson's practice entries |
| [011-two-step-equations](011-two-step-equations/spec.md) | DL-006 milestone two; DL-044 | Two-step equations $ax + c = b$: the skill and lesson "Two steps on the balance", the two-step explorer, an optional third number on a question, the question form `two-step`, a generator, a validator with six misconception codes, and help that takes away and then shares |
| [010-equations-sharing](010-equations-sharing/spec.md) | DL-006 milestone two; DL-044 | Equations $ax = b$: the sharing explorer on the balance, the question form `unknown-factor`, a generator, a validator with six misconception codes, sharing help, and the ladder's third rung |
| [012-equations-both-sides](012-equations-both-sides/spec.md) | DL-006 milestone two; DL-044 | Equations with $x$ on both sides, $ax + c = dx + b$: the skill and lesson "Boxes on both pans", the both-sides explorer, an optional fourth number on a question, the question form `both-sides`, a generator, a validator with six misconception codes, and help that takes the boxes off, then the weights, then shares |
| [013-equation-checks](013-equation-checks/spec.md) | F8; DL-006 milestone two; DL-044 | Self-checks for equations: the check screens and the summary write every question form, the service's answer names its form, and one four-question check per equation skill |
| [014-missing-part-to-ten](014-missing-part-to-ten/spec.md) | O2; DL-006 milestone two; DL-044 | The missing part that makes ten: practice of `a + ? = 10` with the ten-frame as help, and a self-check for "Number bonds to ten" |
| [015-negative-numbers](015-negative-numbers/spec.md) | Owner, 2026-12-17; DL-044 | Negative numbers: adding and subtracting with numbers that may be negative, on a number line, with two skills, two lessons, five exercise families, and two self-checks |
| [016-fractions](016-fractions/spec.md) | Owner, 2026-12-17 | Fractions: what a fraction is on a bar and a number line, equivalent fractions, and adding and subtracting with the same denominator, with three skills, three lessons, six exercise families, and three self-checks |
| [017-percent](017-percent/spec.md) | Owner, 2026-12-17 | A part of a number, and percent: a fraction of a number, percent as parts of 100, and percent of a number, with three skills, three lessons, six exercise families, and three self-checks |
| [018-area-and-perimeter](018-area-and-perimeter/spec.md) | Owner, 2026-12-18 | Area and perimeter: perimeter as the way around, area as squares in rows, and an L-shape cut into rectangles, with three skills, three lessons, six exercise families, and three self-checks |
| [019-powers-roots-pythagoras](019-powers-roots-pythagoras/spec.md) | Owner, 2026-12-18 | Powers, square roots, and Pythagoras: a square number as a square on a grid, a power as repeated factors, a root as the side of a square, and the squares on a right triangle's sides, with three skills, three lessons, five exercise families, and three self-checks |
| [020-multiplication-and-division](020-multiplication-and-division/spec.md) | Owner, 2026-12-18 | Multiplication and division: equal groups, a product as rows of squares turned either way round, and a division as rows of the divisor, with three skills, three lessons, five exercise families, and three self-checks |
| [021-multiplying-negative-numbers](021-multiplying-negative-numbers/spec.md) | Owner, 2026-12-18 | Multiplying and dividing negative numbers: a pattern of products that counts past 0, and a table of signs for division, with one skill, one lesson, three exercise families, and one self-check |
| [022-unlike-fractions](022-unlike-fractions/spec.md) | Owner, 2026-12-18 | Adding and subtracting fractions with different denominators: two bars cut into the same number of parts, with one skill, one lesson, three exercise families, and one self-check |
| [023-signed-equations](023-signed-equations/spec.md) | Owner, 2026-12-18 | Equations with negative numbers: the working written line by line, with one skill, one lesson, three exercise families, and one self-check |
| [024-order-of-operations](024-order-of-operations/spec.md) | Owner, 2026-12-18 | The order of operations: times before plus and minus, and brackets first, with one skill, one lesson, three exercise families, and one self-check |
| [025-factors-and-multiples](025-factors-and-multiples/spec.md) | Owner, 2026-12-18 | Common factors and multiples: the greatest common factor and the least common multiple of two numbers, with one skill, one lesson, three exercise families, and one self-check |
| [026-rounding](026-rounding/spec.md) | Owner, 2026-12-18 | Rounding to the nearest ten and hundred on a number line, with one skill, one lesson, three exercise families, and one self-check |
| [027-place-value](027-place-value/spec.md) | Owner, 2026-12-18 | Place value: what a digit is worth in a number up to 9999, in a table of places, with one skill, one lesson, three exercise families, and one self-check |
| [028-length-units](028-length-units/spec.md) | Owner, 2026-12-18 | Units of length: changing a length between mm, cm, dm, m, and km on a ladder of units, with one skill, one lesson, three exercise families, and one self-check |
| [029-time-units](029-time-units/spec.md) | Owner, 2026-12-18 | Units of time: changing a time between seconds, minutes, hours, and days on a ladder, with one skill, one lesson, three exercise families, and one self-check |
| [030-volume-units](030-volume-units/spec.md) | Owner, 2026-12-18 | Units of volume: changing a volume between litres, decilitres, centilitres, and millilitres on a ladder, with one skill, one lesson, three exercise families, and one self-check |
| [031-mass-units](031-mass-units/spec.md) | Owner, 2026-12-18 | Units of mass: changing a mass between grams, hectograms, kilograms, and tonnes on a ladder, with one skill, one lesson, three exercise families, and one self-check |
| [032-angles](032-angles/spec.md) | Owner, 2026-12-19 | Angles: the missing angle on a straight line, in a triangle, and around a point, with one skill, one lesson, three exercise families, and one self-check |
| [033-mean](033-mean/spec.md) | Owner, 2026-12-19 | The mean: the mean of three whole numbers as bars evened out, with one skill, one lesson, three exercise families, and one self-check |
| [034-cuboid-volume](034-cuboid-volume/spec.md) | Owner, 2026-12-19 | The volume of a box: length times width times height, as layers of centimetre cubes, with one skill, one lesson, three exercise families, and one self-check |
| [035-cuboid-surface-area](035-cuboid-surface-area/spec.md) | Owner, 2026-12-19 | The surface area of a box: its six faces in three pairs, added, with one skill, one lesson, three exercise families, and one self-check |
| [036-triangle-area](036-triangle-area/spec.md) | Owner, 2026-12-19 | The area of a triangle: half the rectangle around it, with one skill, one lesson, three exercise families, and one self-check |
| [037-unit-rate](037-unit-rate/spec.md) | Owner, 2026-12-19 | Going through one: the price of one ticket, then of the number asked about, with one skill, one lesson, three exercise families, and one self-check |
| [038-ratio](038-ratio/spec.md) | Owner, 2026-12-19 | Sharing in a ratio: the number of parts, one part, then the first share, with one skill, one lesson, three exercise families, and one self-check |
| [039-discount](039-discount/spec.md) | Owner, 2026-12-19 | A price cut by a percent: the cut in kroner, then the new price, with one skill, one lesson, three exercise families, and one self-check |
| [040-perimeter-side](040-perimeter-side/spec.md) | Owner, 2026-12-19 | A side from the perimeter: half the perimeter, then the other side, with one skill, one lesson, three exercise families, and one self-check |
| [041-area-side](041-area-side/spec.md) | Owner, 2026-12-19 | A side from the area: one row of squares, then the rows, with one skill, one lesson, three exercise families, and one self-check |
| [042-box-height](042-box-height/spec.md) | Owner, 2026-12-19 | A box's height from its volume: the bottom layer, then the layers, with one skill, one lesson, three exercise families, and one self-check |
| [043-mean-missing](043-mean-missing/spec.md) | Owner, 2026-12-19 | The missing number from the mean: the sum of all three, less the two given, with one skill, one lesson, three exercise families, and one self-check |
| [044-markup](044-markup/spec.md) | Owner, 2026-12-19 | A price raised by a percent: the rise in kroner, then the new price, with one skill, one lesson, three exercise families, and one self-check |
| [045-find-the-percent](045-find-the-percent/spec.md) | Owner, 2026-12-20 | Finding the percentage: a part of a whole as a fraction in lowest terms, then in hundredths, with one skill, one lesson, three exercise families, and one self-check |
| [046-whole-from-percent](046-whole-from-percent/spec.md) | Owner, 2026-12-20 | The whole from a part and its percent: the percent as a fraction in lowest terms, one part, then all the parts, with one skill, one lesson, three exercise families, and one self-check |
| [047-cut-percent](047-cut-percent/spec.md) | Owner, 2026-12-20 | The percentage a price is cut by: the cut in kroner as a fraction of the old price in lowest terms, then in hundredths, with one skill, one lesson, three exercise families, and one self-check |
| [048-rise-percent](048-rise-percent/spec.md) | Owner, 2026-12-20 | The percentage a price is raised by: the rise in kroner as a fraction of the old price in lowest terms, then in hundredths, with one skill, one lesson, three exercise families, and one self-check |
| [049-parallelogram-area](049-parallelogram-area/spec.md) | Owner, 2026-12-20 | The area of a parallelogram: the triangle the height cuts off moved to make a rectangle, base times height, with one skill, one lesson, three exercise families, and one self-check |
| [050-trapezoid-area](050-trapezoid-area/spec.md) | Owner, 2026-12-20 | The area of a trapezoid: a copy turned upside down makes a parallelogram, the parallel sides added times the height halved. Draft before the educator review (DL-044). |
| [051-substitution](051-substitution/spec.md) | Owner, 2026-12-20 | Putting numbers in expressions: the value of $a x + b$ when $x$ is a given number, $3x$ read as $3 \cdot x$. Draft before the educator review (DL-044). |
| [052-distance](052-distance/spec.md) | Owner, 2026-12-20 | Speed and distance: how far a car goes at a speed in km/h for a whole number of hours, on a road cut into hours. Draft before the educator review (DL-044). |
| [053-slope](053-slope/spec.md) | Owner, 2026-12-21 | Slope: the whole-number slope of a line through two points on a grid from 0 to 10, by the steps from one point to the other. The first topic in functions. Draft before the educator review (DL-044). |
| [054-range](054-range/spec.md) | Owner, 2026-12-21 | Range: the largest less the smallest of four whole numbers, on a number line with the ends marked; negative numbers in the last family. Draft before the educator review (DL-044). |
| [055-intercept](055-intercept/spec.md) | Owner, 2026-12-22 | The y-intercept: where a line through two points on a grid crosses the y axis, walked back from the first point with the slope. Draft before the educator review (DL-044). |
| [056-median](056-median/spec.md) | Owner, 2026-12-22 | Median: midway between the two in the middle of four whole numbers, on a number line with the two marked; negative numbers in the last family. Draft before the educator review (DL-044). |
| [057-probability](057-probability/spec.md) | Owner, 2026-12-22 | Probability: a red ball from a bag of red and blue ones, as a fraction, with every ball drawn and counted. The first topic in probability. Draft before the educator review (DL-044). |
| [058-number-sequences](058-number-sequences/spec.md) | Owner, 2026-12-22 | Number sequences: a term far along a sequence that changes by the same amount each time, by the steps from the first term. The first topic in sequences. Draft before the educator review (DL-044). |
| [059-multiplying-fractions](059-multiplying-fractions/spec.md) | Owner, 2026-12-22 | Multiplying two proper fractions, as a part of a part of one rectangle. Draft before the educator review (DL-044). |
| [060-dividing-fractions](060-dividing-fractions/spec.md) | Owner, 2026-12-22 | Dividing one proper fraction by another, as how many times the second fits in the first. Draft before the educator review (DL-044). |
| [061-adding-decimals](061-adding-decimals/spec.md) | Owner, 2026-12-22 | Adding two decimals in columns, and answers that are decimals. Draft before the educator review (DL-044). |
| [062-subtracting-decimals](062-subtracting-decimals/spec.md) | Owner, 2026-12-22 | Subtracting one decimal from another in columns, with exchanges. Draft before the educator review (DL-044). |
| [063-multiplying-decimals](063-multiplying-decimals/spec.md) | Owner, 2026-12-22 | A number with tenths times a whole number or a number with tenths, as an area. Draft before the educator review (DL-044). |
| [064-dividing-decimals](064-dividing-decimals/spec.md) | Owner, 2026-12-22 | A number with tenths divided by a whole number, or a number by one with tenths, as a bar. Draft before the educator review (DL-044). |
| [065-fractions-as-decimals](065-fractions-as-decimals/spec.md) | Owner, 2026-12-22 | A fraction as a decimal, in tenths or hundredths, on squares. Draft before the educator review (DL-044). |
| [066-decimals-as-fractions](066-decimals-as-fractions/spec.md) | Owner, 2026-12-22 | A decimal with tenths or hundredths as a fraction, on squares. Draft before the educator review (DL-044). |
| [067-decimals-times-ten](067-decimals-times-ten/spec.md) | Owner, 2026-12-22 | A decimal times 10 or 100, in a table of places. Draft before the educator review (DL-044). |
| [068-dividing-by-ten](068-dividing-by-ten/spec.md) | Owner, 2026-12-22 | A number divided by 10 or 100, in the same table of places. Draft before the educator review (DL-044). |
| [069-rounding-decimals](069-rounding-decimals/spec.md) | Owner, 2026-12-22 | A decimal rounded to the nearest tenth or whole number, on the number line of spec 026. Draft before the educator review (DL-044). |
| [070-mixed-numbers-as-fractions](070-mixed-numbers-as-fractions/spec.md) | Owner, 2026-12-22 | A mixed number written as one fraction, on bars cut into parts. Draft before the educator review (DL-044). |
| [071-fractions-as-mixed-numbers](071-fractions-as-mixed-numbers/spec.md) | Owner, 2026-12-22 | A fraction above 1 written as a mixed number, the first answer of that kind. Draft before the educator review (DL-044). |
| [072-simplifying-fractions](072-simplifying-fractions/spec.md) | Owner, 2026-12-23 | A fraction written in lowest terms, the first topic where no other equal fraction is right. Draft before the educator review (DL-044). |
| [073-fractions-times-whole-numbers](073-fractions-times-whole-numbers/spec.md) | Owner, 2026-12-23 | A fraction times a whole number. Draft before the educator review (DL-044). |
| [074-dividing-fractions-by-whole-numbers](074-dividing-fractions-by-whole-numbers/spec.md) | Owner, 2026-12-23 | A fraction divided by a whole number. Draft before the educator review (DL-044). |
| [075-dividing-whole-numbers-by-fractions](075-dividing-whole-numbers-by-fractions/spec.md) | Owner, 2026-12-23 | A whole number divided by a fraction. Draft before the educator review (DL-044). |
| [076-circle-circumference](076-circle-circumference/spec.md) | Owner, 2026-12-23 | The circumference of a circle, with 3.14 for π. Draft before the educator review (DL-044). |
| [077-circle-area](077-circle-area/spec.md) | Owner, 2026-12-23 | The area of a circle, with 3.14 for π. Draft before the educator review (DL-044). |
| [078-circle-diameter](078-circle-diameter/spec.md) | Owner, 2026-12-23 | The diameter or the radius of a circle from its circumference, with 3.14 for π. Draft before the educator review (DL-044). |
| [079-cylinder-volume](079-cylinder-volume/spec.md) | Owner, 2026-12-23 | The volume of a cylinder from its radius or diameter and its height, with 3.14 for π. Draft before the educator review (DL-044). |
| [080-travel-time](080-travel-time/spec.md) | Owner, 2026-12-23 | How many hours a trip takes, from the distance and the speed. Draft before the educator review (DL-044). |
| [081-travel-speed](081-travel-speed/spec.md) | Owner, 2026-12-23 | The speed of a car from how far it drives and how many hours it takes. Draft before the educator review (DL-044). |
| [082-map-scale](082-map-scale/spec.md) | Owner, 2026-12-23 | A length in reality from a map or a drawing and its scale, and the other way round. Draft before the educator review (DL-044). |
| [083-simple-interest](083-simple-interest/spec.md) | Owner, 2026-12-23 | The interest on an amount in the bank, for several years or for some months. Draft before the educator review (DL-044). |
| [084-counting-combinations](084-counting-combinations/spec.md) | Owner, 2026-12-23 | In how many ways one thing of each kind can be chosen, from two or three kinds. Draft before the educator review (DL-044). |
| [085-power-rules](085-power-rules/spec.md) | Owner, 2026-12-23 | The exponent when two powers of the same base are multiplied or divided. Draft before the educator review (DL-044). |
| [086-standard-form](086-standard-form/spec.md) | Owner, 2026-12-23 | A number in standard form written out, or the exponent of a large or a small number in standard form. Draft before the educator review (DL-044). |
| [087-like-terms](087-like-terms/spec.md) | Owner, 2026-12-23 | The number before x when two terms with x are collected and a number without x is left on its own. Draft before the educator review (DL-044). |
| [088-expanding-brackets](088-expanding-brackets/spec.md) | Owner, 2026-12-23 | The number without x when a number is multiplied into brackets with a term with x and a number. Draft before the educator review (DL-044). |
| [089-factorizing](089-factorizing/spec.md) | Owner, 2026-12-23 | The largest number that can be taken outside brackets, when the two terms of an expression have a common factor. Draft before the educator review (DL-044). |
| [090-growth-factors](090-growth-factors/spec.md) | Owner, 2026-12-24 | The number to multiply by when something goes up or down by a percent. Draft before the educator review (DL-044). |
| [091-repeated-growth](091-repeated-growth/spec.md) | Owner, 2026-12-24 | What an amount becomes when it grows or falls by the same percent every year. Draft before the educator review (DL-044). |
| [092-equation-pairs](092-equation-pairs/spec.md) | Owner, 2026-12-24 | Finding x in two equations with x and y by adding them or subtracting one from the other. Draft before the educator review (DL-044). |
| [093-subtraction-within-20](093-subtraction-within-20/spec.md) | Owner, 2026-12-24 | Subtraction with whole numbers up to 20, across ten by way of ten. Draft before the educator review (DL-044). |
| [094-adding-two-digit-numbers](094-adding-two-digit-numbers/spec.md) | Owner, 2026-12-24 | Adding two-digit numbers by adding the tens and the ones, also above 100. Draft before the educator review (DL-044). |
| [095-subtracting-two-digit-numbers](095-subtracting-two-digit-numbers/spec.md) | Owner, 2026-12-24 | Subtracting two-digit numbers by jumping back, the tens first, also from numbers of 100 or more. Draft before the educator review (DL-044). |
| [096-multiplying-two-digit-numbers](096-multiplying-two-digit-numbers/spec.md) | Owner, 2026-12-24 | Multiplying a two-digit number by a one-digit number by splitting it into tens and ones. Draft before the educator review (DL-044). |
| [097-division-with-a-remainder](097-division-with-a-remainder/spec.md) | Owner, 2026-12-24 | Finding what is left over when one number does not go into another exactly. Draft before the educator review (DL-044). |
| [098-dividing-larger-numbers](098-dividing-larger-numbers/spec.md) | Owner, 2026-12-24 | Dividing a number by a one-digit number by splitting it into two parts that are easy to divide. Draft before the educator review (DL-044). |
| [099-similar-triangles](099-similar-triangles/spec.md) | Owner, 2026-12-24 | Finding an unknown side when two triangles are similar. Draft before the educator review (DL-044). |
| [100-two-digit-times-two-digit](100-two-digit-times-two-digit/spec.md) | Owner, 2026-12-24 | Multiplying two two-digit numbers by splitting both into tens and ones. Draft before the educator review (DL-044). |
| [101-expected-number](101-expected-number/spec.md) | Owner, 2026-12-24 | How many times something can be expected to happen in many tries. Draft before the educator review (DL-044). |
| [102-polygon-angles](102-polygon-angles/spec.md) | Owner, 2026-12-24 | The angles of a polygon, found by splitting it into triangles. Draft before the educator review (DL-044). |
| [103-speed-units](103-speed-units/spec.md) | Owner, 2026-12-24 | A speed changed between metres per second and kilometres per hour. Draft before the educator review (DL-044). |
| [104-line-zero](104-line-zero/spec.md) | Owner, 2026-12-24 | Where a line crosses the x-axis, from its equation. Draft before the educator review (DL-044). |
| [105-front-page](105-front-page/spec.md) | Owner, 2026-12-25 | The front page by area, with a search and the way back. |
| [106-area-units](106-area-units/spec.md) | Owner, 2026-12-25 | An area changed between m², dm², cm², and mm². Draft before the educator review (DL-044). |
| [107-pyramid-volume](107-pyramid-volume/spec.md) | Owner, 2026-12-26 | The volume of a pyramid on a square or a rectangle. Draft before the educator review (DL-044). |

## Working on a checked-in specification

Spec Kit remembers the active feature in `.specify/feature.json`, which is deliberately not committed (it is per-checkout state). On a fresh checkout the planning and task skills therefore cannot find a specification until you select it. Either recreate the pointer:

```bash
printf '{\n  "feature_directory": "specs/001-pilot-content-contract"\n}\n' > .specify/feature.json
```

or set the environment variable for the session:

```bash
export SPECIFY_FEATURE_DIRECTORY=specs/001-pilot-content-contract
```

Then run `/speckit-plan`, `/speckit-tasks`, and so on as usual. Creating a new specification with `/speckit-specify` writes the pointer for you.

The scripts under `.specify/scripts/bash/` are committed with the executable bit set; if your checkout loses it, invoke them through `bash` (for example `bash .specify/scripts/bash/setup-plan.sh --json`).

## Layout

```text
specs/
  NNN-short-name/
    spec.md                 what and why, user stories, requirements, success criteria
    checklists/             quality checklists (requirements.md is maintained by the specify and clarify skills)
    plan.md                 how: stack, structure, constitution check (written by /speckit-plan)
    research.md, data-model.md, contracts/, quickstart.md
    tasks.md                ordered implementation tasks (written by /speckit-tasks)
```

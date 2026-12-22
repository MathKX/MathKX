# Feature Specification: Probability

**Feature Branch**: `claude/topic-43`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 139, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the probability of one draw in years 7 to 9; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `statistics.probability`, after `numbers.fractions`, with one lesson, three exercise families, and one self-check. It is the first topic in probability, and sits in the `statistics` area with the mean, the range, and the median.

## User Scenarios & Testing

### User Story 1 – A red ball from a bag (Priority: P1)

A bag holds red and blue balls. One is drawn at random, so every ball is as likely as any other. A learner finds the probability that it is red. With 3 red and 5 blue balls it is $\frac{3}{8}$. With 4 red and 2 blue it is $\frac{4}{6}$, or $\frac{2}{3}$.

**Acceptance Scenarios**:

1. **Given** the lesson "Probability", **Then** it says that a probability is a number from 0, cannot happen, to 1, certain; that a ball drawn at random means every ball is as likely to be drawn as any other; works 3 red and 4 blue balls as $\frac{3}{3 + 4} = \frac{3}{7}$ and 6 red and 4 blue as $\frac{6}{6 + 4} = \frac{6}{10} = \frac{3}{5}$; and warns against red over blue.
2. **Given** a bag with 4 red and 2 blue balls:
   - **When** the learner answers $\frac{4}{6}$, $\frac{2}{3}$, or any equal fraction, **Then** the answer is correct.
   - **When** the learner answers 4, **Then** the feedback says that one number is no fraction.
   - **When** the learner answers $\frac{4}{2}$, **Then** the feedback names the red balls against the blue ones.
   - **When** the learner answers $\frac{2}{6}$, **Then** the feedback names the probability of a blue ball.
   - **When** the learner answers $\frac{6}{4}$, **Then** the feedback names the numbers swapped.
   - **When** the learner answers $\frac{1}{6}$, **Then** the feedback names the probability of one particular ball.
3. **Given** a question, **When** the learner asks for help, **Then** the help draws every ball; then counts them all, $4 + 2 = 6$; and only on its last step gives the probability, with the fraction in lowest terms when it can be simplified.

### Edge Cases

- Each colour has at least 2 balls, so the question reads right in both languages, and the bag has at most 20, so the figure draws every ball.
- The families: 5 to 8 balls (14 questions), 9 to 12 (30), and 13 to 20 (108).
- A slip is recognised by its value, so a simplified slip gets the same feedback. No two slips are ever equal. With as many red as blue balls, the probability of blue is the answer, and it is correct.
- Two bags with the colours swapped, as 2 red and 3 blue and 3 red and 2 blue, are two questions, so practice asks both before it repeats one.
- An answer need not be in lowest terms: the skill is the probability, not simplifying.
- A ball's colour never stands alone: each has a letter, R or B, the same in both languages, and the figure is described in words.
- The answer is written with a slash, so the answer field opens a keyboard that has one.

## Requirements

- **FR-001**: The content contract MUST register the question form `probability`, the probability of a red ball from `a` red and `b` blue ones, $\frac{a}{a + b}$, with generator `probability@1`, validator `probability-answer@1`, which reads a fraction, and codes `chance.count`, `chance.toOther`, `chance.other`, `chance.flipped`, `chance.one`, and `chance.generic`. The generator takes `total`, all the balls, and `red`, enumerated in that order. A correct answer gets `chance.correct`.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `probability-balls` MUST draw the balls, `red` and `blue`; then give `all`, their number; then, on the last step only, the probability `x`, and `lowest` when it can be simplified. The balls MUST be described in words. The service MUST supply every value; the learner app MUST only draw them.
- **FR-004**: The visual component MUST be `probability`, with `a` and `b`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it has a visual of the same bag, or writes the red balls over all the balls added with its result, as given or in lowest terms, as $\frac{4}{4 + 2} = \frac{4}{6}$ or $\frac{4}{4 + 2} = \frac{2}{3}$.
- **FR-006**: `statistics.probability` MUST come after `numbers.fractions` and have three rungs: bags with 5 to 8, 9 to 12, and 13 to 20 balls.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- One draw, two colours, and always the probability of red. Three colours, "not red", dice, coins, spinners, a probability as a decimal or a percentage, and two draws are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

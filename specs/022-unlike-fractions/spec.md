# Feature Specification: Fractions with Different Denominators

**Feature Branch**: `claude/unlike-fractions`
**Created**: 2026-12-18
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green.
- [Spec 016](../016-fractions/spec.md): fractions on a bar, equal fractions, and adding and subtracting with the same denominator, which said that different denominators would come later.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). Spec 016 read the aims after year 5 as asking for strategies for calculating with fractions, and placed the calculation in years 7 and 8. This spec follows it; it has not checked the aims again, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-18, so this ships as a draft before the educator review.

One skill, one lesson, three exercise families, and one self-check: $\frac{1}{2} + \frac{1}{4}$, $\frac{1}{2} + \frac{1}{3}$, and $\frac{3}{4} - \frac{1}{6}$.

## User Scenarios & Testing

### User Story 1 – Add with different denominators (Priority: P1)

A learner works out $\frac{1}{2} + \frac{1}{4}$ and $\frac{1}{2} + \frac{1}{3}$, and can say why the parts must first be the same size.

**Acceptance Scenarios**:

1. **Given** the lesson "Fractions with different denominators", **Then** it shows halves and quarters on two bars that cannot be counted together, cuts the halves into quarters, and then counts the quarters; and it does the same for halves and thirds, which are both cut into sixths. Each has a visual the learner steps through.
2. **Given** $\frac{1}{2} + \frac{1}{3}$:
   - **When** the learner answers 5/6, 10/12, or another equal fraction, **Then** the answer is correct.
   - **When** the learner answers 2/5, **Then** the feedback says that the numerators and the denominators were added each on their own.
   - **When** the learner answers 2/6, 2/3, or 2/2, **Then** the feedback says that the numerators were added without making the parts the same size.
3. **Given** a sum, **When** the learner asks for visual help, **Then** two bars show the fractions. The first step shows that their parts differ in size, the second cuts both bars into the same number of parts, and only the last puts the parts on one bar and names the answer.

### User Story 2 – Subtract with different denominators (Priority: P1)

A learner works out $\frac{3}{4} - \frac{1}{6}$ in the same way: both into twelfths, then $\frac{9}{12} - \frac{2}{12} = \frac{7}{12}$.

1. **Given** $\frac{3}{4} - \frac{1}{6}$, **When** the learner answers 7/12, **Then** the answer is correct; **When** they answer 2/2, 2/12, or 2/6, **Then** the feedback names the slip as in US1.

### User Story 3 – Check my understanding (Priority: P2)

1. **Given** the skill, **When** the learner chooses "Check my understanding", **Then** a four-question self-check runs as spec 006 describes.

### User Story 4 – The same for everyone (Priority: P1)

As in spec 016 US5: each bar is described in words, with its number of parts and the number coloured; added and removed parts differ by pattern as well as by colour; a fraction is typed with a slash; and no description names the answer before the last step.

### Edge Cases

- $\frac{1}{2} + \frac{1}{2}$ has the same denominator and is never asked here; spec 016 asks it.
- A fraction not in lowest terms, such as $\frac{6}{12}$, is never asked: next to $\frac{1}{2}$ it is the same half written with more parts. So no sum makes exactly one whole, and no difference is 0.
- A sum above 1 is never asked, nor a difference of 0 or below. The bars stand for one whole.
- $\frac{1}{2} + \frac{1}{4}$ answered 2/6 adds both parts, and is `parts`; answered 2/4 or 2/2, it adds the numerators only, and is `numerators`.

## Requirements

### Functional Requirements

- **FR-001**: The content contract MUST register the question forms `unlike-fraction-sum` ($\frac{a}{b} + \frac{c}{d}$) and `unlike-fraction-difference` ($\frac{a}{b} - \frac{c}{d}$), with $b \ne d$, and for each:
  - A generator, `unlike-fraction-sum@1` and `unlike-fraction-difference@1`, each with the parameters `first` and `second`, the bounds of $b$ and $d$. Each enumerates $b$, then $d$, then $a$, then $c$, ascending, and keeps the questions whose common denominator (the least common multiple of $b$ and $d$) is at most 12, whose fractions are proper and in lowest terms, and whose sum is at most 1 or whose difference is above 0.
  - A validator, `unlike-fraction-sum-answer@1` and `unlike-fraction-difference-answer@1`, which compares the answer as an exact number and emits one code, in this precedence: correct; `count` (a whole number that is not the answer); `parts` (the numerators and the denominators each added, or each subtracted); `numerators` (the numerators added or subtracted, over $b$, $d$, or the common denominator); `generic`. The codes start with `usum.` and `udiff.`.
- **FR-002**: Every denominator MUST lie within 2 to 12, and the common denominator MUST be at most 12, so every bar can be drawn with parts that can be counted.
- **FR-003**: The representation `common-parts` MUST serve both forms. The service MUST supply the common denominator and both fractions written with it; the learner app MUST only draw them. Until the last step, no visual names the answer.
- **FR-004**: The visual components MUST be `unlike-fraction-sum` and `unlike-fraction-difference`, each with `a`, `b`, `c`, and `d`, stepping through one question.
- **FR-005**: A lesson MUST be taken to show the answer when it writes the question's calculation and its result in one equality, perhaps with steps between, a sum in either order; or when it has a visual for the same calculation.
- **FR-006**: The new skill `numbers.unlike-fractions` MUST come after `numbers.adding-fractions` and `numbers.equal-fractions`, and have three rungs: a half and another fraction (`first` 2 to 2, `second` 3 to 12), any two denominators (`first` 2 to 6, `second` 2 to 12), and subtraction with the same bounds.
- **FR-007**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with visual help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-007.

## Assumptions

- Cutting both bars into the same number of parts is the reason the lesson gives. The least common multiple is used, and named "a number both denominators go into"; no educator has judged this.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

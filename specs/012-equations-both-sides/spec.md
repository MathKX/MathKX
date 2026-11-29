# Feature Specification: Equations Like 3x + 2 = x + 8, With x on Both Sides

**Feature Branch**: `claude/equations-both-sides`
**Created**: 2026-11-29
**Status**: Draft
**Sources**: [spec 008](../008-one-step-equations/spec.md) (the balance and its rule), [spec 010](../010-equations-sharing/spec.md) (sharing into equal groups), [spec 011](../011-two-step-equations/spec.md) (two steps, the third number), DL-006, and DL-044 as extended on 2026-11-29 (this lesson and its practice ship before the educator review, which stays owed and covers them too).

A short specification by design: one topic, one change. Boxes now stand on both pans. Taking the same boxes off both pans leaves an equation the learner already solves in two steps, so the new skill and lesson add one move to spec 011: $ax + c = dx + b$.

## User Scenarios & Testing

### User Story 1 – Boxes on both pans (Priority: P1)

A new lesson, "Boxes on both pans", shows $3x + 2 = x + 8$: three boxes marked $x$ and 2 unit weights on the left pan, one box and 8 unit weights on the right, the scale level.

**Acceptance Scenarios**:

1. **Given** the explorer, **When** the learner chooses "Take one box off both pans", **Then** one box leaves each pan, the scale stays level, and the equation reads $2x + 2 = 8$.
2. **Given** the explorer, **When** the learner chooses "Take one weight off both pans", **Then** one loose weight leaves each pan, and the equation reads $3x + 1 = x + 7$; boxes and weights may be taken off in either order.
3. **Given** a box is still on the right pan or loose weights are still beside the boxes on the left, **Then** "Give each group one weight" is disabled, and the explorer says what to take off first, so the boxes stand alone on one pan.
4. **Given** the boxes stand alone ($2x = 6$), **When** the learner shares the weights one round at a time and then chooses "Keep one box and one group", **Then** one box balances 3 weights and the explorer says $x = 3$ with the check $3 × 3 + 2 = 11$ and $3 + 8 = 11$.
5. **Given** any state, **When** the learner chooses "Undo" or "Start again", **Then** the previous or the authored state returns.

### User Story 2 – Practise ax + c = dx + b (Priority: P1)

**Acceptance Scenarios**:

1. **Given** the skill "Equations with x on both sides", whose prerequisite is "Two-step equations", **Then** its ladder has one rung, equations such as $3x + 2 = x + 8$, and the lesson lists it as practice.
2. **Given** $4x + 1 = 2x + 9$, **When** the learner answers 4, **Then** the answer is correct, and the feedback says that $4 × 4 + 1$ and $2 × 4 + 9$ give the same number; the help's last step shows both as 17. **When** the learner answers 8, **Then** the feedback says the weights still need sharing. **When** the answer comes from ignoring the boxes on the right, from adding them to the left, or from adding $c$ instead of taking it away, **Then** the feedback names that mistake. One away gets "nearly"; any other wrong answer gets a general hint that offers the balance.
3. **Given** a question, **When** the learner asks for visual help, **Then** the balance shows both pans, then $d$ boxes taken off both pans, then $c$ weights taken off both pans, then the first round of sharing, then one box against one group with $x$; only the last step shows the answer. When one round would share every weight ($x = 1$), the fourth step marks the empty groups instead, as in spec 011.

### User Story 3 – The same for everyone (Priority: P1)

As spec 008 User Story 3: every control reachable by keyboard with a visible focus ring and a 44-pixel target, each change announced once, including what to do next, and the drawing described in both release languages.

### Edge Cases

- Questions that differ only in $d$, such as $4x + 1 = 2x + 9$ and $3x + 1 = x + 9$, are different questions, for repeat avoidance, progress, and replay.
- One box on the right is written $x$, not $1x$, in the prompt, in My work, and when read aloud, and the help says "one box".
- Feedback names only the question's numbers and the answer, so a replay fills the same text from what it recorded (PR 65 review); the weight of each side appears only in the help and the explorer, which the service supplies.
- A lesson shows the answer to $ax + c = dx + b$ when a both-sides explorer shows that equation on its way to $x$ (the same $a − d$ and $b − c$, with $d$ and $c$ no greater than the explorer's), or when the lesson writes $ax + c = dx + b$ and then $x = (b − c) / (a − d)$ before another equation begins; the intermediate $(a − d)x + c = b$ and $(a − d)x = b − c$ of the same working do not end it. The explorer also shows the two-step $(a − d)x + c' = b − c + c'$ and the one-step $(a − d)x = b − c$ on its way, so it discloses those questions too.
- The service is unreachable: the explorer offers a retry, as the other explorers do.

## Requirements

### Functional Requirements

- **FR-001**: A question MAY carry a fourth number $d$, and only a both-sides question does, together with its third number $c$; the service MUST ignore a $d$ in the prompt of a fixed task of another form, as it ignores $c$ (spec 011 FR-001). The service MUST include $d$ in the question, its pool, and the check answer when present, and the learner app MUST record it with the question and use it to tell questions apart. Questions without it are unchanged.
- **FR-002**: The content contract MUST register the visual component `balance-both-sides-explorer` with integer attributes `a` (3–5), `c` (1–5), `d` (1–2), and `b` (3–20); the content check MUST reject values whose $a − d$ is not 2 or 3, or whose $b − c$ is not $a − d$ times a whole number from 1 to 5.
- **FR-003**: The service MUST supply every state of the both-sides explorer (boxes on each pan, loose weights on the left, weights on the right, weights in each group, weights not yet shared, whether one box and one group are kept, and whether $x$ is found) and MUST refuse other values. The learner app MUST draw only those states and MUST NOT offer sharing before the boxes on the right and the loose weights on the left are off.
- **FR-004**: The content contract MUST register the question form `both-sides` ($ax + c = dx + b$), a generator `both-sides@1` (parameters `factor` for $a − d$, `rightBoxes` for $d$, `addend`, `unknown`, `total`; $a − d$ ascending, then $d$, then $c$, then $x$), a validator `both-sides-answer@1` that accepts $(b − c) / (a − d)$ and emits one code in the precedence `both.correct`, `both.notShared` ($b − c$), `both.ignoredRight` ($(b − c) / a$), `both.addedBoxes` ($(b − c) / (a + d)$), `both.addedWeights` ($(b + c) / (a − d)$), `both.offByOne`, `both.generic`, and the representation `balance-both-sides` for help and explanation. The content check MUST refuse generator bounds that admit no equation, and a fixed $ax + c = dx + b$ without all four numbers or without a whole-number solution of at least 1, whatever its representations; the service refuses such a fixed task on load.
- **FR-005**: The skill `algebra.both-sides-equations` MUST have `algebra.two-step-equations` as its prerequisite and the one-rung ladder `algebra.both-sides.within-20` ($a − d$ from 2 to 3, $d$ from 1 to 2, $c$ from 1 to 5, $x$ from 1 to 5, $b$ at most 20); `algebra.linear-equations` gains it as a prerequisite in place of `algebra.two-step-equations`.
- **FR-006**: Every new learner-visible text MUST exist in both release languages, and the lesson's two translations MUST keep the same sections and directives.

## Success Criteria

- **SC-001**: A learner can solve $3x + 2 = x + 8$ on the explorer and practise $ax + c = dx + b$ with balance help, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-006 on desktop and iPad.

## Assumptions

- Whole-number solutions from 1 to 5 only, with more boxes on the left ($a − d$ from 2 to 3) and more weights on the right ($b > c$), so $x$ always ends on the left with something to share. Equations where $x$ ends on the right, or where $a − d = 1$ leaves nothing to share, are later work.
- The explorer offers only moves that keep the scale level; tipping the scale is spec 008's lesson.
- Self-checks stay addition only.
- The lesson is a draft and, with its practice, falls under the educator review that DL-044 leaves owed (extended to this change on 2026-11-29).

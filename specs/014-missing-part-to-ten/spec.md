# Feature Specification: The Missing Part That Makes Ten

**Feature Branch**: `claude/missing-part-to-ten`
**Created**: 2026-12-03
**Status**: Draft
**Sources**:
- [Revised build brief](../../docs/reviews/round-01/claude-fable/revised-build-brief.md):
  - §2, objective **O2**: state the missing part that makes ten, `a + ? = 10` with `a` from 0 to 10.
  - §4: the definition `numbers.number-bonds.missing-part` with the generator `missing-part-to-ten@1`.
  - §8: O2 belongs to milestone two.
- The [milestone one close-out](../../docs/reviews/2026-10-31-milestone-one-close-out.md) deferred O2 to milestone two.
- [Spec 002](../002-practice-flow/spec.md): practice and stepped help.
- [Spec 006](../006-self-checks/spec.md) and [spec 013](../013-equation-checks/spec.md): self-checks of any form.
- DL-044: milestone-two content ships before the educator review only when the owner extends it; the owner extended it to this feature on 2026-12-04.

A short specification by design: one topic, one change. The skill "Number bonds to ten" gets graded practice of its own, with the ten-frame as help, and a self-check.

## User Scenarios & Testing

### User Story 1 – Find the partner of a number (Priority: P1)

A learner who has read "Number bonds to ten" practises questions such as $7 + ? = 10$.

**Acceptance Scenarios**:

1. **Given** the skill "Number bonds to ten", **Then** it has practice of its own, with one rung, "What is missing to make 10?", and the lesson lists that practice.
2. **Given** $7 + ? = 10$, **Then** the prompt is written $7 + ? = 10$ and read aloud as "7 plus what makes 10?".
3. **Given** $7 + ? = 10$:
   - **When** the learner answers 3, **Then** the answer is correct, with the check $7 + 3 = 10$.
   - **When** the learner answers 10, 17, or 7, **Then** the feedback names the likely mistake: gave the whole ten, added instead of finding the part, or gave the part already there.
   - **When** the learner is one away, **Then** the feedback says "nearly".
   - **When** the learner gives any other wrong answer, **Then** the feedback gives a general hint that offers the ten-frame.
4. **Given** a question, **When** the learner asks for visual help, **Then** the ten-frame shows $a$ filled spaces, then the empty spaces filled one colour, then the partner named. Only the last step names the answer.

### User Story 2 – Check my understanding (Priority: P2)

**Acceptance Scenarios**:

1. **Given** the skill "Number bonds to ten", **When** the learner chooses "Check my understanding", **Then** a four-question self-check runs as spec 006 describes, and its summary writes each question as $7 + ? = 10$.

### User Story 3 – The same for everyone (Priority: P1)

As in spec 002:
- every control can be reached by keyboard, with a visible focus ring and a 44-pixel target;
- the ten-frame is described in both release languages, and its label never says how many spaces are empty;
- filled spaces stand out from the background by at least 3:1 in both themes, and the new counters differ from the part by a round mark as well as by colour, so the frame does not rely on colour alone.

### Edge Cases

- $0 + ? = 10$ has the answer 10, and $10 + ? = 10$ has the answer 0. Both are part of the objective. A full frame has nothing to fill, so its help has no filling step.
- The lesson practises two skills, and each now has a check, so each "Check my understanding" link on the lesson names its check.
- The lesson's table of pairs and its ten-frame explorer show every number bond. The lesson therefore shows the answer to every missing-part question, and a visit from a question passes through the lesson gate (spec 003).

## Requirements

### Functional Requirements

- **FR-001**: The content contract MUST register the following:
  - The question form `missing-part` ($a + ? = b$).
  - The generator `missing-part-to-ten@1`:
    - one parameter, `part`, within 0 to 10;
    - $b$ is always 10, and the parts are ordered ascending.
  - The validator `missing-part-answer@1`:
    - It accepts $b − a$.
    - It emits one code, in this precedence: `bond.correct`, `bond.total`, `bond.added`, `bond.part`, `bond.offByOne`, `bond.generic`.
  - The representation `ten-frame` for help and explanation.
- **FR-002**: The service MUST supply every help and explanation step. The learner app MUST only draw the frame it is given.
- **FR-003**: A lesson MUST be taken to show the answer to $a + ? = 10$ in either of these cases:
  - it has a ten-frame explorer;
  - it shows $a + (10 − a) = 10$ in either order, as an expression or as a worked visual.
- **FR-004**: The skill MUST have practice of its own, through the definition `numbers.number-bonds.missing-part`:
  - The definition has $a$ from 0 to 10, which gives 11 questions.
  - It is the skill's only rung.
  - The lesson lists it as practice.
- **FR-005**: The skill MUST have one self-check, `numbers.number-bonds.check`, of four questions.
- **FR-006**: Every new learner-visible text MUST exist in both release languages, and the lesson's two translations MUST keep the same sections and directives.

## Success Criteria

- **SC-001**: A learner can practise $a + ? = 10$ with ten-frame help, and take its self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover FR-001 to FR-006.

## Assumptions

- Fluency and speed are not measured, and neither is recall versus counting (brief §2).
- The practice and the check are drafts. The owner extended DL-044 to them on 2026-12-04, so they ship before the educator review, which is still owed and now also covers them.

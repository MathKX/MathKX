# Feature Specification: Self-Checks for Equations

**Feature Branch**: `claude/equation-checks`
**Created**: 2026-12-02
**Status**: Draft
**Sources**:
- [spec 006](../006-self-checks/spec.md): self-checks, their policy, and their summary (DL-028, DL-036, DL-023).
- Specs [009](../009-equations-practice/spec.md) to [012](../012-equations-both-sides/spec.md): the equation forms. Each said "Self-checks stay addition only" until the check screens could draw the other forms.
- DL-044: equation practice ships before the educator review, which stays owed. The owner extended it to these checks on 2026-12-02.

A short specification by design, covering one topic and one change. The check screens learn to draw every question form, so the three equation skills each get a self-check. Spec 006's policy, summary, and record are unchanged.

## User Scenarios & Testing

### User Story 1 – Check my understanding of equations (Priority: P1)

A learner who has practised one-step, two-step, or both-sides equations chooses "Check my understanding" and answers four equations on their own.

**Acceptance Scenarios**:

1. **Given** the skill "Equations with x on both sides", **When** the learner chooses "Check my understanding" on its practice page or lesson, **Then** the start screen names the check, its scope, and its four questions, and states spec 006's support policy.
2. **Given** a check question such as $3x + 5 = x + 11$, **Then** the prompt is written and read aloud as in practice, with one box on the right written $x$. Nothing else changes: no help, no feedback, and the one-way switch to supported practice.
3. **Given** the switch to supported practice, **Then** the question shows its balance help and explanation, as in practice.
4. **Given** a finished check, **Then** each question in the summary is written as in My work, with the learner's answer, the correct $x$, and the step-by-step explanation. This also holds for questions the run never reached.

### Edge Cases

- A question shown in the summary is matched to the service's answer and explanation by all its numbers, so content that later gives another equation shows "not available" rather than the wrong working (spec 006 research R11).
- Check questions avoid the equations that the lessons' explorers and worked examples disclose, so the lesson gate rarely interrupts an equation check.

## Requirements

### Functional Requirements

- **FR-001**: The check screens and the summary MUST draw and read each question in its own form, using the same texts as practice and My work. They MUST NOT assume addition.
- **FR-002**: The service's answer to a question MUST name its form along with all its numbers, so the summary can write a question the run never reached.
- **FR-003**: The content check MUST accept a self-check whose definitions ask any registered form. Its other rules are unchanged, and so is the service's check on load.
- **FR-004**: Each equation skill MUST have one self-check of four questions:
  - `algebra.one-step-equations`: two of $x + a = b$ and two of $ax = b$.
  - `algebra.two-step-equations`: four of $ax + c = b$.
  - `algebra.both-sides-equations`: four of $ax + c = dx + b$.
- **FR-005**: Each check's title and scope MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can take each equation check, switch to supported practice, and read the summary, by pointer or keyboard alone, in both languages.
- **SC-002**: Content, contract, component, and end-to-end tests cover FR-001 to FR-005.

## Assumptions

- The checks are drafts and fall under the educator review that DL-044 leaves owed (extended to them on 2026-12-02).
- The pilot addition check is unchanged.

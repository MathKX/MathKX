# Feature Specification: Growth factors

**Feature Branch**: `claude/topic-76`
**Created**: 2026-12-24
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; and 2026-12-23: yes, go on.
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places the topic in years 9 to 10; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-23, so this ships as a draft before the educator review.

One new skill, `numbers.growth-factors`, after a price raised or cut by a percent and dividing by 10 and 100, with one lesson, three exercise families, and one self-check.

## User Scenarios & Testing

### User Story 1 – One number to multiply by (Priority: P1)

A learner finds the number that takes a price straight to the new one when it goes up or down by a percent.

**Acceptance Scenarios**:

1. **Given** the lesson "Growth factors", **Then** it says what a growth factor is for; finds it for 25 % up, 15 % down, and 4 % up; says that it is greater than 1 for a rise and less than 1 for a fall; and names the usual slips.
2. **Given** a price that goes up by 25 %:
   - **When** the learner answers 1.25, with a comma or a point, **Then** the answer is correct.
   - **When** the learner answers 0.25 or 25, **Then** the feedback says that this is only the change.
   - **When** the learner answers 0.75, 125, or 12.5, **Then** the feedback says that this is the factor when the price goes the other way, that the new price in percent must be divided by 100, or that the decimal point is in the wrong place.
3. **Given** a price that goes up by 4 %, **When** the learner answers 1.4 or 1.004, **Then** the feedback says that 4 % is 4 hundredths.
4. **Given** a question, **When** the learner asks for help, **Then** the help says that the old price is 100 %; adds or subtracts the change, with a bar for each price; and divides by 100 only on its last step.

### Edge Cases

- The change is a whole number of percent from 1 to 99. 50 percent down is left out, since the change alone, 0.5, is then the answer.
- For 50 percent up, 0.5 is both the change alone and the factor of the opposite change. The feedback says the first.
- The families: from 10 percent up (90 questions), from 10 percent down (89), and below 10 percent, both ways (18).
- The codes are judged in order, by value: correct; part; direction; percent; place; point; and generic.

## Requirements

- **FR-001**: The content contract MUST register the question form `growth-factor`, with generator `growth-factor@1`, validator `growth-factor-answer@1`, and codes `growth.part`, `growth.direction`, `growth.percent`, `growth.place`, `growth.point`, and `growth.generic`. A correct answer gets `growth.correct`. The answer is a decimal. The generator takes `percent` (`a`) and `direction` (`b`), 1 up and 2 down.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`.
- **FR-003**: The representation `growth-bar` MUST show a bar for the old price, 100 percent; then one for the new price on the same scale, `after` percent; and on the last step only, the factor, `x`. The app MUST describe the bars in words.
- **FR-004**: A lesson MUST be taken to show the answer when one equality has the factor as a decimal and also the change added to or subtracted from the whole, or what that comes to in percent or over 100, or the factor times 100 and what that comes to; or when it has a visual of the same change, or of the last division or subtraction. This topic's visual MUST also count for that division, and for the decimal it gives as a fraction.
- **FR-005**: The visual component MUST be `growth-factor`, with `a` and `b`, stepping through one question. `numbers.growth-factors` MUST come after `numbers.markup`, `numbers.discount`, and `numbers.dividing-by-ten`, and have three rungs, the families above.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, component, content, and end-to-end tests cover the requirements.

## Assumptions

- Finding the new or the old price with a growth factor, finding the percent from a factor, several changes after one another, changes over 100 percent, and percents with decimals are left for later topics.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

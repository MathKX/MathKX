# Feature Specification: Adding Decimals

**Feature Branch**: `claude/topic-47`
**Created**: 2026-12-22
**Status**: Draft
**Sources**:
- The owner, 2026-12-18: go on with more topics, each in its own PR, reviewed by Codex and merged when green; after PR 143, "Ja, fortsett".
- [Mathematics curriculum MAT01-06](https://www.udir.no/lk20/mat01-06?lang=eng). This spec places adding decimals in years 5 to 7; it has not checked the aims for this, and no educator has judged it.
- DL-044: extended by the owner on 2026-12-22, so this ships as a draft before the educator review.

One new skill, `numbers.adding-decimals`, after `numbers.place-value`, with one lesson, three exercise families, and one self-check. It is the first topic with decimals, so an answer may now be a decimal.

## User Scenarios & Testing

### User Story 1 – A decimal plus a decimal (Priority: P1)

A learner adds two decimals by writing them in columns, the decimal point under the decimal point. 1.75 + 2.6 = 4.35.

**Acceptance Scenarios**:

1. **Given** the lesson "Adding decimals", **Then** it says what tenths and hundredths are, works a sum with different numbers of decimals, one that carries, and one above 1, and names the usual slips.
2. **Given** 0.7 + 0.5:
   - **When** the learner answers 1,2, 1.2, or 1.20, **Then** the answer is correct in either language.
   - **When** the learner answers 0.12, **Then** the feedback says that the digits after the point were added as a whole number.
   - **When** the learner answers 0.2, **Then** the feedback says that an exchange is missing.
   - **When** the learner answers 12, **Then** the feedback says that the point is in the wrong place.
3. **Given** 0.3 + 0.25:
   - **When** the learner answers 0.28, **Then** the feedback says that tenths and hundredths are mixed together.
4. **Given** a question, **When** the learner asks for help, **Then** the help writes the numbers in columns with the point under the point; then fills the empty place with a zero, or says that there is none; and only on its last step gives the sum, with what is carried.
5. **Given** an answer that is not a number, **Then** the learner is told how to write a decimal, and nothing is judged.

### Edge Cases

- Both numbers have one or two decimals, neither is whole, and the sum is below 10, so the columns are ones, tenths, and hundredths.
- The families: tenths and tenths (81 questions); tenths and hundredths, both below 1 (810); and hundredths and tenths, both above 1 (3240).
- A sum may be whole, as 0.4 + 0.6. The help then shows 1.0 and says that the zero can be left out; the learner may write 1.
- The codes are judged in order: correct; the digits after the points added as a whole number, when both numbers have as many decimals; the digits lined up from the right or added as whole numbers, when they have not; a missing exchange, one or both; the right digits with the point one or two places off; and generic. A slip is recognised by its value.
- An answer has at most twelve digits before its decimal mark and six after it; more than that is guidance, not a wrong answer. A thousands separator is not read.
- 0.3 + 0.25 and 0.25 + 0.3 are the same question in practice.

## Requirements

- **FR-001**: The content contract MUST register the question form `decimal-sum`, $a + b$, with generator `decimal-sum@1`, validator `decimal-sum-answer@1`, and codes `decsum.wholes`, `decsum.lined`, `decsum.carry`, `decsum.point`, and `decsum.generic`. A correct answer gets `decsum.correct`. Every number in a definition is a whole number of hundredths, so nothing is ever rounded. The generator takes `first` and `second`, and `firstPlaces` and `secondPlaces`, how many decimals each has; it enumerates by the first number, then the second, and refuses more than 4500 questions.
- **FR-002**: The questions MUST be those the edge cases allow. A fixed question and a lesson's visual both give `a` and `b`; a fixed answer is text with a point, such as "0.55".
- **FR-003**: The service MUST read an answer of the kind `decimal`: a whole number, or one with a point or a comma before its decimals, whatever the language. It MUST keep the learner's decimals, so 1,20 is stored and repeated as 1.20, and compare exactly. The answer field MUST ask a phone for its decimal keyboard and say how a decimal is written.
- **FR-004**: The representation `decimal-columns` MUST give the digits of both numbers, `first` and `second`, by column, an empty place as null; then the same with the zero filled in; then, on the last step only, what is `carried`, the `sum`, the answer `x`, and `shorter`, without its zeros at the end, when that differs. The columns MUST be a table that names each column and row to a screen reader. The service MUST supply every digit; the learner app MUST only write them.
- **FR-005**: The visual component MUST be `decimal-sum`, with `a` and `b`, stepping through one question.
- **FR-006**: A lesson MUST be taken to show the answer when it has a visual of the same two numbers in either order, or writes their sum, in either order and with either decimal mark, with any number equal to it. Brackets change nothing.
- **FR-007**: `numbers.adding-decimals` MUST come after `numbers.place-value` and have three rungs, the families above.
- **FR-008**: Every new learner-visible text MUST exist in both release languages. The service writes decimals with a point, and the learner app MUST show a comma in Norwegian, in practice, help, the self-check, and the learner's record. Several decimal answers in a row are separated by semicolons. What the learner typed is quoted as it was typed.

## Success Criteria

- **SC-001**: A learner can practise all three families with help, and take the self-check, by pointer or keyboard alone, in both languages.
- **SC-002**: Domain, contract, storage, component, content, and end-to-end tests cover FR-001 to FR-008.

## Assumptions

- Whole numbers plus decimals, thousandths, sums of 10 or more, and subtracting, multiplying, and dividing decimals are left for later topics.
- The skill has no prerequisite in column addition, because no such skill exists; the help shows the exchange itself.
- The lesson, its practice, and its check are drafts, and the educator review is still owed.

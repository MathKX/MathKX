# Feature Specification: The front page with many lessons

**Feature Branch**: `claude/front-page`
**Created**: 2026-12-25
**Status**: Draft
**Sources**:
- The owner, 2026-12-25: asked what the front page looks like with 90 topics, and then said to build the new one and show pictures before it is merged.
- [Design principles](../../docs/design/design-principles.md) and [product principles](../../docs/product-principles.md).
- Amends [spec 002's learner app contract](../002-practice-flow/contracts/learner-app.md) (`/`) and [its API contract](../002-practice-flow/contracts/api.md) (`GET /api/lessons`).

The front page was one flat list of 105 cards in the order of the lessons' IDs. It becomes a short introduction, the way back for a returning learner, a search, and the lessons under ten areas in learning order.

## User Scenarios & Testing

### User Story 1 – Find a lesson (Priority: P1)

1. **Given** a new learner, **When** they open MathKX, **Then** the page says in one line what it is for, and shows the areas from whole numbers to statistics and probability.
2. **Given** a wide screen (iPad landscape and up), **Then** the areas stand open. **Given** a narrower one, **Then** they are closed until the learner opens them, and all ten fit in about two screens on a phone.
3. **Given** an area, **Then** its lessons come from the basic to the more advanced, and none comes before a lesson in the same area that it builds on.
4. **When** the learner types in the search, **Then** the lessons whose title or area has every word are shown under their areas, closed areas included, and the number found is said aloud. An area can be closed in the search too, which changes nothing outside it. When none is found, the page says what to do.
5. **When** the learner comes back from a lesson, **Then** the search and the open areas are as they left them. A reload, another learner, or clearing "My work" starts afresh.

### User Story 2 – Go on where I left off (Priority: P2)

1. **Given** practice that is not finished, **Then** the page leads back to it, named by its lesson.
2. **Given** no such practice, **Then** the page leads to the lesson of the latest question or view.
3. **Given** a lesson the learner has answered a question from, **Then** it is marked "Practised"; one only opened is marked "Opened". A mark never says how well it went.

### Edge Cases

- Most lessons are drafts: the page says so once, and a row says its status only when it is another. The lesson's own page now says its status, which it did not before.
- When the lessons cannot be loaded, the page says so and offers to try again. Before, it was empty.

## Requirements

- **FR-001**: `content/lesson-areas.json` MUST list the areas in the order shown, each with a name in both languages and its lessons in learning order. Areas MUST NOT carry a grade level or a curriculum: skills and their prerequisites stay as they are.
- **FR-002**: The content check MUST refuse a lesson in no area or in two, an unknown lesson, and a lesson before one of the same area that teaches a skill it builds on, directly or through others. The service MUST refuse to start when the areas do not hold every lesson exactly once.
- **FR-003**: `GET /api/lessons` MUST give the lessons in the areas' order and each area's own, each with `area` (`id`, `name`).
- **FR-004**: Each area MUST be a level 2 heading with a button that says whether it is open. Every row and button MUST be at least 44 pixels high, and everything MUST work by pointer, touch, and keyboard.
- **FR-005**: The marks and the way back MUST come only from the record the app already has. The search MUST stay in the browser.
- **FR-006**: Every new learner-visible text MUST exist in both release languages.

## Success Criteria

- **SC-001**: Content, contract, component, and end-to-end tests cover the requirements.

## Assumptions

- The search looks for the words as written in the shown language. It knows no synonyms ("addisjon" does not find "Pluss og minus") and forgives no spelling mistakes.
- An unfinished self-check is still found in "My work", not on the front page.
- No educator has judged the areas or the order in them. The order follows the skills' prerequisites where they decide it, and is a judgement otherwise.

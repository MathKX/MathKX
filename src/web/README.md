# MathKX learner app

React 19 and TypeScript with Designsystemet components and Tailwind for layout (ADR 0007), built by Vite. It renders what the practice service returns and computes nothing mathematical itself: questions, feedback, the help and explanation steps, lesson visuals, and whether a lesson shows a question's answer all come from `src/backend`. Lessons are parsed with the content validator's remark stack and rendered as React elements (specs/003); to preview a lesson edit, see "Previewing a lesson" in `CONTRIBUTING.md`.

## Scripts

| Command | What it does |
| --- | --- |
| `npm ci` | Install the pinned dependencies |
| `npm run dev` | Vite dev server on port 5173, proxying `/api` to the service on port 5080 (`MATHKX_API_URL` overrides) |
| `npm run typecheck` | `tsc --noEmit` |
| `npm test` | vitest: dictionaries, translate, storage, outcome derivation, exercise shell, ladder, record page, status rendering, lesson rendering, the lesson gate and detour, visuals, and agreement with the validator's parser and grammar (needs `npm ci` at the repository root) |
| `npm run build` | Production build to `dist/`; the service copies it into `wwwroot/` at build time and serves it |
| `npm run e2e` | Playwright end-to-end checks against the built app served by the service: build this app, then `dotnet build ../backend/MathKX.Api` (which copies `dist/` into `wwwroot/`), then run them. Set `ConnectionStrings__Profiles` to a PostgreSQL database to run them with profiles on, as CI does; without it, `e2e/profiles.spec.ts` is skipped. That file reads email codes from the service's `.dev-mail/` folder (at a service of your own, at `MATHKX_E2E_URL`, name that folder in `MATHKX_E2E_MAIL`, or the file is skipped), and starts 16 of the 20 setups that one address may start in an hour, so restart a service of your own between runs |

Run the service first: `dotnet run --project ../backend/MathKX.Api`.

## Layout

```text
src/
  i18n/        nb.ts and en.ts (identical key sets, enforced by tests), translate(), codes.json shared with the backend tests
  api/         typed client for the service; newSeed() picks seeds (selection, not generation)
  state/       storage (versioned localStorage with memory fallback), observations (deliveries and events),
               outcomes (DL-029 derivation), store (the session reducer)
  components/  ExerciseShell, StepPanel, Feedback, LadderControls, LanguageSwitch, LessonGate, ReturnBanner,
               math/ (MathExpr, Counters, MakeTen, TenFrame, TenFrameExplorer, StepVisual)
  lesson/      the lesson chunk, loaded lazily: parse.ts (remark), notation.ts and MathNotation.tsx (MathML), render.tsx,
               LessonView.tsx (the chunk entry), sections.ts, PracticeEntry.tsx, Placeholder.tsx, contribute.ts
  pages/       LessonListPage, LessonPage (the gate, recording, the way back), PracticePage, RecordPage
  styles/      index.css: the one entry point for Designsystemet + Tailwind; theme.css: the MathKX theme tokens
tests/         vitest (jsdom) with a deterministic fake service in fakeApi.ts
e2e/           Playwright
```

## Rules the tests enforce

- Every learner-visible string comes from `src/i18n/nb.ts` and `en.ts`, which must have identical keys; `translate()` throws on a missing key in development and tests. Feedback texts, step texts, status wordings, and outcome labels are content: change them through review, not casually.
- No accessible name, text, or live region states a total before a revealing step; the math components render only the state the service delivered.
- The record is counts of outcomes per delivery; never a percentage, score, streak, or mastery word.

## Adding a math component

Put it under `src/components/math/`, give it the instance operands and the step `visual` state as props, label every group and counter through `translate()`, and keep any animation behind `prefers-reduced-motion` with a static or stepped equivalent. Register nothing: the representation's name comes from the content registries through the service, and `StepPanel` maps the name to the component.

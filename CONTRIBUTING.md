# Contributing to MathKX

Thank you for your interest in MathKX. The project is in its foundation stage, so the most useful contributions right now are careful ones: content that follows the documented format, documentation fixes, and small, well-tested pieces of the first implementation slice.

Before contributing, read [AGENTS.md](AGENTS.md). It lists the documents that define the project's direction and the durable rules every change must respect. Content contributions must also follow [content/AGENTS.md](content/AGENTS.md).

## Two ways to contribute

### Content

Skills and exercise definitions live under [`content/`](content/) as JSON validated against the schemas in [`schemas/`](schemas/). Curriculum mappings and a Markdown-based lesson workflow are planned; see the [learning experience](docs/design/learning-experience.md). You do not need to know the application code to improve explanations or propose content.

1. Read [content/README.md](content/README.md), the [exercise capability model](docs/architecture/exercise-capability-model.md), and the [exercise format](docs/architecture/exercise-format.md).
2. Add or change JSON files under `content/`. Use stable, language-neutral IDs. Keep examples small.
3. Run the validation locally (see below). It checks schema validity, unique skill IDs and exercise ID/version pairs, that every referenced skill exists, and that the skill prerequisite graph has no cycles.
4. Open a pull request. The same validation runs in CI and must pass before review.

The current `0.1` schema is exploratory. If a change you need does not fit it, open an issue describing the exercise rather than adding fields ad hoc; the capability model explains why.

Released learning content must support Norwegian and English, including hints and accessible descriptions. Flag translations affected by a content change. Lesson formatting and translation tooling remain open; until those formats exist, suggest wording, examples, translations, or diagrams in an issue or documentation pull request. Shared mathematical skills must not be duplicated by language, grade, or curriculum.

### Code and documentation

Production application code has not been introduced. Repository tooling and design prototypes serve different purposes. Application work will follow the boundaries in [docs/architecture/architecture.md](docs/architecture/architecture.md): mathematical logic in deterministic, tested domain code; presentation separate from domain rules. Durable architectural choices are recorded as short ADRs in [`docs/architecture/decisions/`](docs/architecture/decisions/); tentative designs belong in [`docs/architecture/proposals/`](docs/architecture/proposals/).

Documentation fixes are welcome at any time. If a change alters terminology, a schema, or a contributor workflow, update the corresponding document in the same pull request.

## Running validation locally

Validation is a small Node script with no build step.

```bash
npm ci
```

```bash
npm run validate
```

The script validates every JSON file under `content/` against the schema it declares in `$schema`, then checks identities, skill references, and the prerequisite graph. It reports collected content errors with file paths and exits with code 1. Unexpected tooling errors exit with code 2.

When changing the validator, also run:

```bash
npm test
```

The tests invoke the CLI against isolated fixtures, including conflicting exercise identities, invalid document shapes, and prerequisite errors. Both tests and content validation run in CI.

## Previewing a lesson

You can see a lesson change in the real app before opening a pull request. You need the .NET 10 SDK and Node.js 22.

```bash
npm ci
```

```bash
dotnet run --project src/backend/MathKX.Api
```

In a second terminal:

```bash
cd src/web && npm ci && npm run dev
```

Open the address the dev server prints and go to `/lessons/<lesson-id>`, for example `/lessons/number-bonds-to-ten`. The service reads `content/` once when it starts, so after you edit a lesson file, stop the service (Ctrl+C), start it again, and reload the page. Run `npm run validate` before you open a pull request; it reports any directive, notation, or translation pairing problem with the file and line.

Every lesson also has "Edit this lesson" and "Suggest an improvement" links at the bottom, which open its source file on GitHub or a prepared issue that names only the lesson, its version, the language, and the section.

## Running the application and its tests

The first practice loop lives in two application roots. The backend needs the .NET 10 SDK; the learner app needs Node.js 22.

```bash
dotnet test src/backend/MathKX.slnx
```

```bash
cd src/web && npm ci && npm test && npm run build
```

To run the app, start the service with `dotnet run --project src/backend/MathKX.Api` and the learner app with `npm run dev` in `src/web`; the dev server proxies `/api` to the service. The end-to-end checks (`npm run e2e` in `src/web`) need a built app and service; see `src/web/README.md`. All three suites and the content checks run in CI on every pull request.

### Profiles and PostgreSQL

The profile tests (`MathKX.Profiles.Tests`, and the profile tests in `MathKX.Api.Tests`) run against real PostgreSQL 17 in a container (ADR 0008), so `dotnet test` needs Docker, or a Docker-compatible engine such as Podman. Without one, those tests fail with a message saying so; the domain and guest tests still run.

To run the service with profiles, start one local database, bound to this machine only:

```bash
docker run --name mathkx-pg -e POSTGRES_PASSWORD=dev -p 127.0.0.1:5432:5432 -d postgres:17
```

Then give the service its connection string as a user secret, so it is never in the repository:

```bash
dotnet user-secrets --project src/backend/MathKX.Api set "ConnectionStrings:Profiles" "Host=localhost;Database=mathkx;Username=postgres;Password=dev"
```

The service applies its migrations at start. Without the secret, profiles are off and the service is the guest service. In Development, messages such as email codes are written to `src/backend/MathKX.Api/.dev-mail/` instead of being sent; outside Development, profiles have no email without the `Mail:Scaleway` settings (see the profiles quickstart). The tests never use this database: the guest tests run with profiles off whatever the secret says, and the profile tests use their own container. To change the model, add a migration with `dotnet ef migrations add <Name> --project src/backend/MathKX.Profiles --output-dir Storage/Migrations`; a test fails if the model and the migrations differ.

## Pull requests

- Keep each pull request to one coherent change.
- Describe what the change does and which document or decision it follows.
- Content changes should state which skill or scenario they serve.
- Expect review from a mathematical, pedagogical, localization, or accessibility perspective as appropriate.

## Specifications

Features are specified before they are built, with GitHub Spec Kit, under [`specs/`](specs/). The [constitution](.specify/memory/constitution.md) governs every specification, and [specs/README.md](specs/README.md) lists the order of features and how to resume a checked-in specification on a fresh checkout.

## Conduct

This project follows the [Contributor Covenant](CODE_OF_CONDUCT.md).

## Licensing

Code and documentation (including `tools/`, `schemas/`, prototype source, and `docs/`) are licensed under the MIT License, see [LICENSE](LICENSE). Learning content under `content/` is licensed under Creative Commons Attribution-ShareAlike 4.0 International, see [content/LICENSE](content/LICENSE). The decision is recorded in [ADR 0010](docs/architecture/decisions/0010-license-code-and-content.md). By contributing, you agree that your code and documentation contributions are licensed under MIT and your content contributions under CC BY-SA 4.0, and that you have the right to contribute them. Third-party material needs a compatible licence and attribution.

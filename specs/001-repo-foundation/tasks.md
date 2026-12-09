---

description: "Task list for 001-repo-foundation"
---

# Tasks: Repository Foundation

**Input**: Design documents from `/specs/001-repo-foundation/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [quickstart.md](./quickstart.md)

**Tests**: Test tasks are included because the specification requires them as deliverables, not as
an optional practice — FR-019 and FR-021 make the architecture tests a functional requirement, and
constitution Principle VII makes a green suite a merge gate. There are no integration tests in this
feature (clarification 2); health endpoints are verified in-process, so no task needs a container
runtime.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependency on an incomplete task)
- **[Story]**: The user story the task serves (US1–US8)
- Every task names the exact file it touches

## Ordering note

Tasks follow the requested order — solution skeleton and `Directory.*.props` first, CI second, docs
third — which also matches the specification's priorities (US1–US3 are P1, US4–US6 P2, US7–US8 P3).

---

## Phase 1: Setup (Repository Skeleton)

**Purpose**: The files every project and every check depends on. Nothing compiles until these exist.

- [X] T001 Create `.gitattributes` at repository root with `* text=auto` plus explicit `eol=lf` for `.sh`, `.yml`, `.json`, `.md` and `eol=crlf` for `.ps1`, so formatting checks never fail on a contributor's platform (FR-038)
- [X] T002 Create `.gitignore` at repository root covering .NET build output (`bin/`, `obj/`), IDE folders, `.venv/`, `site/`, and `deploy/.env` (FR-009 requires `.env` to be untracked)
- [X] T003 Create `.editorconfig` at repository root with C# formatting and naming rules, severity set so `dotnet format --verify-no-changes` fails on violations (FR-038)
- [X] T004 Create `global.json` at repository root pinning the .NET 10 SDK with `"rollForward": "latestFeature"`
- [X] T005 Create `Directory.Build.props` at repository root setting `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true`, `AnalysisLevel=latest-recommended`, `LangVersion=latest`, `ContinuousIntegrationBuild` for deterministic CI builds (FR-004)
- [X] T006 Create `Directory.Packages.props` at repository root with `ManagePackageVersionsCentrally=true` and an empty `ItemGroup` for `PackageVersion` entries (FR-005)
- [X] T007 Create the solution file `Stepwise.slnx` at repository root

**Checkpoint**: `dotnet build` succeeds on an empty solution; `git status` is clean.

---

## Phase 2: Foundational (Project Shells)

**Purpose**: Every project in the tree, empty. Blocks all user stories — US1 needs the hosts, US3
needs the modules, US6 needs something to stamp a version into.

**⚠️ CRITICAL**: No user story work begins until this phase is complete.

- [X] T008 [P] Create the three ASP.NET Core host projects `src/Identity/Stepwise.Identity`, `src/Platform/Stepwise.Platform.Api`, `src/Portal/Stepwise.Portal.Bff` with the default minimal template and no endpoints yet (FR-002)
- [X] T009 [P] Create the nine module class library projects under `src/Platform/Modules/` — `Stepwise.Modules.{Tenants,Users,Authorization}.{Contracts,Core,Infrastructure}` — each empty, in the folder layout given in plan.md (FR-003)
- [X] T010 [P] Create the class library `src/BuildingBlocks/Stepwise.BuildingBlocks.Observability` (FR-006)
- [X] T011 [P] Create the test projects `tests/Stepwise.UnitTests` and `tests/Stepwise.ArchitectureTests` referencing xUnit
- [X] T012 Pin every package version in `Directory.Packages.props` and record the xUnit major version chosen, resolving the open question in research.md §10; no `.csproj` may carry a `Version` attribute (FR-005)
- [X] T013 Add all fifteen projects to `Stepwise.slnx`, set the intended project references (hosts reference module `Infrastructure`; `Infrastructure` references `Core`; `Core` references `Contracts`), and confirm `dotnet build` is green with zero warnings

**Checkpoint**: Fifteen projects build clean. The reference graph the architecture tests will police exists.

---

## Phase 3: User Story 1 - Learner runs the project locally (Priority: P1) 🎯 MVP

**Goal**: A learner clones, runs one Compose command, builds, tests, and sees all three hosts answer
health checks and write structured logs into the log viewer.

**Independent Test**: On a machine with only the documented prerequisites, follow
[quickstart.md](./quickstart.md) "Run it locally" end to end — build green, tests green, three hosts
healthy, startup logs visible in Seq, `down -v` wipes data.

- [X] T014 [US1] Implement `AddStepwiseObservability`/`MapStepwiseHealthChecks` extension methods in `src/BuildingBlocks/Stepwise.BuildingBlocks.Observability/ObservabilityExtensions.cs` wiring Serilog (compact JSON console sink plus Seq sink when a Seq URL is configured) and registering liveness and readiness health checks on separate tags (FR-046, FR-047). Add a comment stating the liveness/readiness distinction and that Phase 1 adds dependency checks to readiness only. Add **no** OpenTelemetry packages (clarification 1)
- [X] T015 [P] [US1] Call the observability extensions and map `/health/live` and `/health/ready` in `src/Identity/Stepwise.Identity/Program.cs`
- [X] T016 [P] [US1] Call the observability extensions and map `/health/live` and `/health/ready` in `src/Platform/Stepwise.Platform.Api/Program.cs`
- [X] T017 [P] [US1] Call the observability extensions and map `/health/live` and `/health/ready` in `src/Portal/Stepwise.Portal.Bff/Program.cs`
- [X] T018 [US1] Create `deploy/docker-compose.yml` with `postgres:17` (named volume, healthcheck), `datalust/seq`, and `pgadmin` behind the `tools` profile, reading all ports and passwords from environment variables (FR-007, FR-008)
- [X] T019 [P] [US1] Create `deploy/.env.example` documenting every variable and its default, and confirm `deploy/.env` is ignored by `.gitignore` (FR-009)
- [X] T020 [P] [US1] Create `deploy/README.md` explaining what each service is for and the difference between `down` and `down -v`
- [X] T021 [US1] Add health endpoint tests in `tests/Stepwise.UnitTests/HealthEndpointTests.cs` using `WebApplicationFactory` for all three hosts, asserting 200 from `/health/live` and `/health/ready` — in-process, no container (FR-002, FR-047)
- [X] T022 [P] [US1] Add a structured-logging assertion in `tests/Stepwise.UnitTests/StructuredLoggingTests.cs` proving startup emits an event with machine-readable fields rather than a formatted string (FR-046)
- [X] T023 [US1] Write the "Run it locally" section of `README.md` from [quickstart.md](./quickstart.md), listing every prerequisite, and capture the **verbatim** Docker-not-running error text on at least one platform (FR-010, FR-011)

**Checkpoint**: US1 is complete and demonstrable on its own, with no CI and no docs site.

---

## Phase 4: User Story 2 - Every pull request is verified automatically (Priority: P1)

**Goal**: A pull request that fails build, tests, formatting, security analysis or dependency review
cannot be merged, and the rules live in the repository.

**Independent Test**: Push a branch with a failing test and confirm the pipeline blocks it; confirm
no job reads a secret, so a fork pull request runs identically.

> **Cross-story note**: the `docs` job (T041) and the `pr-title` check (T043) belong to US4 and US5.
> `ci.yml` here is written without them, and T064 reconciles the required-check list once every
> workflow exists — matching research.md §6, which warns that required check names must be copied
> from a real run.

- [X] T024 [US2] Create `.github/workflows/ci.yml` with a `build-test` job on `ubuntu-latest`: restore, build, `dotnet format --verify-no-changes`, `dotnet test` with TRX output uploaded as an artifact. Pin every third-party action to a full commit SHA and declare least-privilege `permissions:` (FR-012, FR-013)
- [X] T025 [US2] Add a `dependency-review` job to `.github/workflows/ci.yml`, running on `pull_request` only, failing on newly introduced vulnerabilities of moderate severity or above (FR-012)
- [X] T026 [P] [US2] Create `.github/workflows/codeql.yml` running C# analysis on pull requests, pushes to `main`, and a weekly schedule, with SHA-pinned actions and least-privilege `permissions:` (FR-012)
- [X] T027 [US2] Create `.github/rulesets/main.json` requiring pull requests, required status checks, squash-only merges, linear history, no force-push and no deletion, with **`required_approving_review_count: 0`** and a comment naming the condition that reverses it — a second person gaining merge rights (FR-017, FR-018)
- [X] T028 [US2] Create `scripts/apply-ruleset.ps1` (PowerShell 7, cross-platform) that creates or updates the ruleset from `.github/rulesets/main.json` via `gh api`, is idempotent, and fails with a clear message when `gh` is unauthenticated (FR-017)
- [X] T029 [US2] Audit every workflow file for secret usage and confirm no required check reads a secret, so fork pull requests run the full set; record the audit result as a comment in `.github/workflows/ci.yml` (FR-014)
- [X] T030 [US2] Verify that no job can report success without doing its work: confirm `dotnet test` fails on zero discovered tests and that no job uses `continue-on-error` or a conditional skip on the mergeable path (FR-016)

**Checkpoint**: Pull requests are gated by build, tests, formatting, CodeQL and dependency review.

---

## Phase 5: User Story 3 - Module boundaries are enforced from day one (Priority: P1)

**Goal**: A module referencing another module's internals fails the build with a message naming both.

**Independent Test**: Add a reference from `Stepwise.Modules.Users.Core` to
`Stepwise.Modules.Tenants.Core`, run `dotnet test`, see it fail naming both modules, then remove it.

- [X] T031 [US3] Implement the project-reference graph test in `tests/Stepwise.ArchitectureTests/ProjectReferenceRules.cs`: parse every `.csproj` under `src/`, assert a module references another module only through a `*.Contracts` project, that `Core` never references `Infrastructure`, and that only the three hosts reference module `Infrastructure` projects (FR-019). This catches an unused `ProjectReference`, which a metadata-based tool cannot see — see research.md §1
- [X] T032 [US3] Implement the type-level rules in `tests/Stepwise.ArchitectureTests/TypeDependencyRules.cs` using NetArchTest.Rules over the module namespaces (FR-019). If the package does not yet support .NET 10 (research.md §1), record the gap in chapter 00 rather than silently dropping the test
- [X] T033 [US3] Make the failure messages name the referencing module, the referenced module, and the forbidden reference, and assert the message content in `tests/Stepwise.ArchitectureTests/FailureMessageTests.cs` so the requirement itself is tested, not just the rule (FR-020)
- [X] T034 [US3] Verify by deliberate violation: add a forbidden reference, confirm `dotnet test` fails locally with the expected message, revert, and confirm green (FR-021)


**Carried forward to chapter 00 (T067)** — recorded here so it is not lost:
- The type-level rules (T032) run against module assemblies that currently contain **zero types**, so they pass without inspecting anything. `TypeDependencyRulesTests.Module_assemblies_load` asserts that type count is 0; it will fail — deliberately — in the phase that adds the first module type, which is the reminder to re-read the rules then. NetArchTest.Rules 1.3.2 itself is .NET 10 compatible (research.md §1 debt resolved), so there is no package gap to report.
- The T034 demonstration was run on 2026-12-08: a `ProjectReference` from `Stepwise.Modules.Users.Core` to `Stepwise.Modules.Tenants.Core` made `dotnet test` fail with
  `[modules-talk-through-contracts] Module 'Users' must not reference module 'Tenants' through 'Stepwise.Modules.Tenants.Core'. ... A module may reference another module only through its Contracts project ('Stepwise.Modules.Tenants.Contracts').`
  The reference was reverted and the suite is green again (19 architecture tests, 8 unit tests).

**Checkpoint**: All three P1 stories are done. The repository is usable and defended.

---

## Phase 6: User Story 4 - Public documentation site (Priority: P2)

**Goal**: A published site with the home page, chapter 00, the ADR index and the glossary, rebuilt on
every merge to `main`.

**Independent Test**: Merge a documentation change and confirm the published site reflects it with no
manual step; break an internal link and confirm the pull request fails.

- [X] T035 [US4] Create `mkdocs.yml` at repository root with `docs_dir: docs`, Material theme, navigation, search, code copy, Mermaid via `pymdownx.superfences`, edit links, and `strict: true` (FR-024)
- [X] T036 [P] [US4] Create `docs/requirements.txt` with pinned versions of `mkdocs-material` and every plugin
- [X] T037 [P] [US4] Write `docs/index.md`: what the guide is, who it is for, and the explicit statements that the project is clean-room and educational, that Duende IdentityServer requires a licence for commercial use with OpenIddict as the fully-open alternative, and that Seq is free for development use but not open source with Grafana Loki as the fully-open alternative (FR-025, research.md §9)
- [X] T038 [P] [US4] Create `docs/guide/00-how-this-guide-works.md` with the section skeleton required by FR-031 — repository layout and why, the Spec Kit workflow, each CI check and what it protects against, branching and versioning, how to read ADRs — to be completed in T067
- [X] T039 [P] [US4] Create `docs/CONTEXT.md` seeded with the structural terms (deployable, module, contracts, building block, required check, architecture decision record, chapter, phase) and the platform terms (tenant, tenant catalog, identity gateway, portal, backend-for-frontend, row-level security), marking every platform term **provisional** per FR-029 (FR-028)
- [X] T040 [P] [US4] Create `docs/roadmap.md` summarising the twelve phases and linking ahead
- [X] T041 [US4] Add a `docs` job to `.github/workflows/ci.yml` that installs `docs/requirements.txt` and runs `mkdocs build --strict`, so a broken internal link blocks the pull request (FR-024). Verify `--strict` catches intra-page anchor links; add a link-check plugin only if it does not (research.md §8)
- [X] T042 [US4] Create `.github/workflows/docs.yml` building the site on push to `main` and deploying to GitHub Pages via `actions/deploy-pages`, with `pages: write` and `id-token: write` permissions and SHA-pinned actions (FR-022)


**Implementation notes**
- `mkdocs build --strict` alone does **not** catch broken anchor links (probed: both same-page and cross-page anchors built clean). The gap is closed by MkDocs 1.6's own `validation:` block in `mkdocs.yml` with `anchors: warn`, not by a third-party plugin — re-probed and confirmed failing. research.md §8's verification debt is resolved.
- The `docs` check was added to the required list in `.github/rulesets/main.json` (FR-024). `docs.yml`, the publish workflow, is deliberately **not** required: it runs only on push to `main`, so it never reports on a pull request, and a required check that never reports blocks every merge. T064 still reconciles the list against real check names.
- `mkdocs-material` 9.8.2 announces end of life on 2027-05-05 (successor: Zensical, which reads an existing `mkdocs.yml`). Recorded in `docs/requirements.txt`; no action taken.

**Checkpoint**: The site builds locally, blocks bad links in CI, and publishes on merge.

---

## Phase 7: User Story 5 - Consistent contribution conventions (Priority: P2)

**Goal**: A contributor knows how to name a branch, title a pull request and describe a change, and
the title convention is enforced.

**Independent Test**: Open a pull request titled `updated stuff` and confirm the check fails; confirm
the template and the automatic reviewer request appear.

- [X] T043 [P] [US5] Create `.github/workflows/pr-title.yml` enforcing Conventional Commits on the pull request title using a SHA-pinned `amannn/action-semantic-pull-request`, with least-privilege `permissions:` (FR-032)
- [X] T044 [P] [US5] Create `.github/pull_request_template.md` asking for the linked spec or feature, what changed, how it was tested, docs updated (yes/no) and glossary updated (yes/no) (FR-033)
- [X] T045 [P] [US5] Create `.github/ISSUE_TEMPLATE/bug.yml`, `feature.yml` (directing the author to the Spec Kit workflow) and `docs.yml` (FR-034)
- [X] T046 [P] [US5] Create `.github/CODEOWNERS` assigning the maintainer to all paths so review is requested automatically — a request to look, not a merge gate (FR-035)
- [X] T047 [US5] Write `CONTRIBUTING.md` covering branch naming, commit and title conventions, the Spec Kit workflow, and how pull requests are reviewed and merged under the single-maintainer arrangement, stating plainly that outside pull requests are reviewed by practice rather than by rule (FR-037, FR-018)
- [X] T048 [P] [US5] Write `SECURITY.md` with a private vulnerability reporting route
- [X] T049 [US5] Add the `pr-title` check to the required list in `.github/rulesets/main.json` (FR-032, FR-013)


**Implementation notes**
- **Action SHA pinning is now done, repository-wide.** T024, T026 and T042 all asked for it and were completed with mutable tags plus a flagged gap, because `gh` was unavailable. The SHAs were resolved on 2026-12-08 through GitHub's unauthenticated public API instead, and all 17 `uses:` references across `ci.yml`, `codeql.yml`, `docs.yml` and `pr-title.yml` now carry a 40-character SHA with the tag kept as a trailing comment. The ACTION PINNING warnings in `ci.yml` and `docs.yml` were rewritten to describe what is true rather than what was owed.
- `scripts/pin-actions.ps1` deliberately leaves an already-pinned line alone, so it pins new additions but does not refresh existing ones. Refreshing is Dependabot's job (T059): the `github-actions` ecosystem understands the `@sha # tag` form and rewrites both halves.
- `pr-title.yml` uses `pull_request`, not `pull_request_target`. The action only reads the title from the event payload, so it needs none of the elevated context `pull_request_target` grants — and that trigger runs base-branch workflow code against a fork's pull request with a writable token.
- An extra `.github/ISSUE_TEMPLATE/config.yml` was added beyond T045: it disables blank issues and routes security reports to the private advisory form rather than to a public issue.
- **Open contradiction, owned by T061**: the root `LICENSE` is GPL-3.0, while `docs/index.md` (T037), `CONTRIBUTING.md` (T047) and the plan all state MIT. Nothing is published yet, but the site makes a licence claim the repository does not currently honour. T061 replaces the file.

**Checkpoint**: Conventions are documented and the title rule is enforced.

---

## Phase 8: User Story 6 - Versioning derived from git (Priority: P2)

**Goal**: Every build carries a git-derived semantic version; no version literal is maintained by hand.

**Independent Test**: Build from a branch and from a tagged `main` commit and confirm the versions
differ as documented; confirm a tag off `main` yields no release version.

- [X] T050 [US6] Create `GitVersion.yml` at repository root configured for GitHubFlow/mainline mode (FR-039)
- [X] T051 [US6] Add a SHA-pinned `gittools/actions` step to the `build-test` job in `.github/workflows/ci.yml` that computes the version, passes it to the build, and writes it to the job summary (FR-039)
- [X] T052 [US6] Stamp the computed version into `InformationalVersion` via `Directory.Build.props`, and report it from each host at startup and on `/health/ready` (FR-041)
- [X] T053 [US6] Verify no tracked file contains a hand-maintained version literal, using a repository-wide search, and record the search command in `docs/guide/00-how-this-guide-works.md` (SC-008)
- [X] T054 [US6] Verify the tag rules: a `v*.*.*` tag on `main` produces a release version, and the same tag on a non-main commit does **not** — test with a scratch branch and tag, then delete both (FR-040). Research.md §7 flags this as the versioning rule most easily assumed and most easily wrong


**Implementation notes**

- **research.md §7's verification debt is resolved.** FR-040 was tested in a throwaway clone with
  GitVersion 6.8.0, not assumed:

  | Situation | FullSemVer | Release? |
  |---|---|---|
  | `main`, no tag | `0.1.0-3` | no |
  | `v1.0.0` on a `main` commit | `1.0.0` (PreReleaseTag empty) | **yes** |
  | `v2.0.0` on a commit off `main` | `2.0.1-side.1+0` | no |
  | back on `main`, stray `v2.0.0` still present | `1.0.0`, unchanged | yes |

  The last row is the one that mattered: a tag pushed to the wrong branch does not leak into
  `main`'s version. The clone was deleted afterwards; the user's repository was never tagged.

- **`tag-prefix` must be `[vV]?`, not `[vV]`.** GitVersion parses `next-version` with the same
  expression, so a mandatory `v` makes a bare `0.1.0` unparseable and the tool aborts with
  "Failed to parse 0.1.0 into a Semantic Version". Found by running it.

- **`IncludeSourceRevisionInInformationalVersion` must be off when stamping.** The SDK otherwise
  appends `+<sha>` to whatever it is given, and GitVersion's value already ends in the sha —
  producing `...Sha.b1e537f.b1e537f43a7e...`. Found by running a host and reading its startup line.

- **FR-041 verified end to end**, not just compiled: a host built with the GitVersion variables set
  logged `Started Stepwise.Identity version 0.1.0-7+Branch.main.Sha.deadbeef in Production` and
  answered `/health/ready` with `{"status":"Healthy","version":"0.1.0-7+Branch.main.Sha.deadbeef",
  "checks":[]}`. Liveness deliberately keeps the plain-text writer.

- **An unstamped build reports `unknown (not built from git)`, never a number.** The SDK always
  writes *some* informational version (`1.0.0+<sha>`), which would read as a real release on a
  health endpoint. `Directory.Build.props` writes an `AssemblyMetadata` marker only when GitVersion
  supplied the version, and `StepwiseBuild` reports the version only when that marker is present.
  `BuildVersionTests` covers both branches against synthetic assemblies.

- **`gittools/actions` is pinned to v4.7.2 with `versionSpec: '6.8.x'`, not to v5.** v5 installs
  GitVersion 7, whose configuration schema differs from the 6.x schema this `GitVersion.yml` was
  validated against. GitVersion 7.0.1 would not install locally, so the config could not be checked
  against it — pinning to the family that was actually verified is the honest choice. Dependabot
  will propose v5; the move waits for someone to re-validate.

- **SC-008 search run and recorded** in `docs/guide/00-how-this-guide-works.md`, with the command
  verbatim and verified to run as written. One match, expected and explained:
  `.specify/workflows/speckit/workflow.yml` carries the Spec Kit tooling's own schema version.
  Nothing in `src/`, `tests/`, the build files or the workflows declares a version.

  > **Branch-name mismatch — RESOLVED 2026-12-08 in favour of `master`.** Every workflow trigger,
  > the ruleset's display name, the `GitVersion.yml` trunk regex, every repository URL and
  > `edit_uri`, and the prose in `CONTRIBUTING.md`, the pull request template, the ruleset README,
  > `docs/roadmap.md` and chapter 00 now say `master`. The ruleset's *condition* needed no change:
  > it already targeted `~DEFAULT_BRANCH`.
  >
  > Three things deliberately still say `main`, and none is a branch reference:
  > `.github/rulesets/main.json` is a filename the specification names; "the main reason" and "the
  > main deliverable" in two decision records are English; and the trunk key in `GitVersion.yml` is
  > GitVersion's own name for the **trunk role** inherited from the GitHubFlow preset, not a git
  > branch — renaming it would detach the trunk settings from the preset and give the trunk
  > feature-branch behaviour. That is called out in the file and in chapter 00.
  >
  > The FR-040 tag verification was **re-run against a `master` trunk** rather than having its
  > recorded results relabelled: `master` untagged → `0.1.0-3`; `v1.0.0` on `master` → `1.0.0`
  > with an empty pre-release tag; `v2.0.0` off `master` → `2.0.1-side.1+0`; back on `master` with
  > the stray tag present → `1.0.0`, unchanged. Same results as the earlier `main` run, now true
  > of this repository.

**Checkpoint**: Versions are derived, reported, and correct for both tag cases.

---

## Phase 9: User Story 7 - Architecture decisions recorded (Priority: P3)

**Goal**: The foundational choices are readable, in a consistent format, from an index.

**Independent Test**: Open the ADR index on the site and confirm every listed record opens and
contains context, decision, rejected alternative and consequences.

- [X] T055 [P] [US7] Create `docs/adr/template.md` in MADR format and `docs/adr/index.md` listing the records (FR-044)
- [X] T056 [P] [US7] Write `docs/adr/0001-record-architecture-decisions.md` and `docs/adr/0002-monorepo-and-modular-monolith.md`, each with context, decision, rejected alternative, consequences, and a link to the roadmap decision it implements (FR-042, FR-043)
- [X] T057 [P] [US7] Write `docs/adr/0003-github-and-github-actions.md` (roadmap D1), `docs/adr/0005-docker-compose-for-local-orchestration.md` (D3) and `docs/adr/0007-mkdocs-material-for-docs.md` (D5), each with the same four parts and roadmap link (FR-042, FR-043)
- [X] T058 [US7] Document the numbering convention in `docs/adr/index.md`, stating that 0004 (token server) and 0006 (cloud runtime) are **reserved** for later phases so the gaps do not read as omissions, and add the ADR section to the `mkdocs.yml` navigation (FR-044)


**Implementation notes**

- FR-043 asks each record to link the roadmap decision it implements, but the working roadmap file
  at the repository root is **not clean-room** (see the note on T068) and sits outside `docs_dir`,
  so linking to it would both break the strict build and publish a pointer to a file that cannot be
  published. Instead the seven pre-phase-0 decisions were restated in clean-room language in
  `docs/roadmap.md` under "Decisions taken before phase 0", each with a stable anchor, and every
  record links there. Those anchors are validated on every build — a renamed heading breaks the
  pull request rather than rotting quietly.
- ADR-0001 and ADR-0002 implement **no** D-numbered decision: the roadmap's list does not cover
  "how we record decisions" or "what shape the repository is". Rather than invent a mapping, both
  records say so explicitly and link the roadmap section they relate to.
- The reserved numbers are stated as load-bearing rather than apologised for: 0004 (token server,
  D2) and 0006 (cloud runtime, D4) exist as reservations because writing them now would mean
  writing a consequences section from guesswork. D6, tenant data isolation, deliberately has **no**
  reservation — it is the decision most likely to change, so reserving a number would be guessing
  twice. D7, the project name, gets no record at all.
- `mkdocs build --strict` caught a real mistake during this phase: a `../index.md` link from
  `docs/roadmap.md`, which sits at the docs root. That is the anchor and link validation configured
  in Phase 6 doing exactly the job it was added for.

**Checkpoint**: Five records published and indexed.

---

## Phase 10: User Story 8 - Dependencies stay current (Priority: P3)

**Goal**: Grouped update pull requests arrive weekly for every ecosystem in the repository.

**Independent Test**: Trigger the check off-schedule and confirm grouped pull requests appear,
subject to the same required checks.

- [X] T059 [US8] Create `.github/dependabot.yml` covering `nuget` (root), `github-actions` (`.github/workflows`), `docker` (`deploy/`) and `pip` (`docs/`), on a weekly schedule with grouped updates per ecosystem (FR-045)
- [X] T060 [US8] Verify every package ecosystem present in the repository is covered and that an update pull request runs the same required checks as any other (FR-045)


**Implementation notes**

- **Two deviations from the task text, both because the task text would not have worked.**
  T059 named `docker` for `deploy/`; the correct ecosystem for a Compose file is
  `docker-compose` — `docker` reads Dockerfiles and Kubernetes manifests and would have covered
  nothing, since this repository has no Dockerfile yet. T059 also named `.github/workflows` as the
  `github-actions` directory; Dependabot requires `/` and searches `.github/workflows` itself, so
  the literal path finds nothing and reports no error.
- **A fifth ecosystem was added beyond the four listed**: `dotnet-sdk` for `global.json`. FR-045
  says *every* ecosystem present, and the SDK pin is one. Flagged as unproven in the file itself:
  the published options reference confirms the ecosystem exists but does not spell out its
  `global.json` handling, so whether a pull request ever arrives from it needs observing.
- **`commit-message.prefix` is load-bearing, not cosmetic.** Dependabot's default title,
  `Bump X from 1 to 2`, fails the `pr-title` required check on two counts. Without a prefix every
  update pull request would arrive permanently unmergeable, and the tempting fix — exempting
  Dependabot from the check — would be the wrong one. Verified by running candidate titles against
  the check's own `types` list and `subjectPattern` read out of `pr-title.yml`: the five prefixed
  forms pass, the default form fails.
- T060's coverage check was run against the manifest files git actually tracks, not from memory.
  Five ecosystems cover everything present; there is no `package.json`, Dockerfile or Terraform.

**Checkpoint**: All eight stories implemented.

---

## Phase 11: Polish, Governance and Evidence

**Purpose**: The one-time setup that cannot be code, the licence files, and the demonstration
evidence the success criteria require.

- [X] T061 Inspect the existing root `LICENSE` file and replace it with the MIT licence if it is anything else — research.md §9 flags that the current file is ~35 KB, which MIT is not (FR-018 of Principle II)
- [X] T062 [P] State the documentation licence (CC BY 4.0) in `docs/index.md` and `README.md`, alongside the Duende and Seq licence statements from T037
- [ ] T063 Perform the one-time platform setup from [quickstart.md](./quickstart.md): create the public GitHub repository and push `main`, enable secret scanning **with push protection**, and enable GitHub Pages with "GitHub Actions" as the source (FR-018, FR-022)
- [ ] T064 Run `scripts/apply-ruleset.ps1` **after** the first pipeline run, copying the required check names from a real pull request's check list so the ruleset does not block merges waiting on checks that never report (FR-017, research.md §6)
- [ ] T065 Open the demonstration pull requests for SC-004 — **five** defects, one each: a failing unit test, a formatting violation, a cross-module reference, a broken internal documentation link, and a pull request titled `updated stuff` — confirm each is blocked by the expected check, then close each without merging
- [ ] T066 Open one clean pull request and confirm it passes every check and is mergeable **without an approving review**, evidencing SC-002 and FR-018 in the same pass
- [X] T067 Complete `docs/guide/00-how-this-guide-works.md`: the repository layout and why it is shaped that way, the Spec Kit workflow, every CI check and what it protects against, branching and versioning, how to read ADRs, the record of the T065 demonstration results with links to the failing checks, and the explicit statement that the docs-and-glossary obligation is a **human** review gate rather than an automated one, naming what would have to change to automate it (FR-031, FR-036, SC-004)
- [X] T068 Verify SC-005: run a documented review for secrets and for proprietary or employer-specific names, URLs and identifiers across all tracked files, and record the result in the feature's closing notes


  **T068 review run 2026-12-08.** Scope: all 122 files git tracks or would track
  (`git ls-files` plus `--others --exclude-standard`), excluding generated output. Three
  passes, each a documented command:

  | Pass | Pattern | Result |
  |---|---|---|
  | Employer and proprietary names | A case-insensitive list of the employer's name, its wiki and work-tracking hosts, its internal product and service names, and its private package prefixes. The list is **not reproduced here**: writing it into a tracked file would put the very strings the check exists to exclude into the published repository. It is kept with the maintainer's working notes. | **34 hits, all in one file** |
  | Secret-shaped strings | `api[_-]?key`, `client[_-]?secret`, `private[_-]?key`, `access[_-]?token`, `BEGIN ... PRIVATE KEY`, `xox[baprs]-`, `ghp_`, `github_pat_`, `AKIA[0-9A-Z]{16}`, `eyJ...` | **none** |
  | Passwords and connection strings | `password\s*[:=]`, `pwd=`, `Server=...Password`, `postgres://user:pass@` | 4 hits, all expected |

  The password hits are `deploy/.env.example` (`stepwise_local_dev`, labelled in the file as a
  local development default rather than a secret) and the two `${VAR}` references in
  `deploy/docker-compose.yml` that read it. These are correct and intended.

  **Every proprietary hit was in `stepwise-saas-roadmap.md` and nowhere else.** `src/`, `tests/`,
  `docs/`, `deploy/`, `.github/`, `scripts/` and `specs/` were clean on the first pass.

  **Resolved the same day, on the maintainer's decision.** That file is the working planning
  document and is worth keeping, so it was untracked rather than deleted or rewritten:
  `git rm --cached stepwise-saas-roadmap.md`, plus an entry in `.gitignore` explaining why. The
  file remains on disk in full; it is simply no longer part of what gets published. The twelve
  phases it describes are already summarised in neutral terms in `docs/roadmap.md`, which is
  what the site publishes.

  One follow-on hit appeared in this very table: the first draft listed the search terms
  verbatim, which would have written the employer's name into a tracked file — the exact
  string the check exists to exclude. The list now describes itself instead, and is kept with
  the maintainer's working notes.

  **Re-run after both changes: zero hits across all publishable files. SC-005 passes.**


  > **Resolved.** The early warning raised in Phase 7 about this file was acted on in Phase 11:
  > the file is untracked and git-ignored, and remains on disk. See the T068 record above.
- [ ] T069 Run [quickstart.md](./quickstart.md) end to end on a clean clone and confirm the 15-minute budget (SC-001) and the 10-minute check budget (SC-006) hold; if restore dominates, add NuGet caching keyed on `Directory.Packages.props` (research.md §5)


  **Local half done 2026-12-08, CI half pending.** Measured on a clean copy of every
  tracked file with an empty NuGet cache: restore 16s, build 6s, test 4s — **26s from clone
  to green**, against a 15-minute budget (SC-001). Also `dotnet format --verify-no-changes`
  14s; a cold Python environment plus pinned docs dependencies 38s; `mkdocs build --strict`
  1s. Recorded in chapter 00.

  NuGet caching was **not** added. research.md §5 says to add it if restore dominates: it is
  two-thirds of build time but sixteen seconds absolute, and a cache key that can go stale
  buys a confusing failure mode for no useful time. Revisit when restore is a meaningful
  fraction of the ten-minute check budget rather than of thirty seconds.

  SC-006, the ten-minute budget for checks to report on a pull request, cannot be measured
  until the pipeline has run — it depends on T063.

---

## Dependencies & Execution Order

### Phase dependencies

- **Phase 1 (Setup)**: no dependencies
- **Phase 2 (Foundational)**: needs Phase 1 — **blocks every user story**
- **Phase 3 (US1)**: needs Phase 2
- **Phase 4 (US2)**: needs Phase 2; richer once US1 exists (there are tests to run) but not blocked by it
- **Phase 5 (US3)**: needs Phase 2 only
- **Phase 6 (US4)**: needs Phase 2; T041 edits `ci.yml`, so it follows T024
- **Phase 7 (US5)**: needs Phase 2; T049 edits the ruleset, so it follows T027
- **Phase 8 (US6)**: needs Phase 2; T051 edits `ci.yml`, so it follows T024
- **Phase 9 (US7)**: needs T035 and T036 so the records render in the site
- **Phase 10 (US8)**: independent of all stories; could run any time after Phase 1
- **Phase 11 (Polish)**: T063–T067 need every workflow to exist

### Story independence

US1, US3 and US8 are fully independent after Phase 2. US2 is independent but its required-check list
is completed by T049 and T064. US4, US5 and US6 each touch one shared file (`ci.yml` or the ruleset),
which is the only coupling between stories — noted rather than engineered away, because splitting
`ci.yml` per story would make the pipeline harder to read for no benefit.

### Parallel opportunities

- **Phase 2**: T008, T009, T010, T011 — four different project trees
- **US1**: T015, T016, T017 — three different `Program.cs` files; and T019, T020, T022
- **US4**: T036, T037, T038, T039, T040 — five different documentation files
- **US5**: T043, T044, T045, T046, T048 — six different files
- **US7**: T055, T056, T057 — different record files
- **Across stories**: with more than one person, US3, US5 and US8 can run beside US1 and US2

```bash
# Phase 2, all four in parallel:
Task: "Create the three ASP.NET Core host projects"
Task: "Create the nine module class library projects"
Task: "Create the BuildingBlocks.Observability library"
Task: "Create the two test projects"

# US1, the three host wire-ups in parallel:
Task: "Wire observability and health endpoints in src/Identity/Stepwise.Identity/Program.cs"
Task: "Wire observability and health endpoints in src/Platform/Stepwise.Platform.Api/Program.cs"
Task: "Wire observability and health endpoints in src/Portal/Stepwise.Portal.Bff/Program.cs"
```

---

## Implementation Strategy

### MVP (US1 only)

Phases 1 → 2 → 3, then stop and validate. At that point a learner can clone, start the dependencies,
build, test and run all three hosts. That is a genuine deliverable with no pipeline and no site — and
it is the one thing in this feature that must never break afterwards.

### Incremental delivery

1. Phases 1–2 → fifteen projects build clean
2. US1 → **MVP**: the repository is runnable
3. US3 → the boundaries are defended before anyone can violate them
4. US2 → the pipeline blocks regressions in US1 and US3
5. US4 → the guide is readable in public
6. US5, US6 → conventions and versions
7. US7, US8 → decision records and dependency currency
8. Phase 11 → the evidence that each gate actually blocks

Taking US3 before US2 is deliberate: the architecture tests are worth more running locally on day one
than waiting for a pipeline to run them.

### Verification debts carried from research.md

Four items are deliberately unresolved and must be confirmed during implementation rather than
assumed: NetArchTest's .NET 10 support (T032), GitVersion's behaviour for a tag off `main` (T054),
whether `mkdocs --strict` catches intra-page anchors (T041), and cold-cache CI timing (T069).

---

## Notes

- `[P]` means a different file and no dependency on an incomplete task
- Commit after each task or logical group; the repository should build green at every commit
- T065's demonstration pull requests are evidence, not content — close them, never merge them
- No task requires a container runtime in CI; the only container use is the learner's local Compose

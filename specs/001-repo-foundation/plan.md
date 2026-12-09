# Implementation Plan: Repository Foundation

**Branch**: `001-repo-foundation` | **Date**: 2026-12-08 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/001-repo-foundation/spec.md`

## Summary

Stand up the repository every later phase builds on: a .NET 10 solution of three empty ASP.NET Core
hosts plus nine module projects whose boundaries are enforced by tests from the first commit; a
local environment of PostgreSQL and a log viewer started by one `docker compose` command; a pipeline
that blocks any pull request which fails build, tests, formatting, security analysis, dependency
review, documentation build or title convention; repository rules kept as code; a version derived
from git; and a published MkDocs site carrying chapter 00, the first five decision records and the
glossary.

No business behaviour ships here. The technical approach is deliberately boring and legible: no
wrapper scripts, no code generation, no cleverness a learner would have to decode before reading
chapter 00. Where a choice had a plausible alternative, it is recorded in
[research.md](./research.md) with the reason the alternative was rejected.

## Technical Context

**Language/Version**: C# on .NET 10. The SDK is pinned in `global.json` with
`rollForward: latestFeature`, so a learner with a newer patch SDK builds, while a major-version drift
fails loudly instead of silently changing behaviour.

**Primary Dependencies**: ASP.NET Core 10 (three minimal hosts); Serilog with console and Seq sinks
(structured logging); `Microsoft.Extensions.Diagnostics.HealthChecks` (liveness and readiness);
xUnit; NetArchTest.Rules plus a project-reference graph test (module boundaries);
`Microsoft.AspNetCore.Mvc.Testing` (in-process host tests); GitVersion (versioning); MkDocs Material
(documentation). Every dependency compiled into a deployable is open source. **Seq is not** — it is
commercial software under a free individual and development licence, used only as a local log viewer,
and the site must say so alongside the fully-open alternative (research.md §9). Duende IdentityServer
appears in Phase 1, not here, but its licence requirement is stated on the site now, per FR-026.

**Storage**: PostgreSQL 17 runs locally via `deploy/docker-compose.yml` so learners meet it on day
one, but **no project in this feature opens a connection to it**. The first database code arrives
with the first module that needs data.

**Testing**: xUnit across two test projects — unit (a smoke test plus health-endpoint checks via
`WebApplicationFactory`, in-process, no container), architecture (boundary rules), and no integration
project in this feature (see Deviations). Every test runs with `dotnet test` and needs no container
runtime, so CI needs no Docker.

**Target Platform**: Linux containers in later phases; for this feature, cross-platform local
development on Windows, macOS and Linux, and `ubuntu-latest` runners in CI.

**Project Type**: Modular monolith in a monorepo — three deployable ASP.NET Core hosts, three
business modules of three projects each, one shared building block, two test projects.

**Performance Goals**: Required checks report on a pull request within 10 minutes (SC-006); a learner
reaches a green build and test run within 15 minutes of cloning (SC-001); the site publishes within
10 minutes of a merge (SC-003).

**Constraints**: No secret may exist in the repository or be required by any check, so fork pull
requests run the full set (FR-014). Every third-party action is pinned to a full commit SHA. No
version number is hand-maintained anywhere (FR-039). Warnings are errors.

**Scale/Scope**: 15 projects, 0 domain features, ~12 documentation pages, 5 workflows.

## Constitution Check

*GATE: evaluated before Phase 0 research, re-evaluated after Phase 1 design. Both passes gave the
same result; the single deviation is recorded in Complexity Tracking.*

| Principle | Verdict | How this plan satisfies it |
|---|---|---|
| I. Teaching first | PASS | `docs/guide/00-how-this-guide-works.md` ships with the code; five ADRs record why each foundation choice was made; README explains the local run. |
| II. Public and clean-room | PASS, conditional | MIT for code, CC BY 4.0 for prose; no proprietary or employer-derived content; every dependency compiled into a deployable is open source. Two third-party components carry licence terms the site MUST state, each with a fully-open alternative named: Duende IdentityServer (Phase 1; alternative OpenIddict) and **Seq**, the local log viewer in this phase — free for individual and development use, not open source; alternative Grafana Loki with Grafana. PASS holds only once both statements are on the site. |
| III. Modular monolith | PASS | Nine module projects in `Contracts`/`Core`/`Infrastructure` triples; two complementary architecture tests enforce the rules (see research.md) and run in the normal `dotnet test`. |
| IV. One source of truth | PASS | `docs/CONTEXT.md` is the only glossary, seeded per FR-028, with forward-defined terms marked provisional per FR-029. |
| V. Multi-tenancy explicit | N/A, obligation recorded | Nothing in this feature handles a request, a query, a log of tenant work or a metric. The principle binds the first feature that does; the glossary defines *tenant* and *row-level security* provisionally so the vocabulary is in place. |
| VI. Security by default | PASS | No secrets in repo or workflows; secret scanning with push protection enabled; least-privilege `permissions:` on every job; third-party actions SHA-pinned; CodeQL on every pull request and weekly. OIDC federation and Key Vault bind when Phase 4 introduces cloud deployment. |
| VII. Test-first quality gates | PASS | Unit and architecture tests exist and are required to merge. Integration tests against real PostgreSQL have nothing to test here (no data access) and bind in full on the first feature that touches data. Playwright likewise waits for feature 009's user interface. |
| VIII. Everything as code | PASS | Workflows, dependency policy, repository ruleset and the local environment are all versioned files. Three one-time platform toggles cannot be code; they are listed in quickstart.md as documented setup, which the spec's Assumptions already anticipated. |
| IX. Small, reversible steps | PASS | No migrations and no deployment, so rollback is `git revert`. The feature is self-contained and leaves the repository working. |
| X. Observable by default | **DEVIATION** | Structured logs and liveness/readiness endpoints ship. OpenTelemetry traces and metrics are deferred by clarification 1. See Complexity Tracking. |

**Gate result**: PASS with one tracked deviation. No unjustified violation blocks Phase 0.

## Project Structure

### Documentation (this feature)

```text
specs/001-repo-foundation/
├── plan.md              # This file
├── spec.md              # Feature specification (clarified)
├── research.md          # Phase 0 output — choices and rejected alternatives
├── data-model.md        # Phase 1 output — deliberately minimal; no domain data
├── quickstart.md        # Phase 1 output — the "Run it locally" steps, and one-time setup
├── checklists/
│   └── requirements.md  # Spec quality checklist
└── tasks.md             # Created by /speckit-tasks, not by this command
```

No `contracts/` directory: this feature exposes no API, no CLI and no message schema. The only
interface it publishes is the module `Contracts` projects, which are empty by design — their
*emptiness* is the contract at this stage, and the architecture tests are what give it force.

### Source Code (repository root)

```text
global.json                      # .NET 10 SDK pin, rollForward latestFeature
Stepwise.slnx                    # Solution
Directory.Build.props            # Nullable, ImplicitUsings, TreatWarningsAsErrors, deterministic
Directory.Packages.props         # Central package management; no versions in .csproj
.editorconfig                    # C# style and naming rules; drives dotnet format
.gitattributes                   # text=auto, line-ending normalisation
.gitignore

src/
├── Identity/
│   └── Stepwise.Identity/                    # Host: /health/live, /health/ready
├── Platform/
│   ├── Stepwise.Platform.Api/                # Host: /health/live, /health/ready
│   └── Modules/
│       ├── Tenants/
│       │   ├── Stepwise.Modules.Tenants.Contracts/
│       │   ├── Stepwise.Modules.Tenants.Core/
│       │   └── Stepwise.Modules.Tenants.Infrastructure/
│       ├── Users/
│       │   └── Stepwise.Modules.Users.{Contracts,Core,Infrastructure}/
│       └── Authorization/
│           └── Stepwise.Modules.Authorization.{Contracts,Core,Infrastructure}/
├── Portal/
│   └── Stepwise.Portal.Bff/                  # Host: /health/live, /health/ready
└── BuildingBlocks/
    └── Stepwise.BuildingBlocks.Observability/   # Serilog + health-check registration only

tests/
├── Stepwise.UnitTests/           # Smoke test + health endpoints via WebApplicationFactory
└── Stepwise.ArchitectureTests/   # Project-reference graph rules + NetArchTest type rules

deploy/
├── docker-compose.yml            # postgres:17 (named volume, healthcheck), Seq, pgAdmin (profile)
├── .env.example                  # Committed; copied to .env, which is git-ignored
└── README.md                     # What each service is for

docs/                             # MkDocs docs_dir
├── index.md                      # What this guide is, who it is for, clean-room + licence notes
├── guide/00-how-this-guide-works.md
├── adr/index.md, 0001, 0002, 0003, 0005, 0007   # MADR format
├── CONTEXT.md                    # The glossary
├── roadmap.md                    # The twelve phases, linking ahead
└── requirements.txt              # Pinned MkDocs + plugin versions

scripts/
└── apply-ruleset.ps1             # PowerShell 7, cross-platform; gh api

.github/
├── workflows/{ci,codeql,pr-title,docs}.yml
├── rulesets/main.json
├── dependabot.yml
├── CODEOWNERS
├── pull_request_template.md
└── ISSUE_TEMPLATE/{bug,feature,docs}.yml

mkdocs.yml  README.md  CONTRIBUTING.md  SECURITY.md  LICENSE
```

**Structure Decision**: A monorepo whose top-level folders separate *what runs* (`src/`), *what
proves it* (`tests/`), *what explains it* (`docs/`), *what it runs on locally* (`deploy/`), and *what
governs it* (`.github/`, `scripts/`). Modules live under `src/Platform/Modules/` rather than beside
the hosts, because the extraction in Phase 10 lifts a whole module folder out intact — the directory
layout is a rehearsal for the strangler move, which is itself worth teaching. `Stepwise.slnx` is used
over the legacy `.sln` format because .NET 10 supports it and it is readable in a diff, which matters
in a repository people read.

## Deviations from the plan input

Three directives in the request conflicted with answers given during `/speckit.clarify`. All three
were put back to the user, who confirmed the clarified specification wins. They are recorded here so
the difference between the request and the plan is traceable rather than silent.

| Plan input said | Plan does | Why |
|---|---|---|
| `tests/Stepwise.IntegrationTests` with Testcontainers starting `postgres:17`, run in CI | No integration test project; host health checks move into `Stepwise.UnitTests` via `WebApplicationFactory`; CI needs no container runtime | Clarification 2 (spec: Out of Scope, FR-016). Nothing in this feature touches a database, so the harness would test only itself. |
| Ruleset requires a pull request **and 1 approval** | Ruleset requires a pull request and **0 approvals**, with required checks, squash-only, linear history, no force-push or deletion | Clarification 3 (FR-018). GitHub forbids self-approval, so a 1-approval rule would be unsatisfiable for a sole maintainer and would end up switched off. |
| `BuildingBlocks.Observability` provides "Serilog console + OpenTelemetry setup" | Serilog and health-check registration only; no OpenTelemetry packages | Clarification 1 (spec: Out of Scope). Traces and metrics are a recorded obligation for the phase introducing the first cross-process call. |

Two smaller differences were resolved toward the specification without asking, because the
specification is a superset of the request rather than a contradiction of it: hosts expose
`/health/ready` as well as `/health/live` (FR-047), and the glossary is seeded with the full FR-028
list rather than the shorter list in the request.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Principle X — OpenTelemetry traces and metrics absent from all three deployables | Clarification 1 limited this feature to structured logging and health endpoints. Wiring tracing into three hosts that make no calls would produce spans with one span in them, and metrics with nothing to count; the instrumentation would be written against guesses about Phase 1's shape rather than its reality. | Wiring OpenTelemetry now was the *recommended* option and was declined. The cost of the deferral is that the first cross-process call in Phase 1 must add instrumentation to three hosts instead of inheriting it, and the obligation is recorded in the spec's Out of Scope section with a stated deadline: before any deployable reaches a shared environment. `/speckit.analyze` is expected to surface this; this row is the justification. |

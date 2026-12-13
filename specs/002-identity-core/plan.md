# Implementation Plan: Identity Gateway Core

**Branch**: `002-identity-core` | **Date**: 2026-12-09 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/002-identity-core/spec.md`

## Summary

Turn `Stepwise.Identity` from an empty host into a Duende IdentityServer token server whose
configuration and operational data live in PostgreSQL under an `identity` schema, issuing
client-credentials access tokens that `Stepwise.Platform.Api` validates on one protected endpoint.
Schema changes are applied by an explicit `migrate` verb on the host executable; the web host never
touches the schema and reports itself unready when migrations are pending. A new
`Stepwise.BuildingBlocks.Persistence` building block carries the Npgsql registration helper, the
migration runner and the pending-migrations health check. The existing observability building block
gains OpenTelemetry tracing and metrics plus a Serilog destructuring policy that masks credentials.

## Deviations from the planning input

Five items in the `/speckit-plan` input conflict with the specification as clarified, or with what
research found. The specification wins; each deviation is listed here so the difference is a
decision on the record rather than a silent edit.

| # | Input said | Plan does | Why |
|---|---|---|---|
| D-1 | `ADR-0009` for the migrations decision | **ADR-0008** | Settled in the clarification session: 0008 is the next free number and the ADR index's "assigned in order, never reused" rule holds with no gap to explain. |
| D-2 | A "minimal test API (in-test `WebApplication` with JwtBearer)" validates the token | **`Stepwise.Platform.Api` gains one real protected endpoint**, and the tests drive that endpoint | Clarification chose a real deployable over a fixture (spec FR-014, FR-040: "MUST drive the real endpoint, not a stand-in"). The negative cases do not need an in-test host — the test mints the expired, tampered and wrong-audience tokens and sends them to the real endpoint. |
| D-3 | OpenTelemetry **tracing** only | Tracing **and metrics** | Clarification brought metrics into scope (FR-031a, FR-031b, SC-004a) to close the gap against constitution Principle X. |
| D-4 | `requests/identity.http`: discovery, JWKS, token | Those three **plus a call to the protected endpoint** | FR-033 as clarified: the learner must be able to spend the token, not only read it. |
| D-5 | `AddConfigurationStore` / `AddOperationalStore` | `AddEntityFrameworkConfigurationStore` / `AddEntityFrameworkOperationalStore` | Renamed in IdentityServer 8.1; the old names are `[Obsolete]`. `Directory.Build.props` sets `TreatWarningsAsErrors`, so the old names would **fail the build**. See [research.md](research.md) §2. |

Two further additions the input did not cover, both required by the spec:

- **Issuer startup validation** (FR-006): the configured issuer is validated at startup and the
  process refuses to serve traffic if it carries a trailing slash, a non-lowercase scheme or host, a
  query or a fragment. Nothing in Duende does this for us.
- **A local seed path** (US6, SC-002): the input places the test client in the integration-test
  fixture only, which leaves a learner with an empty configuration store and no way to obtain a
  token in five minutes. A `seed-dev` verb is added alongside `migrate`; it refuses to run outside
  the Development environment. See [research.md](research.md) §6.

## Technical Context

**Language/Version**: C# 14 / .NET 10 (`net10.0`, SDK pinned to 10.0.101 by `global.json`)

**Primary Dependencies**: Duende.IdentityServer 8.1.x, Duende.IdentityServer.EntityFramework 8.1.x,
Npgsql.EntityFrameworkCore.PostgreSQL 10.x, Microsoft.EntityFrameworkCore.Design 10.x,
Microsoft.AspNetCore.Authentication.JwtBearer 10.x, OpenTelemetry.Extensions.Hosting +
instrumentation for AspNetCore / HttpClient / Npgsql, Serilog (already present),
AspNetCore.HealthChecks.NpgSql, EFCore.NamingConventions (conditional — see risk R-2)

**Storage**: PostgreSQL 17, schema `identity`, two `DbContext`s (configuration and operational),
one migration history table per context

**Testing**: xUnit v3 (already the repository standard), Testcontainers PostgreSQL 17 for
integration tests, `WebApplicationFactory` for both hosts, Serilog in-memory sink for the log-capture
test, `MetricCollector<T>` (Microsoft.Extensions.Diagnostics.Testing) for the metrics test

**Target Platform**: Linux containers; developed on Windows, macOS and Linux; CI on `ubuntu-latest`

**Project Type**: Multi-deployable modular monolith — two of the three hosts participate in this
feature (identity gateway as issuer, platform API as consumer)

**Performance Goals**: None set, deliberately. The spec records this as the one Outstanding item and
judges it low impact: this phase's load is a handful of test requests and a learner's curl. Phase 8
(production hardening) owns throughput and latency targets. No performance test is written here that
would have to be re-baselined later.

**Constraints**: No schema change at startup (FR-022); no secret, token or key in any log, span or
metric (FR-031); identity data confined to the `identity` schema (FR-019, Principle III); the gateway
must start and stay up when the database is unreachable (FR-029); CI must not need a secret, so the
whole suite has to pass for a fork pull request

**Scale/Scope**: One client, one API resource, one API scope, one protected endpoint, two DbContexts,
two migrations. Roughly 14 source projects after this feature (13 today plus the new building block).

## Constitution Check

*GATE: evaluated before Phase 0 and re-evaluated after Phase 1 design. Both passes recorded.*

| Principle | Gate | Pre-design | Post-design |
|---|---|---|---|
| I — Teaching First | Chapter section + "how production differs" box ships with the code | PASS — `docs/guide/01-identity-gateway.md` is a deliverable (FR-034), with ADR-0004 and ADR-0008 | PASS — chapter outline fixed in [quickstart.md](quickstart.md); the production-gap box covers the dev signing key, the absent licence and the empty operational store |
| II — Public and Clean-Room | No employer content; licence obligations stated | PASS — Duende's commercial terms and the OpenIddict alternative are already on the docs home page and README; ADR-0004 restates them | PASS — no proprietary source, names or hostnames; the test client secret is a committed, clearly-marked development value |
| III — Modular Monolith | Module talks through Contracts or HTTP; one schema per module; architecture tests enforce it | PASS — the platform API consumes the gateway over HTTP only; no project reference crosses between them | PASS — new building block carries no business meaning (glossary's "building block" test); `ProjectReferenceRulesTests` project count must move 13 → 14 as part of this feature |
| IV — One Source of Truth | One owner per concept; glossary updated in the same PR | PASS — the gateway is the only token issuer; FR-037 requires the glossary terms | PASS — the issuer value has exactly one home (`Identity:Issuer`), read once and validated once |
| V — Multi-Tenancy Is Explicit | Tenant id on every request, query, log and metric | **N/A, deliberately** — no tenants exist until Phase 2; there is no tenant-scoped data to isolate. Recorded in Complexity Tracking rather than waved through. | N/A — unchanged. No table in this feature has a tenant column, so there is nothing for RLS to protect yet. |
| VI — Security by Default | Current OIDC/OAuth practice; no tokens in the browser; no secrets in the repo | PASS — client credentials only; no browser involved; no implicit, no ROPC | PASS — secrets stored hashed (`Sha256` via Duende's `ClientSecret`), the `.http` file reads the secret from an environment variable, no secret in any workflow |
| VII — Test-First Quality Gates | Tests before implementation; real PostgreSQL; no in-memory substitute | PASS — Testcontainers PostgreSQL 17; no SQLite or in-memory provider anywhere | PASS — the new integration test project is in the solution so the existing `dotnet test Stepwise.slnx` step runs it; `assert-tests-ran.ps1` already guards the vacuous-green case |
| VIII — Everything as Code | Nothing created by hand | PASS — schema by migration, local dependencies by Compose, config in tracked files | PASS — the `identity` schema is created by the migration itself, not by a hand-run `CREATE SCHEMA` |
| IX — Small, Reversible Steps | Independently deployable; migrations backward compatible; rollback stated | PASS — feature deploys alone and leaves the system working | PASS — both migrations are purely additive (new schema, new tables). Rollback path: deploy the previous application version; the new tables are inert and may be dropped later by an explicit migration. Stated in the Rollback section below. |
| X — Observable by Default | Structured logs, traces, metrics, liveness and readiness | PASS — all four in scope (D-3 restores metrics) | PASS — the Phase 0 deferral comment in `ObservabilityExtensions` is discharged by this feature and must be deleted, not left to mislead |

**Gate result: PASS**, with one recorded N/A (Principle V) justified in Complexity Tracking.

## Project Structure

### Documentation (this feature)

```text
specs/002-identity-core/
├── plan.md              # This file
├── research.md          # Phase 0 output
├── data-model.md        # Phase 1 output
├── quickstart.md        # Phase 1 output
├── contracts/           # Phase 1 output
│   ├── discovery.md
│   ├── token-endpoint.md
│   ├── protected-endpoint.md
│   ├── health.md
│   └── cli.md
├── checklists/
│   └── requirements.md
└── tasks.md             # Phase 2 output (/speckit-tasks — NOT created here)
```

### Source Code (repository root)

```text
src/
├── BuildingBlocks/
│   ├── Stepwise.BuildingBlocks.Observability/     # exists — extended here
│   │   ├── ObservabilityExtensions.cs             #   + OTel tracing & metrics, Phase 0 deferral note removed
│   │   ├── StepwiseLogging.cs                     #   + destructuring policy registration
│   │   └── CredentialMaskingPolicy.cs             #   NEW — masks client_secret, password, assertion, token
│   └── Stepwise.BuildingBlocks.Persistence/       # NEW PROJECT
│       ├── NpgsqlDbContextExtensions.cs           #   connection string, retry, command timeout
│       ├── MigrationRunner.cs                     #   applies migrations for a set of contexts
│       └── PendingMigrationsHealthCheck.cs        #   readiness: reachable AND up to date
│
├── Identity/Stepwise.Identity/
│   ├── Program.cs                                 # verb dispatch: migrate | seed-dev | (web host)
│   ├── IdentityServerConfiguration.cs             # IssuerUri, EmitStaticAudienceClaim=false, events, cleanup
│   ├── IssuerOptions.cs                           # bound from Identity:Issuer + startup validation (FR-006)
│   ├── Data/
│   │   ├── IdentityConfigurationDbContext.cs      # derives from Duende's ConfigurationDbContext
│   │   ├── IdentityOperationalDbContext.cs        # derives from Duende's PersistedGrantDbContext
│   │   ├── DevelopmentSeeder.cs                   # seed-dev only; refuses outside Development
│   │   └── Migrations/
│   │       ├── Configuration/                     # one initial migration
│   │       └── Operational/                       # one initial migration
│   ├── appsettings.json / appsettings.Development.json
│   └── Stepwise.Identity.csproj
│
└── Platform/Stepwise.Platform.Api/
    ├── Program.cs                                 # + JwtBearer, + authorization policy, + endpoint
    ├── WhoAmIEndpoint.cs                          # GET /whoami — echoes client_id and scope
    └── Stepwise.Platform.Api.csproj               # + JwtBearer package

tests/
├── Stepwise.ArchitectureTests/                    # project count 13 → 14
├── Stepwise.UnitTests/                            # + CredentialMaskingPolicy tests, + IssuerOptions validation tests
└── Stepwise.IntegrationTests/                     # NEW PROJECT
    ├── Infrastructure/
    │   ├── PostgresFixture.cs                     # Testcontainers postgres:17
    │   ├── IdentityServerFixture.cs               # migrate → seed → WebApplicationFactory
    │   └── TokenForge.cs                          # mints expired / tampered / wrong-audience tokens
    └── Identity/
        ├── DiscoveryTests.cs
        ├── JwksTests.cs
        ├── TokenIssuanceTests.cs
        ├── TokenRefusalTests.cs
        ├── ProtectedEndpointTests.cs
        ├── PersistenceTests.cs                    # restart, schema ownership, cleanup
        ├── MigrationTests.cs                      # idempotence, no-schema-change-at-startup, readiness
        └── ObservabilityTests.cs                  # log capture, span and metric assertions

deploy/docker-compose.yml                          # unchanged (one database; identity gets a schema, not a database)
requests/identity.http                             # NEW — discovery, JWKS, token, protected call
docs/guide/01-identity-gateway.md                  # NEW
docs/adr/0004-token-server.md                      # NEW (claims the reserved number)
docs/adr/0008-migrations-as-an-explicit-step.md    # NEW
docs/adr/index.md, docs/CONTEXT.md, mkdocs.yml, README.md   # updated
```

**Structure Decision**: The existing layout is kept exactly as Phase 0 established it. Two projects
are added: `Stepwise.BuildingBlocks.Persistence` (shared technical capability, no business meaning —
it passes the glossary's building-block test) and `tests/Stepwise.IntegrationTests` (the first
integration-test project, deferred from feature 001 until a module owned a database). The identity
module's data access lives inside the `Stepwise.Identity` host rather than in a separate
Infrastructure project, because the gateway is a deployable that *is* the module — it has no
Contracts/Core/Infrastructure triplet and the architecture tests do not expect one of it.

## Key decisions

Full reasoning in [research.md](research.md); the short form:

1. **Duende IdentityServer 8.1.x** — the only line that targets .NET 10. Licence key read from
   `Identity:LicenseKey`, empty locally; unlicensed startup logs a warning and continues, which is
   what makes the local experience work and what the chapter and ADR-0004 explain.
2. **Two DbContexts, one schema.** `identity` is set as the default schema on both contexts; each
   keeps its own migration history table so the two migration sets never interleave.
3. **`EmitStaticAudienceClaim = false` plus a real `ApiResource`.** With the static audience off, the
   `aud` claim comes from the API resource that owns the granted scope — which is precisely the
   behaviour FR-013 asks for. The pair matters: turning the static audience off *without* defining a
   resource yields a token with no `aud` at all, and the API would reject it.
4. **Verb dispatch in `Program.cs`** rather than a separate CLI project. `migrate` and `seed-dev` are
   handled before the web host is built; the web host contains no migration code path at all, which
   is what makes FR-022 provable rather than merely intended.
5. **Readiness = connectivity + no pending migrations**, as two separate health checks so the
   readiness payload names which one failed.
6. **Negative-path tokens are minted by the test**, not by a second IdentityServer. Expired and
   wrong-audience tokens are signed with the gateway's own development key through a test helper;
   the tampered token is a valid token with one payload byte changed.

## Risks

| # | Risk | Mitigation |
|---|---|---|
| R-1 | Duende 8.1's renamed EF extension methods, combined with `TreatWarningsAsErrors`, break the build if the old names are used | Use the new names from the first commit (D-5). A build failure here is loud and immediate, so the risk is schedule, not correctness. |
| R-2 | `EFCore.NamingConventions` may not yet support EF Core 10; research could not confirm it | Treat snake_case as optional polish, not a requirement. If the package does not resolve for `net10.0`, drop it and keep Duende's default table names — no requirement depends on casing. Decide at the first task that touches the DbContexts, not later. |
| R-3 | Integration tests need a container runtime; CI's `build-test` job has one on `ubuntu-latest`, but a contributor may not | Tests fail loudly rather than skipping (FR-038 forbids skipping). README documents the prerequisite, which Phase 0 deferred and this feature must now add. |
| R-4 | The gateway must start with the database down (FR-029), but Duende's EF stores resolve at request time | Health checks own the database contact; no startup-time database call. Verified by the "database unreachable at startup" test. |
| R-5 | A learner with an empty configuration store cannot get a token, breaking SC-002's five minutes | The `seed-dev` verb, documented in the README as step two of three. |

## Rollback

Both migrations are additive: they create the `identity` schema and its tables and touch nothing
that exists. Rolling back means deploying the previous application version; the new tables are then
inert and harmless. No down-migration is run as part of a rollback, and no data is lost. If the
schema must eventually go, that is a separate, later feature with its own destructive migration —
per Principle IX, this feature does not ship one.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|--------------------------------------|
| Principle V (explicit multi-tenancy) recorded as N/A | Tenants do not exist until Phase 2. No table added here has a tenant dimension, so there is no query to scope and no RLS policy to write. | Adding a tenant column now would mean inventing a tenant concept ahead of the module that owns it, which Principle IV forbids. Deferring is cheaper and honest; Phase 2 adds the column and the policy together. |
| A second project (`Stepwise.BuildingBlocks.Persistence`) rather than code inside the host | The migration runner and the pending-migrations health check are needed by the platform API in Phase 6 and by every later module; writing them in the gateway would guarantee a later move. | Keeping them in `Stepwise.Identity` was considered. Rejected because the health check is the mechanism behind a constitution-level rule (no schema change at startup) and should not live in one module's host. Scope is held down by a rule: the building block contains only what this feature uses. |

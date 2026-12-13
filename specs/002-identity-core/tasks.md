---

description: "Task list for feature 002-identity-core"
---

# Tasks: Identity Gateway Core

**Input**: Design documents from `/specs/002-identity-core/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

**Tests**: Mandatory, not optional. Constitution Principle VII is marked NON-NEGOTIABLE and requires
tests before the implementation they cover, integration tests against real PostgreSQL via
Testcontainers, and no in-memory or SQLite substitute. Spec FR-038, FR-039 and FR-040 name specific
tests as deliverables. Every story phase below therefore leads with its tests, and each is expected
to **fail** before the implementation tasks in the same phase are started.

**Organization**: Tasks are grouped by user story. See the note on story independence below — it is
not the usual clean separation, and pretending otherwise would mislead whoever picks this up.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependency on an incomplete task)
- **[Story]**: The user story the task serves (US1–US6)
- Every task names the exact file path it touches

## A note on story independence

The spec's six stories are independently *testable* but not independently *deliverable* in the way
the template assumes. US1 (discovery) cannot be demonstrated without a configuration store, which is
US3's subject; and nothing can be demonstrated without a schema, which is US4's. The honest
arrangement, used below:

- **Phase 2 (Foundational)** carries the shared plumbing every story needs: the persistence building
  block, both DbContexts, the initial migrations, the `MigrationRunner`, and the IdentityServer
  registration. This is a large foundational phase, deliberately.
- Each story phase then owns the behaviour that is genuinely its own, and its tests. US3 owns the
  *proof* of persistence and the cleanup job; US4 owns the *verbs*, the readiness gate and the
  no-schema-change proof.

The MVP checkpoint is therefore after Phase 4 (US1 + US2), not after Phase 3.

---

## Phase 1: Setup

**Purpose**: Packages and project skeletons, so no later task is blocked on a missing reference.

- [ ] T001 Resolve and pin package versions in `Directory.Packages.props`: `Duende.IdentityServer` and `Duende.IdentityServer.EntityFramework` (8.1.x), `Npgsql.EntityFrameworkCore.PostgreSQL` (10.x), `Microsoft.EntityFrameworkCore.Design` (10.x), `Microsoft.AspNetCore.Authentication.JwtBearer` (10.x), `AspNetCore.HealthChecks.NpgSql`, `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Exporter.OpenTelemetryProtocol`, `OpenTelemetry.Instrumentation.AspNetCore`, `OpenTelemetry.Instrumentation.Http`, `Npgsql.OpenTelemetry`, `Testcontainers.PostgreSql`, `Microsoft.Extensions.Diagnostics.Testing`, `Serilog.Sinks.InMemory` (or equivalent capture sink). Resolve actual versions against the feed — [research.md §9](research.md) deliberately left them unpinned rather than guessing.
- [ ] T002 Create `src/BuildingBlocks/Stepwise.BuildingBlocks.Persistence/Stepwise.BuildingBlocks.Persistence.csproj` (library, no properties — `Directory.Build.props` owns them, per the convention documented in `Stepwise.Identity.csproj`) and register it in `Stepwise.slnx`
- [ ] T003 [P] Create `tests/Stepwise.IntegrationTests/Stepwise.IntegrationTests.csproj` (xUnit v3, `OutputType` set as the other test projects do) and register it in `Stepwise.slnx`
- [ ] T004 [P] Update the project-count guard in `tests/Stepwise.ArchitectureTests/ProjectReferenceRules.cs`: `Assert.Equal(13, Projects.Count)` becomes `14` for the new building block. Leave the web-host and module counts at 3 and 9. **This breaks the build the moment T002 lands, so it is not optional and not deferrable.**
- [ ] T005 [P] Add the `identity` connection string and the `Identity:*` settings to `src/Identity/Stepwise.Identity/appsettings.json` and `appsettings.Development.json`, per the configuration table in [data-model.md](data-model.md): `Identity:Issuer`, `Identity:LicenseKey` (empty), `Identity:TokenCleanupIntervalSeconds` (3600), `Identity:AccessTokenLifetimeSeconds` (3600), `ConnectionStrings:IdentityDb`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The persistence and IdentityServer plumbing every story depends on.

**⚠️ CRITICAL**: No story phase can begin until this phase is complete.

- [ ] T006 Implement `NpgsqlDbContextExtensions` in `src/BuildingBlocks/Stepwise.BuildingBlocks.Persistence/NpgsqlDbContextExtensions.cs`: a registration helper reading `ConnectionStrings:IdentityDb`, with `EnableRetryOnFailure` and an explicit command timeout. Scope rule from [plan.md](plan.md): the building block contains only what this feature uses.
- [ ] T007 Implement `MigrationRunner` in `src/BuildingBlocks/Stepwise.BuildingBlocks.Persistence/MigrationRunner.cs`: applies pending migrations for a supplied set of `DbContext` types in order, reports per-context counts, and returns a non-zero result on failure. Output strings must match [contracts/cli.md](contracts/cli.md) exactly, including the "nothing to apply" case.
- [ ] T008 [P] Create `IdentityConfigurationDbContext` in `src/Identity/Stepwise.Identity/Data/IdentityConfigurationDbContext.cs`, deriving from Duende's `ConfigurationDbContext`, default schema `identity`, migrations history table `__ef_migrations_history_configuration`
- [ ] T009 [P] Create `IdentityOperationalDbContext` in `src/Identity/Stepwise.Identity/Data/IdentityOperationalDbContext.cs`, deriving from Duende's `PersistedGrantDbContext`, default schema `identity`, migrations history table `__ef_migrations_history_operational`
- [ ] T010 **Decide risk R-2 here and record the outcome in [research.md §5](research.md)**: attempt to add `EFCore.NamingConventions` with `UseSnakeCaseNamingConvention()` on both contexts. If it does not resolve for `net10.0`, remove it and keep Duende's default table names. Do not carry the question past this task — no requirement or test depends on identifier casing either way.
- [ ] T011 Register IdentityServer in `src/Identity/Stepwise.Identity/IdentityServerConfiguration.cs`: `AddIdentityServer` with `IssuerUri` from `Identity:Issuer`, `EmitStaticAudienceClaim = false`, licence key from `Identity:LicenseKey`, all `Raise*Events` on, key management left at the product default (feature 004 replaces it). Use **`AddEntityFrameworkConfigurationStore`** and **`AddEntityFrameworkOperationalStore`** — the older `AddConfigurationStore`/`AddOperationalStore` are `[Obsolete]` in 8.1 and `TreatWarningsAsErrors` turns that into a build failure ([research.md §2](research.md)).
- [ ] T012 Generate the initial configuration-store migration into `src/Identity/Stepwise.Identity/Data/Migrations/Configuration/`. Verify the generated migration creates the `identity` schema and that it is purely additive.
- [ ] T013 Generate the initial operational-store migration into `src/Identity/Stepwise.Identity/Data/Migrations/Operational/`. Verify it is purely additive and does not re-create the schema created by T012.
- [ ] T014 Implement `PostgresFixture` in `tests/Stepwise.IntegrationTests/Infrastructure/PostgresFixture.cs`: a `postgres:17` Testcontainers container matching the Compose file and the constitution's stated version. It must **fail loudly** when no container runtime is present — never skip, never pass vacuously (FR-038).
- [ ] T015 Implement `IdentityServerFixture` in `tests/Stepwise.IntegrationTests/Infrastructure/IdentityServerFixture.cs`: runs the real `MigrationRunner` (not a test-only migration path), seeds the fixture client/resource/scope directly into the configuration store, then builds `WebApplicationFactory` hosts for both `Stepwise.Identity` and `Stepwise.Platform.Api`
- [ ] T016 [P] Seed data in `tests/Stepwise.IntegrationTests/Infrastructure/TestConfigurationData.cs`, exactly as [data-model.md](data-model.md) specifies: client id `test-service`, secret stored **SHA-256 hashed**, allowed grant types `client_credentials` only, allowed scopes `platform.api`, access token lifetime 3600s, API resource `platform-api` owning API scope `platform.api`

**Checkpoint**: A test can start a database, migrate it, seed it and boot both hosts. Story work begins.

---

## Phase 3: User Story 1 — Discovery and published signing keys (Priority: P1)

**Goal**: A standards-compliant client configured with only the gateway's address can discover the
issuer, endpoints, grants and scopes, and fetch the public signing keys.

**Independent Test**: Start the gateway, request the discovery document and the key set over HTTP,
and assert their contents. No token and no client needed.

### Tests for User Story 1 ⚠️ write first, confirm they fail

- [ ] T017 [P] [US1] Discovery tests in `tests/Stepwise.IntegrationTests/Identity/DiscoveryTests.cs`: assert `issuer`, `token_endpoint`, `jwks_uri`, `scopes_supported` contains `platform.api`, `token_endpoint_auth_methods_supported`, and that `grant_types_supported` contains `client_credentials` and **does not** contain `authorization_code`, `implicit`, `password` or `refresh_token`. Assert the listed fields only — not the whole document, which would fail on every package upgrade for no benefit ([contracts/discovery.md](contracts/discovery.md)).
- [ ] T018 [P] [US1] JWKS tests in `tests/Stepwise.IntegrationTests/Identity/JwksTests.cs`: at least one key; every key carries `kid` and `alg`; **no key carries `d`, `p`, `q`, `dp`, `dq` or `qi`** — assert the absence of private components explicitly rather than trusting the library (FR-004)
- [ ] T019 [P] [US1] Issuer validation tests in `tests/Stepwise.UnitTests/IssuerOptionsTests.cs`: table-driven over every row of the validation table in [contracts/discovery.md](contracts/discovery.md) — accept `https://localhost:5001`; reject trailing slash, non-lowercase host, non-lowercase scheme, query, fragment, relative URI, empty and missing. Assert the failure message names the setting `Identity:Issuer` and the rule broken.

### Implementation for User Story 1

- [ ] T020 [US1] Implement `IssuerOptions` in `src/Identity/Stepwise.Identity/IssuerOptions.cs`: bound from `Identity:Issuer`, validated on start so a bad value **refuses to serve traffic**. Rule: absolute URI, lowercase scheme and host, no trailing slash, no query, no fragment. Nothing in Duende does this for us.
- [ ] T021 [US1] Wire the validated issuer into `IdentityServerConfiguration.cs` so the same value reaches `IssuerUri`, the discovery document and the `iss` claim, read once from one place (Principle IV)
- [ ] T022 [US1] Confirm discovery and JWKS endpoints are reachable unauthenticated in `src/Identity/Stepwise.Identity/Program.cs`, and that no middleware added later in this feature blocks them

**Checkpoint**: Any standards-compliant library can discover the gateway and fetch its keys.

---

## Phase 4: User Story 2 — Machine-to-machine access tokens (Priority: P1) 🎯 MVP

**Goal**: A client exchanges id and secret for a scoped access token, and the platform API accepts
it — and rejects expired, tampered and wrong-audience tokens.

**Independent Test**: Request a token over HTTP, assert the response and claims; present it to the
real `/whoami` endpoint; present damaged tokens and assert rejection.

### Tests for User Story 2 ⚠️ write first, confirm they fail

- [ ] T023 [P] [US2] Token issuance tests in `tests/Stepwise.IntegrationTests/Identity/TokenIssuanceTests.cs`: successful response shape (`access_token`, `expires_in`, `token_type`, `scope`); decoded claims `iss` (string-equal to the discovery document's `issuer`), `aud` = `platform-api`, `scope`, `client_id`, `jti` unique across two requests, `exp - iat` equal to the configured lifetime within one second; header `alg` = `RS256` and `kid` present in the JWKS; and **`sub` is absent** — a user claim in a client-credentials token is a defect, not an extra
- [ ] T024 [P] [US2] Refusal tests in `tests/Stepwise.IntegrationTests/Identity/TokenRefusalTests.cs`: one case per row of the refusals table in [contracts/token-endpoint.md](contracts/token-endpoint.md) — unknown client, wrong secret, missing credentials (`invalid_client`); disallowed scope, non-existent scope, omitted scope (`invalid_scope`); unsupported and missing grant type (`unsupported_grant_type`). Assert no token in any response and no stack trace, store name or query text in any body. Add the **all-or-nothing multi-scope case**: a request naming one held and one unheld scope returns `invalid_scope` and no partial grant.
- [ ] T025 [P] [US2] `TokenForge` helper in `tests/Stepwise.IntegrationTests/Infrastructure/TokenForge.cs`: mints an expired token and a wrong-audience token signed with the gateway's development key, and produces a tampered token by altering one payload character of a valid token
- [ ] T026 [US2] Protected endpoint tests in `tests/Stepwise.IntegrationTests/Identity/ProtectedEndpointTests.cs` (depends on T025): valid token returns `200` with `{ "clientId": "test-service", "scope": "platform.api" }`; no header, expired, tampered, unknown-key, wrong-audience and wrong-issuer each return `401`; a valid token lacking `platform.api` returns `403`. All cases drive the **real** platform API endpoint — FR-040 forbids a stand-in.

### Implementation for User Story 2

- [ ] T027 [US2] Configure the client-credentials grant and the access token lifetime in `src/Identity/Stepwise.Identity/IdentityServerConfiguration.cs`, with no other grant type enabled
- [ ] T028 [US2] Ensure the API resource `platform-api` owns the API scope `platform.api` in the seeded configuration. **`EmitStaticAudienceClaim = false` with no `ApiResource` defined produces a token with no `aud` claim at all**, which the API then rejects for reasons that look nothing like the cause ([research.md §4](research.md)).
- [ ] T029 [P] [US2] Add `Microsoft.AspNetCore.Authentication.JwtBearer` to `src/Platform/Stepwise.Platform.Api/Stepwise.Platform.Api.csproj`
- [ ] T030 [US2] Configure JWT bearer authentication and a `platform.api` scope policy in `src/Platform/Stepwise.Platform.Api/Program.cs`: authority = the gateway's issuer, audience = `platform-api`, **clock skew set explicitly to 2 minutes** (the 5-minute framework default silently extends every token's life and makes the expiry test either slow or dishonest — [contracts/protected-endpoint.md](contracts/protected-endpoint.md)), `RequireHttpsMetadata` false in Development only
- [ ] T031 [US2] Implement `GET /whoami` in `src/Platform/Stepwise.Platform.Api/WhoAmIEndpoint.cs`, returning the calling `clientId` and `scope` from the token's claims
- [ ] T032 [US2] Verify the platform API starts and serves `/health/live` and `/health/ready` with the gateway unreachable (FR-014a): JWKS is fetched lazily on first validation and retried, never demanded at startup, so the two hosts can be started in either order

**Checkpoint (MVP)**: A token is issued, signed, published, fetched and validated end to end by a
second deployable. Stop here and validate before continuing.

---

## Phase 5: User Story 3 — Configuration and operational data survive a restart (Priority: P1)

**Goal**: Configuration and operational data live in PostgreSQL under a schema the identity module
owns alone, and expired operational records are swept automatically.

**Independent Test**: Issue a token, restart with no reconfiguration, issue again. Separately, seed
an expired record and assert it is gone after the interval.

### Tests for User Story 3 ⚠️ write first, confirm they fail

- [ ] T033 [P] [US3] Restart test in `tests/Stepwise.IntegrationTests/Identity/PersistenceTests.cs`: issue a token, dispose and rebuild the host against the same database with **no re-seeding and no reconfiguration**, issue again, assert the same properties
- [ ] T034 [P] [US3] Schema ownership test in `tests/Stepwise.IntegrationTests/Identity/SchemaTests.cs`: every table created by the migrations is in the `identity` schema and nothing was created in `public`
- [ ] T035 [P] [US3] Cleanup test in `tests/Stepwise.IntegrationTests/Identity/CleanupTests.cs`: seed a `PersistedGrant` row whose expiry has already passed **directly into the store** — no request creates one in this phase — and assert it is removed once the interval elapses. Add the companion assertion: a normal client-credentials token request leaves the operational store **unchanged** (US3 scenario 6).

### Implementation for User Story 3

- [ ] T036 [US3] Enable token cleanup in `src/Identity/Stepwise.Identity/IdentityServerConfiguration.cs`: `EnableTokenCleanup = true`, interval bound from `Identity:TokenCleanupIntervalSeconds` (default 3600) so an operator can change it with no code change
- [ ] T037 [US3] Confirm cleanup is safe with two instances against one database (FR-021) — document the product's behaviour in the chapter's production-gap box if it relies on anything the reader should know
- [ ] T038 [US3] Confirm no client, scope or resource is defined anywhere in the running web host: configuration comes only from the store (FR-016). Grep the host for hard-coded client definitions as part of this task.

**Checkpoint**: Restarting changes nothing, and the data has exactly one owner.

---

## Phase 6: User Story 4 — Schema changes are an explicit step (Priority: P1)

**Goal**: One documented command applies schema changes; the web host never touches the schema and
says so clearly when it is behind.

**Independent Test**: Start against an empty database and assert readiness fails with the expected
message and that no tables were created. Run `migrate` twice and compare the schema.

### Tests for User Story 4 ⚠️ write first, confirm they fail

- [ ] T039 [P] [US4] No-schema-change test in `tests/Stepwise.IntegrationTests/Identity/MigrationTests.cs`: start the host against an **empty** database, probe readiness, then query `information_schema.tables` **and** `information_schema.schemata` and assert both are untouched. Asserting only that no migration-history table exists would miss a stray `CREATE SCHEMA` — see the note in [quickstart.md](quickstart.md). This is SC-003.
- [ ] T040 [P] [US4] Idempotence test in `tests/Stepwise.IntegrationTests/Identity/MigrationTests.cs`: run `MigrationRunner` twice; both succeed, the second reports nothing to apply, and a schema snapshot taken before and after the second run is identical (SC-007)
- [ ] T041 [P] [US4] Readiness-gate test in `tests/Stepwise.IntegrationTests/Identity/ReadinessTests.cs`: with migrations pending, readiness is `503`, `identity-migrations` is unhealthy, and **the description names the migrate command** — assert the message text, because a message nobody checks drifts the first time the command changes
- [ ] T042 [P] [US4] `seed-dev` guard test in `tests/Stepwise.UnitTests/DevelopmentSeederTests.cs`: outside Development the verb refuses, exits non-zero, and touches no database

### Implementation for User Story 4

- [ ] T043 [US4] Implement verb dispatch in `src/Identity/Stepwise.Identity/Program.cs`: `migrate` and `seed-dev` handled **before the web host is built**, each exiting with the codes in [contracts/cli.md](contracts/cli.md). The web host must contain no migration code path at all — that absence is what makes FR-022 provable rather than merely intended.
- [ ] T044 [US4] Implement `PendingMigrationsHealthCheck` in `src/BuildingBlocks/Stepwise.BuildingBlocks.Persistence/PendingMigrationsHealthCheck.cs`: compares migrations in the assembly against each context's history table; unhealthy if either differs; unhealthy (not unknown) when it cannot reach the database
- [ ] T045 [US4] Implement `DevelopmentSeeder` in `src/Identity/Stepwise.Identity/Data/DevelopmentSeeder.cs`: inserts the development client, API resource and API scope idempotently, and **refuses unless `ASPNETCORE_ENVIRONMENT` is `Development`**, with the refusal message from [contracts/cli.md](contracts/cli.md). The guard is the reason the verb is acceptable at all.

**Checkpoint**: Schema change is a step somebody takes, and the gateway proves it never takes it.

---

## Phase 7: User Story 5 — Health and observability (Priority: P2)

**Goal**: Liveness and readiness mean different things and both are right; every token request leaves
a log entry, a span and a metric, and none of them leaks a credential.

**Independent Test**: Probe both endpoints with the database up and down; make successful and failing
token requests while capturing logs, spans and metrics.

### Tests for User Story 5 ⚠️ write first, confirm they fail

- [ ] T046 [P] [US5] Health state tests in `tests/Stepwise.IntegrationTests/Identity/HealthTests.cs`: all four states from [contracts/health.md](contracts/health.md) — database up (both healthy); database down (liveness `200`, readiness `503` naming `identity-db`); process stays up throughout; readiness returns to healthy on the next probe after the database recovers, **with no restart** (SC-008)
- [ ] T047 [P] [US5] Log capture test in `tests/Stepwise.IntegrationTests/Identity/ObservabilityTests.cs`: successful and failed token requests each produce exactly one structured entry carrying `client_id`, `grant_type`, outcome and (on failure) `error`; and **no captured output contains the client secret, the token value or any key material** (SC-004)
- [ ] T048 [P] [US5] Span and metric tests in `tests/Stepwise.IntegrationTests/Identity/TelemetryTests.cs`: one span and one counter increment with a recorded duration per token request, carrying `client_id`, `grant_type` and outcome; no secret, token or key in any span attribute or metric dimension; and an unknown client id is recorded in **metric dimensions** as the single value `unknown` (FR-031a) while logs and spans may carry the submitted value
- [ ] T049 [P] [US5] Masking policy unit tests in `tests/Stepwise.UnitTests/CredentialMaskingPolicyTests.cs`: `client_secret`, `password`, `assertion` and token-bearing fields are masked wherever they appear in a destructured object

### Implementation for User Story 5

- [ ] T050 [P] [US5] Implement `CredentialMaskingPolicy` in `src/BuildingBlocks/Stepwise.BuildingBlocks.Observability/CredentialMaskingPolicy.cs` and register it in `StepwiseLogging.cs`. This is defence in depth, not the primary control: the first control is not logging the value at all. It exists because Duende's own event logging is outside our control.
- [ ] T051 [US5] Add the two readiness checks in `src/Identity/Stepwise.Identity/Program.cs`, tagged `ready` and reported separately so the payload names which failed: `identity-db` (Npgsql connectivity) and `identity-migrations` (T044). **Register nothing against the liveness tag** — the reasoning is already written into `ObservabilityExtensions` and must not be contradicted.
- [ ] T052 [US5] Add OpenTelemetry tracing to `src/BuildingBlocks/Stepwise.BuildingBlocks.Observability/ObservabilityExtensions.cs`: ASP.NET Core, HttpClient and Npgsql instrumentation, plus Duende's `ActivitySource`, with context propagation across process boundaries (FR-032)
- [ ] T053 [US5] Add OpenTelemetry metrics in the same file: ASP.NET Core instrumentation plus a feature-owned meter with a token-request counter (dimensioned by client id, grant type, outcome) and a token endpoint duration measure, applying the `unknown` cardinality rule from T048
- [ ] T054 [US5] Emit the per-request log entry, span attributes and metric values from the IdentityServer event sink wired in T011, in `src/Identity/Stepwise.Identity/IdentityServerConfiguration.cs`
- [ ] T055 [US5] **Delete the Phase 0 deferral comment** in `src/BuildingBlocks/Stepwise.BuildingBlocks.Observability/ObservabilityExtensions.cs` that says traces and metrics are out of scope. This feature discharges that recorded obligation; leaving the comment would make the file lie about its own contents.

**Checkpoint**: An operator can tell alive from ready, and can follow or count any token request.

---

## Phase 8: User Story 6 — A learner can try it by hand (Priority: P3)

**Goal**: From a clean clone, a reader gets a token and spends it in under five minutes, and
understands every claim they see.

**Independent Test**: Follow the chapter from a clean clone and time it.

### Tests for User Story 6 ⚠️ write first, confirm they fail

- [ ] T056 [US6] Request-file test in `tests/Stepwise.IntegrationTests/Identity/RequestFileTests.cs`: execute the requests committed in `requests/identity.http` against the running hosts so the documented learner path cannot rot silently (FR-033)

### Implementation for User Story 6

- [ ] T057 [P] [US6] Create `requests/identity.http`: discovery, JWKS, token request, **and a call to `/whoami` with the returned token**. The secret comes from an environment variable, never committed in usable form.
- [ ] T058 [P] [US6] Write `docs/guide/01-identity-gateway.md` following the seven-section outline in [quickstart.md](quickstart.md), including a Mermaid sequence diagram of the client-credentials flow, a decoded token with every claim explained (including the absent `sub`), and the **"how the production system differs" box** required by Principle I — development signing key, absent licence, dev-only client seeding, no revocation, no rate limiting, no tenants
- [ ] T059 [P] [US6] Write `docs/adr/0004-token-server.md`, claiming the reserved number. State the licence obligation and **cite the licensing page rather than paraphrasing a revenue threshold that can move** ([research.md §3](research.md)). Argue OpenIddict fairly as the rejected alternative — the template asks for one real alternative, not four strawmen.
- [ ] T060 [P] [US6] Write `docs/adr/0008-migrations-as-an-explicit-step.md`. **0008, not the 0009 named in the original brief** — settled during clarification so the ADR index's "assigned in order, never reused" rule holds with no gap to explain. Roadmap column reads "—": this decision was taken during the feature, not before Phase 0.
- [ ] T061 [US6] Update `docs/adr/index.md`: add rows for 0004 and 0008, change 0004 from **Reserved** to Accepted, and rewrite the Numbering section, which currently explains 0004 as reserved and would otherwise contradict the table above it
- [ ] T062 [P] [US6] Update `docs/CONTEXT.md` with the terms FR-037 requires — Issuer, Discovery document, JWKS, Client, API scope, API resource, Identity resource, Configuration store, Operational store, Grant, Migration — and **remove the provisional marker from Identity gateway**, which this phase built
- [ ] T063 [US6] Add the chapter and both ADRs to `nav` in `mkdocs.yml`. The docs job builds with `--strict`, so a missing nav entry or a broken link fails CI.
- [ ] T064 [P] [US6] Update `README.md`: a "Run the identity gateway" section with the three commands from [quickstart.md](quickstart.md), and the **container-runtime prerequisite** — feature 001 did not need one and the README does not mention it, but the integration tests now do
- [ ] T065 [P] [US6] Update `docs/roadmap.md`: move "Where we are" to Phase 1 and link the new chapter

**Checkpoint**: A reader can do the whole thing by hand and knows what they are looking at.

---

## Phase 9: Polish & Cross-Cutting Concerns

- [ ] T066 Verify `deploy/docker-compose.yml` needs no change: identity takes a **schema** in the existing database, not a database of its own. Add nothing unless a test proves it is needed — and if a separate database turns out to be needed, that is a change to the Compose file and to [plan.md](plan.md)'s structure section, not a silent edit.
- [ ] T067 Run the full suite with `dotnet test Stepwise.slnx` and confirm `scripts/assert-tests-ran.ps1` still passes — the new project must actually be discovered, not silently absent
- [ ] T068 Verify `dotnet format Stepwise.slnx --verify-no-changes` passes; CI fails on style drift
- [ ] T069 Walk [quickstart.md](quickstart.md) end to end from a clean clone and **time it against SC-002's five minutes**. If it does not fit, the fix is the documented path, not the success criterion.
- [ ] T070 Confirm every deliberate-failure case in [quickstart.md](quickstart.md) behaves as documented: pending migrations, database stopped mid-run, trailing-slash issuer, altered token
- [ ] T071 Re-read the spec's success criteria SC-001 to SC-009 against the delivered tests and confirm each has a test that would fail if the criterion were violated

---

## Dependencies & Execution Order

### Phase dependencies

- **Phase 1 (Setup)**: no dependencies
- **Phase 2 (Foundational)**: depends on Phase 1 — **blocks every story**
- **Phase 3 (US1)**, **Phase 4 (US2)**: depend on Phase 2. US2's protected-endpoint work depends on US1 only in that the API discovers the issuer; the token tests do not need US1's validation task.
- **Phase 5 (US3)**: depends on Phase 2. Its restart test needs a working token, so in practice it follows Phase 4.
- **Phase 6 (US4)**: depends on Phase 2. T044 (health check) is consumed by Phase 7's T051.
- **Phase 7 (US5)**: depends on Phase 2; T051 depends on T044 in Phase 6.
- **Phase 8 (US6)**: depends on everything it documents — genuinely last.
- **Phase 9 (Polish)**: depends on all of the above.

### Critical cross-phase edges

| Task | Depends on | Why |
|---|---|---|
| T004 | T002 | The count guard breaks the build the moment the project exists |
| T012, T013 | T008, T009, T010 | Migrations are generated from the contexts, and the naming decision changes the generated SQL |
| T015 | T007, T012, T013 | The fixture runs the real runner against real migrations |
| T026 | T025, T031 | Needs both the forged tokens and the real endpoint |
| T028 | T016 | The resource must own the scope, or tokens carry no `aud` |
| T051 | T044 | Readiness registers the pending-migrations check |
| T056 | T057 | The test executes the file |
| T061 | T059, T060 | The index links records that must exist |
| T063 | T058, T059, T060 | `--strict` fails on a nav entry pointing at a missing page |

### Parallel opportunities

- **Phase 1**: T003, T004 and T005 in parallel after T002
- **Phase 2**: T008 and T009 in parallel; T016 alongside T014
- **Within each story**: all tests marked [P] in parallel — they are the fastest thing to fan out and the thing most worth having early
- **Phase 8**: T057, T058, T059, T060, T062, T064 and T065 are all different files; T061 and T063 must follow them

---

## Parallel Example: User Story 2

```bash
# Tests first — all different files, all expected to fail:
Task: "Token issuance tests in tests/Stepwise.IntegrationTests/Identity/TokenIssuanceTests.cs"
Task: "Refusal tests in tests/Stepwise.IntegrationTests/Identity/TokenRefusalTests.cs"
Task: "TokenForge helper in tests/Stepwise.IntegrationTests/Infrastructure/TokenForge.cs"

# Then implementation, where files allow:
Task: "Add JwtBearer package to src/Platform/Stepwise.Platform.Api/Stepwise.Platform.Api.csproj"
Task: "Configure client-credentials grant in src/Identity/Stepwise.Identity/IdentityServerConfiguration.cs"
```

---

## Implementation Strategy

### MVP scope

**Phases 1, 2, 3 and 4** — setup, foundation, discovery, and tokens validated by a real consumer.
That is the smallest increment that proves the feature's claim end to end, and it is where to stop
and validate. US1 alone is not the MVP here: a discovery document with no token behind it
demonstrates nothing a reader would believe.

### Incremental delivery

1. Phases 1–2 → foundation ready, nothing demonstrable yet
2. Phase 3 → a conformant provider a library can read
3. Phase 4 → **MVP**: a token, issued and spent. Stop and validate.
4. Phase 5 → it survives a restart
5. Phase 6 → it is deployable, because schema change is a step
6. Phase 7 → it is operable
7. Phase 8 → it is teachable, which is what the constitution says "done" means
8. Phase 9 → verified against the success criteria

### Notes

- Tests before implementation is a merge gate here, not a preference (Principle VII)
- `[P]` means different files and no incomplete dependency
- Commit after each task or logical group
- Three tasks exist only to stop something lying: T004 (the count guard), T055 (the stale deferral
  comment) and T061 (the ADR index's reserved-number text). None is cosmetic — each is a statement
  in the repository that becomes false the moment this feature lands.

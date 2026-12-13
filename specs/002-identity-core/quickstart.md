# Quickstart & Validation: Identity Gateway Core

**Feature**: 002-identity-core | **Date**: 2026-12-09

How to prove this feature works, by hand and automatically. The by-hand path is also the path the
chapter documents, so it is under test twice: once by the suite, and once every time a reader
follows it. SC-002 gives it a five-minute budget from a clean clone.

---

## Prerequisites

| Requirement | Note |
|---|---|
| .NET SDK 10.0.101+ | Pinned by `global.json` |
| A container runtime (Docker or Podman) | **New in this feature.** Needed for the local database *and* for the integration tests. Feature 001 did not need one; the README must now say so. |
| Nothing else | No licence key. The gateway runs unlicensed and logs a warning saying so — that warning is expected and is explained in the chapter. |

---

## By hand: token in three commands

```bash
# 1. Start the local dependencies (PostgreSQL, Seq)
docker compose -f deploy/docker-compose.yml up -d

# 2. Create the schema, then the development client
dotnet run --project src/Identity/Stepwise.Identity -- migrate
dotnet run --project src/Identity/Stepwise.Identity -- seed-dev

# 3. Run the two hosts (separate terminals)
dotnet run --project src/Identity/Stepwise.Identity
dotnet run --project src/Platform/Stepwise.Platform.Api
```

Then run the requests in `requests/identity.http` in order. The client secret comes from an
environment variable, so no secret is committed in a usable form.

| Step | Request | Expect |
|---|---|---|
| 1 | `GET {issuer}/.well-known/openid-configuration` | `issuer` matches configuration exactly; `grant_types_supported` contains `client_credentials` |
| 2 | `GET` the `jwks_uri` from step 1 | At least one key, each with `kid` and `alg`, no private components |
| 3 | `POST {issuer}/connect/token` | An access token; paste it into a JWT decoder and read `iss`, `aud`, `scope`, `client_id`, `exp` — and notice there is no `sub` |
| 4 | `GET {platform-api}/whoami` with that token | `{ "clientId": "test-service", "scope": "platform.api" }` |

**Deliberate failures worth trying**, each explained in the chapter:

| Try | Expect |
|---|---|
| Start the gateway before step 2's `migrate` | `/health/ready` returns `503` naming the migrate command; `/health/live` still `200`; the database still has no tables |
| Run `migrate` twice | Second run reports "nothing to apply" and exits `0` |
| Stop PostgreSQL while the gateway runs | Readiness `503`, liveness `200`, process alive; restart the database and readiness recovers with no restart |
| Set `Identity:Issuer` to `https://localhost:5001/` | The gateway refuses to start and names the setting and the trailing slash |
| Call `/whoami` with the token's last character changed | `401` |

---

## Automatically: the test suite

```bash
dotnet test Stepwise.slnx
```

The integration tests start a `postgres:17` container, run the real `MigrationRunner`, seed, and
drive both hosts through `WebApplicationFactory`. They fail — they do not skip — when no container
runtime is available.

### Coverage map

| Spec item | Test |
|---|---|
| FR-001 – FR-005, SC-001 | `DiscoveryTests`, `JwksTests` |
| FR-006 | `IssuerOptionsTests` (unit, table-driven over the cases in [contracts/discovery.md](contracts/discovery.md)) |
| FR-007 – FR-013 | `TokenIssuanceTests`, `TokenRefusalTests` |
| FR-014, FR-015, FR-040, SC-006 | `ProtectedEndpointTests` — valid, expired, tampered, wrong-audience, insufficient-scope, against the **real** endpoint |
| FR-016 – FR-019, SC-005 | `PersistenceTests` — restart keeps configuration; all tables are in `identity` |
| FR-020, FR-021 | `PersistenceTests` — a seeded expired grant is swept; a normal token request writes no grant |
| FR-022 – FR-025, SC-003, SC-007 | `MigrationTests` — startup changes no schema; migrate is idempotent; readiness names the command |
| FR-027 – FR-029, SC-008 | `HealthTests` — four states across database up/down |
| FR-030 – FR-031b, SC-004, SC-004a | `ObservabilityTests` — log, span and metric per request; no secret or token in any of them; unknown client id recorded as `unknown` |
| FR-033 | A test executes the committed `.http` file's requests against the running hosts, so the learner path cannot rot silently |
| Architecture | `ProjectReferenceRulesTests` project count 13 → **14** |

### The test that is easiest to write wrongly

`SC-003` — "startup performs no schema change". Asserting that the gateway *starts* proves nothing;
the assertion has to be against the database. Start the host against an empty database, probe
readiness, then query `information_schema.tables` and `information_schema.schemata` and assert both
are untouched. Checking only for an absent migration-history table would miss a stray `CREATE
SCHEMA`.

---

## Chapter outline (`docs/guide/01-identity-gateway.md`)

Required by FR-034; listed here so the docs task has a target rather than a theme.

1. **What an identity gateway is** — and what it is not. Why a separate deployable rather than login
   code in each application.
2. **The building blocks** — issuer, discovery, JWKS, clients, scopes, API resources, grant types.
   Each introduced where the reader meets it in the four requests above, not as a glossary dump.
3. **Why client credentials first** — no user, no browser, no session: the smallest flow that proves
   the whole chain. A Mermaid sequence diagram of the four steps.
4. **Configuration vs operational stores** — what each holds, why they are separate contexts, and
   why the operational table is empty in this phase and which Phase 2 flows fill it.
5. **Migrations as a step** — the failure mode of startup migration, what readiness says instead,
   and a pointer to ADR-0008.
6. **Reading a token** — a decoded example, every claim explained, including the absent `sub`.
7. **How the production system differs** — the box Principle I requires. At minimum: the development
   signing key (feature 004), the absent licence and when one is required, clients defined by a
   dev-only command rather than configuration (feature 003), no revocation because tokens are
   self-contained, no rate limiting or lockout (Phase 8), and no tenants (Phase 2).

### Documentation changes beyond the chapter

| File | Change |
|---|---|
| `docs/adr/0004-token-server.md` | New. Claims the reserved number; cites the licensing page rather than paraphrasing the threshold; argues OpenIddict fairly as the rejected alternative. |
| `docs/adr/0008-migrations-as-an-explicit-step.md` | New. |
| `docs/adr/index.md` | Add both rows; change ADR-0004 from **Reserved** to Accepted; update the Numbering section, which currently explains 0004 as reserved. |
| `mkdocs.yml` | Add the chapter and both ADRs to `nav`. The docs job builds with `--strict`, so a missing nav entry or broken link fails CI. |
| `docs/CONTEXT.md` | Add: Issuer, Discovery document, JWKS, Client, API scope, API resource, Identity resource, Configuration store, Operational store, Grant, Migration. Mark **Identity gateway** no longer provisional — this phase built it. |
| `README.md` | "Run the identity gateway" section (the three commands above) and the new container-runtime prerequisite. |
| `docs/roadmap.md` | Move "Where we are" to Phase 1; link the chapter. |

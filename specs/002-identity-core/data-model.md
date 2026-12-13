# Phase 1 Data Model: Identity Gateway Core

**Feature**: 002-identity-core | **Date**: 2026-12-09

Two contexts, one schema. Most of the tables are Duende IdentityServer's own: this feature does not
design an identity schema, it adopts one and confines it. What follows is therefore a map of what
arrives, what this feature actually uses, and the rules that are ours rather than the product's.

---

## Schema ownership

| Property | Value |
|---|---|
| Schema | `identity` |
| Owner | The identity gateway (`Stepwise.Identity`), exclusively |
| Created by | The configuration migration, not by hand and not at startup |
| Read or written by any other module | Never — Principle III, enforced by review and by the one-schema-per-module rule |
| Tenant dimension | None. No table here has a tenant column until Phase 2. |

The schema is the unit of ownership. The platform API talks to the gateway over HTTP and holds no
connection to this schema; it has no database of its own in this feature at all.

---

## Context 1 — Configuration store

**`IdentityConfigurationDbContext`**, derived from Duende's `ConfigurationDbContext`. Holds what the
gateway *is configured to do*: who may ask for a token and for what. Changed by deployment, not by
traffic.

| Entity | Purpose | Used in this feature |
|---|---|---|
| `Client` | A caller: id, hashed secrets, allowed grant types, allowed scopes, token lifetime | **Yes** — one row, `test-service` |
| `ClientSecret` | Hashed secret belonging to a client | **Yes** — one row, SHA-256 of a committed development value |
| `ClientGrantType` | Which grants a client may use | **Yes** — `client_credentials` only |
| `ClientScope` | Which scopes a client may request | **Yes** — `platform.api` |
| `ApiResource` | A protected service; its name becomes the token audience | **Yes** — one row, `platform-api` |
| `ApiResourceScope` | Links a resource to the scopes it owns | **Yes** — `platform-api` → `platform.api` |
| `ApiScope` | A named permission a client can request | **Yes** — one row, `platform.api` |
| `IdentityResource` | Claims about a *user* (`openid`, `profile`, …) | **No** — there are no users until Phase 2. The tables exist; they stay empty. |
| `ClientRedirectUri`, `ClientCorsOrigin`, `ClientPostLogoutRedirectUri` | Browser-flow configuration | **No** — no browser flow here |
| `IdentityProvider` | External/federated providers | **No** — Phase 2 |

**The empty tables are not a defect.** They arrive with the product's schema and they are part of
the lesson: the chapter points at `IdentityResource` and says "this is where the next phase starts".

### Seeded configuration (development and tests only)

| Field | Value |
|---|---|
| Client id | `test-service` |
| Client name | Stepwise test service |
| Secret | A committed, clearly-marked development value, stored SHA-256 hashed |
| Allowed grant types | `client_credentials` |
| Allowed scopes | `platform.api` |
| Access token lifetime | 3600 seconds (configurable; the spec's assumed default) |
| API resource | `platform-api` — owns `platform.api`; its name is the `aud` claim |
| API scope | `platform.api` |

Written by the integration-test fixture and by the `seed-dev` verb. **Never** by the web host.

---

## Context 2 — Operational store

**`IdentityOperationalDbContext`**, derived from Duende's `PersistedGrantDbContext`. Holds what the
gateway *has done*: records created by traffic, each with an expiry.

| Entity | Purpose | Written in this feature |
|---|---|---|
| `PersistedGrant` | Authorization codes, refresh tokens, reference tokens, consents | **No** — see below |
| `DeviceFlowCodes` | Device authorization flow state | **No** — flow not enabled |
| `Key` | Signing keys under automatic key management | **Possibly** — the product's default key management may persist a development key here. Feature 004 owns this deliberately; this feature neither relies on it nor prevents it. |
| `ServerSideSession` | Server-side user sessions | **No** — no users, no sessions |

### Why `PersistedGrant` stays empty, and why the table ships anyway

The client-credentials grant issuing a self-contained JWT persists nothing: there is no code to
redeem, no refresh token to store, no consent to remember, and the token is validated by signature
rather than by lookup. In normal use this table has zero rows for the whole of Phase 1, and a test
asserts exactly that (US3, scenario 6).

The table, its migration and the cleanup job ship now regardless, for three reasons: the schema
belongs with the rest of the identity schema and splitting it across features would mean two
migrations where one will do; the cleanup job is configuration the operator needs to understand
before there is data to lose; and Phase 2's authorization-code and refresh-token flows fill it on
their first request. The chapter states this plainly rather than letting a reader discover an empty
table and assume something is broken.

**Cleanup** removes rows whose expiry has passed, on an interval from configuration
(`Identity:TokenCleanupIntervalSeconds`, default 3600). Because no request creates such a row here,
the behaviour is proven by seeding an already-expired row directly (FR-020).

---

## Migration history

| Context | History table | Migrations in this feature |
|---|---|---|
| Configuration | `identity.__ef_migrations_history_configuration` | One, initial |
| Operational | `identity.__ef_migrations_history_operational` | One, initial |

Separate history tables per context are what keep the two migration sets independent; a shared table
would make the ordering between them implicit. Both migrations are purely additive — they create a
schema and tables and alter nothing — which is what makes the rollback path "deploy the previous
version and leave the tables inert".

Readiness compares the migrations present in the assembly against the rows in these tables. Any
difference in either context means **unready**, with a message naming the `migrate` command.

---

## Application configuration (not persisted, but part of the contract)

| Key | Meaning | Default | Validated at startup |
|---|---|---|---|
| `Identity:Issuer` | The issuer identifier, published and claimed verbatim | none — required | **Yes**: absolute URI, lowercase scheme and host, no trailing slash, no query, no fragment. Invalid ⇒ the process refuses to serve traffic (FR-006). |
| `Identity:LicenseKey` | Duende licence key | empty | No — empty is valid and means unlicensed development mode |
| `Identity:TokenCleanupIntervalSeconds` | Operational cleanup interval | 3600 | Positive integer |
| `Identity:AccessTokenLifetimeSeconds` | Issued token lifetime | 3600 | Positive integer |
| `ConnectionStrings:IdentityDb` | PostgreSQL connection string | none — required | Presence only; reachability is a readiness concern, not a startup one |

The issuer is the only setting with a hard startup gate, and the asymmetry is deliberate: a
malformed issuer can never become correct on its own, while an unreachable database can. The chapter
makes that distinction explicitly.

---

## Entity relationships

```text
ApiResource (platform-api)
    │  owns (ApiResourceScope)
    ▼
ApiScope (platform.api)
    ▲
    │  may request (ClientScope)
Client (test-service) ──┬── ClientSecret (hashed)
                        └── ClientGrantType (client_credentials)

Access token  ──issued for──▶ ApiScope
              ──audience────▶ ApiResource.Name
              ──issuer──────▶ Identity:Issuer  (verbatim)
              ──client_id───▶ Client.ClientId
```

The arrow that matters most is `aud ← ApiResource.Name`. It is the one that goes missing when
`EmitStaticAudienceClaim` is false and no resource is defined, and the resulting token is rejected
by a correctly configured API for reasons that look nothing like the cause.

---

## State and lifecycle

Nothing in this feature has a state machine. Configuration rows are created by seeding or migration
and then read. Operational rows, when a later phase creates them, have exactly one transition:
*live* → *expired* → *removed by cleanup*. Access tokens are not stored and therefore cannot be
revoked in this feature — a point the chapter's "how production differs" box should make, since
revocation is the first thing an operator asks for and self-contained tokens are the reason the
answer is "not yet".

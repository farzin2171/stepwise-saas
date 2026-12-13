# Feature Specification: Identity Gateway Core

**Feature Branch**: `002-identity-core`

**Created**: 2026-12-09

**Status**: Draft

**Input**: User description: "Identity Gateway core for Stepwise SaaS (feature 002-identity-core, Phase 1) — turn the empty identity host from Phase 0 into a working OpenID Connect / OAuth 2.0 token server whose configuration and operational data live in a relational database, delivering machine-to-machine (client credentials) access only. No interactive login, no users, no tenants."

## Overview

Phase 0 left the repository with an identity gateway that starts, answers a liveness probe, and
does nothing else. This feature makes it a **token server**: it publishes a standards-compliant
discovery document and a set of signing keys, issues signed access tokens to machine clients that
present a client id and secret, and keeps both its configuration (which clients exist, which
scopes and protected resources exist) and its operational data (the grants it has issued) in a
durable store rather than in process memory.

The feature deliberately delivers **one grant type only** — client credentials, the
machine-to-machine flow. That is enough to prove the whole chain end to end: a token is issued,
signed, published, fetched by an independent API, and validated — without introducing users, login
screens, sessions, or tenants, all of which belong to Phase 2. A reader finishing this chapter has
a real OpenID Connect provider they can point any standards-compliant library at.

The feature also makes the platform API — the second of the repository's three deployables, created
empty in Phase 0 — into a **token consumer**: it gains one protected endpoint that accepts the
gateway's tokens and reports which client and scope called it. That endpoint is what turns an
issued token from a string to inspect into something a reader can actually spend, and it is the
same surface Phase 3's portal will call.

**Audiences**

- **Learner** — runs the gateway locally, reads its discovery document, obtains a token by hand,
  and decodes it to see its claims.
- **Platform service (machine client)** — a non-interactive workload that exchanges credentials for
  an access token in order to call another service.
- **API developer** — protects their own API by trusting tokens the gateway issues, configuring
  nothing but the gateway's address.
- **Operator** — deploys the gateway, applies its database schema changes, and judges from health
  endpoints and telemetry whether it is serving traffic correctly.

## Clarifications

### Session 2026-12-09

- Q: A client-credentials-only gateway issuing self-contained tokens writes nothing to the
  operational store, so what should this feature do about that store and its cleanup? → A: Build
  the operational store, its schema and the cleanup job now, and prove cleanup by seeding an
  already-expired record directly in the store. The chapter states that the table stays empty in
  Phase 1 and names the Phase 2 flows that will fill it.
- Q: What should happen when the configured issuer differs from the address callers use — trailing
  slash or letter case? → A: Validate and refuse. The issuer must be a well-formed absolute address
  with a lowercase scheme and host and no trailing slash; anything else fails validation at startup
  with a message naming the setting, and the process does not serve traffic. The accepted value is
  then published and claimed verbatim, with no per-request normalisation.
- Q: Should the protected API that proves token validation be a test-only fixture or a real service
  a learner can call? → A: A real deployable. The platform API already named in the roadmap gains a
  single protected endpoint that echoes the calling client and scope; it runs locally alongside the
  gateway, the committed request files call it, and the same integration tests drive it.
- Q: The constitution requires metrics as well as logs and traces, but the spec covered only the
  latter two — emit metrics now or defer them? → A: Emit them now, minimally: a count of token
  requests broken down by client, grant type and outcome, plus a duration measure for the token
  endpoint, over the standard telemetry protocol. No dashboards, no alerting and no collector
  deployment in this feature — only the instruments and a test that they fire.
- Q: Which number should the migrations decision record take, given that the ADR index leaves 0008
  unallocated and nothing reserves 0009? → A: 0008, the next free number, rather than the 0009 named
  in the original brief. This feature's two records are ADR-0004 (token server) and ADR-0008
  (migrations as an explicit step), and the index's "assigned in order, never reused" rule holds
  with no gap to explain.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Discovery and published signing keys (Priority: P1)

An API developer points a standards-compliant client library at the gateway's base address. The
library reads the gateway's discovery document from the standard well-known location, learns the
issuer identifier, the token endpoint, the key-set location, and which grant types and scopes the
gateway supports, then fetches the public signing keys from that key-set location. Nothing about
the gateway has to be hard-coded or configured by hand beyond its address.

**Why this priority**: Everything else in the feature is only usable if it is discoverable.
Discovery and the published key set are what make the gateway a standards-compliant provider rather
than a bespoke token endpoint, and they are the contract every later phase depends on.

**Independent Test**: Start the gateway, request the discovery document and the key set over HTTP,
and assert their contents — no token and no client are needed. Delivers value on its own: a
consumer can already confirm the gateway is a conformant provider.

**Acceptance Scenarios**:

1. **Given** a running gateway, **When** the discovery document is requested from the standard
   well-known location, **Then** the response is successful and states the issuer identifier, the
   token endpoint address, the key-set address, the supported grant types (including client
   credentials) and the supported scopes.
2. **Given** a running gateway, **When** the key-set address named in the discovery document is
   requested, **Then** the response contains at least one public signing key, including its key
   identifier and algorithm, and contains no private key material.
3. **Given** an issuer identifier supplied by configuration, **When** a token is issued, **Then**
   the token's issuer claim is character-for-character identical to the issuer value published in
   the discovery document.
4. **Given** a standards-compliant client library configured only with the gateway's base address,
   **When** it performs its own discovery, **Then** it completes without custom code or manual
   overrides.

---

### User Story 2 - Machine-to-machine access tokens (Priority: P1)

A platform service presents its client id, its client secret, and the scope it wants. The gateway
authenticates the client, checks that the requested scope is one the client is allowed, and returns
a short-lived, signed access token carrying the issuer, the intended audience, the granted scope,
the client id and an expiry. The service sends that token to the platform API's protected endpoint,
which accepts it and reports back which client and scope called; the same endpoint rejects a token
that has expired, has been tampered with, or was issued for a different audience.

**Why this priority**: This is the feature's reason to exist — the proof that tokens are issued,
signed, published and independently validated. Without it the gateway is a discovery document with
nothing behind it.

**Independent Test**: With one client defined, request a token over HTTP and assert the response
and the token's claims; then present that token to the platform API's protected endpoint and assert
acceptance,
and present damaged tokens and assert rejection. Needs no user, no browser and no tenant.

**Acceptance Scenarios**:

1. **Given** a known client with a correct secret requesting a scope it is allowed, **When** it
   calls the token endpoint using the client-credentials grant, **Then** it receives a successful
   response containing an access token, its token type and its remaining lifetime.
2. **Given** such a token, **When** its contents are inspected, **Then** it carries the configured
   issuer, the audience of the protected resource the scope belongs to, the granted scope, the
   requesting client's id, and issued-at and expiry times consistent with the configured lifetime.
3. **Given** an unknown client id, **When** a token is requested, **Then** the response is the
   standard OAuth error for an invalid client, no token is returned, and the failure is recorded in
   the logs without the submitted secret appearing anywhere in them.
4. **Given** a known client with an incorrect secret, **When** a token is requested, **Then** the
   response is the standard OAuth error for an invalid client, no token is returned, and no secret
   value is logged.
5. **Given** a known client with a correct secret requesting a scope it is **not** allowed, **When**
   a token is requested, **Then** the response is the standard OAuth error for an invalid scope and
   no token is returned.
6. **Given** the platform API's protected endpoint, configured only with the gateway's address and
   its own expected audience, **When** it receives a valid, unexpired token for that audience,
   **Then** the request is authorized and the calling client and granted scope are returned.
7. **Given** that same endpoint, **When** it receives a token that has expired, whose signature
   or payload has been altered, or whose audience is a different resource, **Then** the request is
   rejected as unauthorized and no protected data is returned.

---

### User Story 3 - Configuration and operational data survive a restart (Priority: P1)

An operator restarts the gateway — or starts a second copy of it — and the clients, scopes and
protected resources it knows about are unchanged, because they were never held in process memory.
The operational store — where the gateway records the grants it issues — is built, migrated and
swept on a schedule the operator can configure, so that records past their expiry are removed
without operator action. In this phase that store stays empty in normal use: the client-credentials
grant with a self-contained token creates no grant record. The store is delivered now because the
schema, the cleanup job and the migration belong with the rest of the identity schema, and Phase 2's
interactive flows are what will fill it.

**Why this priority**: An in-memory token server cannot be restarted, scaled, or deployed, and
every later phase (tenants, federated providers, cloud deployment) assumes durable stores. Doing it
now is what makes Phase 1 a real deployable rather than a demonstration.

**Independent Test**: Issue a token, stop the gateway, start it again with no configuration step,
and issue a token again with the same client. Separately, seed an already-expired record directly
into the operational store and assert it is gone after the cleanup interval has elapsed.

**Acceptance Scenarios**:

1. **Given** a gateway that has issued a token for a client, **When** the process is stopped and
   started again with no reconfiguration and no re-seeding, **Then** the same client obtains a token
   with the same properties.
2. **Given** the gateway's data store, **When** its contents are examined, **Then** all identity
   data lives in a schema owned solely by the identity module and no other module's data shares it.
3. **Given** configuration data and operational data, **When** they are examined, **Then** they are
   kept as two separate concerns, so that configuration can later be loaded from another source
   (feature 003) without disturbing operational records.
4. **Given** a record seeded directly into the operational store whose expiry has already passed,
   and a configured cleanup interval, **When** that interval elapses, **Then** the record is removed
   automatically without operator action.
5. **Given** the cleanup interval, **When** an operator changes it in configuration, **Then** the
   new interval takes effect on the next start with no code change.
6. **Given** a normal client-credentials token request in this phase, **When** the operational store
   is examined afterwards, **Then** it is unchanged — no grant record is written — and the chapter
   explains why and names the Phase 2 flows that will write one.

---

### User Story 4 - Schema changes are an explicit, separate step (Priority: P1)

An operator applies database schema changes by running one documented command. Starting the gateway
never changes the schema: if the database is empty or behind the version the application expects,
the gateway starts, reports itself **not ready**, and says in plain words that migrations must be
run — it does not quietly create or alter tables. The same command is what runs locally, in
continuous integration, and later as a deployment job.

**Why this priority**: Automatic schema creation at startup is the single most common way a teaching
project becomes undeployable: it is unsafe with more than one instance, it hides what changed, and
it cannot be reviewed or rolled back. Establishing the explicit step in the first feature that owns
tables sets the pattern for every module after it.

**Independent Test**: Point the gateway at an empty database, start it, and assert that readiness
fails with the expected message and that no tables were created. Then run the migrate command twice
and assert both runs succeed and the schema is identical afterwards.

**Acceptance Scenarios**:

1. **Given** an empty database, **When** the gateway starts, **Then** the process starts and stays
   up, liveness reports healthy, readiness reports unhealthy, and the readiness detail names the
   migrate command the operator must run.
2. **Given** an empty database, **When** the gateway has started and been probed, **Then** no table,
   schema object or migration-history row has been created by the application.
3. **Given** a database whose schema is behind the version the application expects, **When** the
   gateway starts, **Then** readiness is unhealthy with the same guidance and the schema is left
   untouched.
4. **Given** an empty database, **When** the migrate command is run, **Then** it completes
   successfully and the gateway subsequently reports ready.
5. **Given** an already-migrated database, **When** the migrate command is run a second time,
   **Then** it completes successfully, reports that there was nothing to apply, and changes nothing.
6. **Given** the same command, **When** it is invoked locally and in the automated pipeline,
   **Then** it is the identical command with no environment-specific variant.

---

### User Story 5 - Health and observability for a token request (Priority: P2)

An operator can tell at a glance whether the gateway's process is alive and, separately, whether it
is able to serve traffic. When a token request arrives, it leaves a structured log entry, a trace
span and a metric reading naming the client, the grant type and the outcome — enough to answer "did
this service get its token, and if not why", and enough to see the rate of refusals rise without
reading any individual log line. Neither the submitted secret nor the issued token ever appears in
any of those records.

**Why this priority**: The constitution requires observability from the first phase, and a token
server that cannot explain a refusal is unoperable. It is P2 rather than P1 only because the token
chain in stories 1–4 can be demonstrated and tested without it.

**Independent Test**: Probe both health endpoints with the database available and unavailable and
assert the four resulting states; then make successful and failing token requests while capturing
log output, emitted spans and metric readings, and assert both the required fields and the absence
of forbidden values.

**Acceptance Scenarios**:

1. **Given** a running gateway whose database is reachable, **When** liveness and readiness are
   probed, **Then** both report healthy.
2. **Given** a running gateway whose database is unreachable, **When** liveness and readiness are
   probed, **Then** liveness reports healthy and readiness reports unhealthy with a reason naming
   the data store.
3. **Given** a successful token request, **When** the captured log output, traces and metrics are
   examined, **Then** there is one structured entry, one span and one counter increment carrying the
   client id, the grant type and a success outcome, a duration was recorded, and none of them
   contains the client secret or the token value.
4. **Given** a failed token request, **When** the captured log output, traces and metrics are
   examined, **Then** there is one structured entry, one span and one counter increment carrying the
   client id (where one was supplied), the grant type and the failure reason, and none of them
   contains the submitted secret.
5. **Given** a token request naming a client id that does not exist, **When** the metrics are
   examined, **Then** the increment is recorded against a single catch-all client dimension rather
   than against the submitted value, so unknown names cannot multiply metric series.

---

### User Story 6 - A learner can try it by hand (Priority: P3)

A learner who has just cloned the repository follows the chapter, starts the local dependencies and
the gateway, runs the migrate command, and then — using request files committed in the repository —
fetches the discovery document, obtains a token, and calls the platform API's protected endpoint
with it — without writing any code. They decode the token and read its claims against the
explanation in the chapter, and they see the API report back the client and scope the token carried.

**Why this priority**: It is the teaching deliverable rather than a runtime capability, so it cannot
block the others; but under the Teaching First principle the feature is not done without it.

**Independent Test**: From a clean clone, follow the chapter's steps and the committed request files
and confirm a token is returned, timing the attempt.

**Acceptance Scenarios**:

1. **Given** a clean clone and the documented prerequisites, **When** a learner follows the chapter
   in order, **Then** they obtain an access token in under five minutes of elapsed time.
2. **Given** the committed request files, **When** they are executed against the locally running
   services, **Then** one returns the discovery document, one returns an access token, and one
   calls the platform API's protected endpoint with that token and receives the calling client and
   scope back — with no editing required beyond the documented local defaults.
3. **Given** an obtained token, **When** the learner decodes it as the chapter describes, **Then**
   every claim they see is explained in the chapter.

---

### Edge Cases

- **Database unreachable when the gateway starts.** The process must start rather than crash-loop:
  liveness reports healthy, readiness reports unhealthy, and the gateway recovers to ready once the
  database becomes reachable, without a restart.
- **Database becomes unreachable while running.** Readiness turns unhealthy; token requests fail
  with a server-side error rather than issuing an unbacked token.
- **Clock difference between the gateway and a validating API.** Tokens validate within a small,
  documented tolerance; outside it, validation fails. Both the tolerance and its justification are
  stated in the chapter and covered by a test.
- **Issuer configured with a trailing slash or a non-lowercase host.** Startup validation refuses
  it: the process exits with an error naming the setting rather than serving traffic with a value
  that would produce intermittently unverifiable tokens. The chapter stages this failure on purpose
  so the reader meets the trap deliberately instead of accidentally.
- **A valid issuer that simply does not match the address callers actually use.** The gateway cannot
  detect this and does not try: it publishes and claims the configured value, and the mismatch
  surfaces as a validation failure in the calling API. The chapter shows that failure and names the
  setting to correct.
- **Invalid configuration versus an unavailable dependency.** These are treated differently on
  purpose: bad configuration (such as a malformed issuer) is fatal at startup, while an unreachable
  database is not — the process starts and reports itself unready. The chapter explains why a value
  that can never become correct is fatal and a dependency that may recover is not.
- **No licence key present for the token server product.** The gateway still runs for local
  development and for the automated tests, and the chapter states plainly what the unlicensed mode
  permits, when a licence becomes required, and which fully-open alternative exists.
- **A token is requested with no scope, or with several scopes at once.** The documented behaviour is
  applied consistently: a request naming scopes the client holds succeeds for exactly those scopes;
  a request naming any scope the client does not hold is refused in full rather than partially
  granted.
- **Malformed token request** — missing grant type, unsupported grant type, missing credentials, or
  credentials presented in an unsupported way — returns the standard OAuth error for that condition
  and never a stack trace or internal detail.
- **Repeated failed authentication for one client.** The failures are each logged, and the chapter
  states that throttling and lockout are deliberately deferred to the hardening phase.
- **Two gateway instances started against one database.** Neither modifies the schema, both serve
  tokens, and the automatic cleanup of expired operational data does not corrupt data or fail when
  both instances run it.

## Requirements *(mandatory)*

### Functional Requirements

**Discovery and keys**

- **FR-001**: The gateway MUST publish an OpenID Connect discovery document at the standard
  well-known location, served without authentication.
- **FR-002**: The discovery document MUST state the issuer identifier, the token endpoint address,
  the key-set address, the supported grant types, the supported scopes, and the supported token
  endpoint authentication methods.
- **FR-003**: The gateway MUST publish its public signing keys at the key-set address named in the
  discovery document, each key carrying a key identifier and its algorithm.
- **FR-004**: The published key set MUST NOT contain private key material.
- **FR-005**: The issuer identifier MUST come from configuration, MUST be identical in the discovery
  document and in the issuer claim of every token issued, and MUST NOT be inferred per-request from
  the incoming host header.
- **FR-006**: The gateway MUST validate the configured issuer at startup and refuse to serve traffic
  when it is invalid. A valid issuer is a well-formed absolute address with a lowercase scheme and
  host and no trailing slash. A value carrying a trailing slash, a non-lowercase scheme or host, a
  query string, or a fragment MUST fail validation with an error naming the offending setting and
  the rule it broke. Once accepted, the issuer MUST be published and claimed exactly as configured:
  the gateway MUST NOT normalise, rewrite or case-fold it per request. Both the validation rule and
  its failure mode MUST be covered by tests and explained in the chapter.

**Token issuance**

- **FR-007**: The gateway MUST support the client-credentials grant at its token endpoint, and MUST
  NOT enable any other grant type in this feature.
- **FR-008**: The gateway MUST authenticate a client by client id and client secret before issuing a
  token, and MUST store client secrets only in a non-reversible (hashed) form.
- **FR-009**: An issued access token MUST be a signed JSON Web Token carrying, at minimum, the
  issuer, the audience of the protected resource, the granted scope, the client id, a unique token
  identifier, and issued-at and expiry times.
- **FR-010**: Access token lifetime MUST come from configuration, MUST default to a short lifetime
  appropriate to machine-to-machine access, and MUST be reflected in the token response.
- **FR-011**: The gateway MUST refuse to issue a token when the client is unknown, the secret is
  wrong, the grant type is unsupported, or any requested scope is not permitted for that client, and
  MUST return the standard OAuth error code for the condition.
- **FR-012**: A refusal MUST return no token, no partial grant, and no internal diagnostic detail
  (no stack trace, no store or query information) to the caller.
- **FR-013**: The gateway MUST define at least one protected resource (API) with at least one scope
  belonging to it, and MUST set the issued token's audience from the resource the granted scope
  belongs to.
- **FR-014**: The platform API MUST expose one protected endpoint that requires a valid access token
  for the feature's scope and, on success, returns the calling client's id and the granted scope.
  It MUST be configured with nothing but the gateway's address and its own expected audience, MUST
  validate tokens with no gateway-specific custom code, and MUST reject an expired, tampered or
  wrong-audience token with an unauthorized response and no protected data.
- **FR-014a**: The platform API MUST run locally alongside the gateway through the existing local
  development environment, and MUST start and serve its unprotected health endpoints even when the
  gateway is unreachable — a caller then simply cannot obtain a token to spend.
- **FR-015**: Token validation MUST tolerate a small, documented clock difference between the
  gateway and the validating API, and that tolerance MUST be stated in the chapter.

**Stores and data**

- **FR-016**: Client, scope and protected-resource configuration MUST be read from a durable store,
  not from process memory, so it survives a restart with no reconfiguration.
- **FR-017**: The gateway MUST have a durable operational store for runtime-issued records (grants),
  with its schema created by the same explicit migrate command as the rest of the identity schema.
  The client-credentials grant with a self-contained token writes nothing to it in this feature;
  the store is delivered ready for the flows that arrive in Phase 2.
- **FR-018**: Configuration data and operational data MUST be kept as separate concerns, so the
  source of configuration can be changed in a later feature without affecting operational records.
- **FR-019**: All identity data MUST live in a database schema owned exclusively by the identity
  module; no other module's data may reside in it and the identity module MUST NOT read or write any
  other module's schema.
- **FR-020**: Operational records whose expiry has passed MUST be removed automatically on a
  recurring interval, and that interval MUST be configurable without a code change. Because no
  normal request writes such a record in this feature, the behaviour MUST be proven by a test that
  seeds an already-expired record directly into the store.
- **FR-021**: Automatic cleanup MUST be safe when more than one gateway instance runs against the
  same database.

**Migrations**

- **FR-022**: The gateway MUST NOT create, alter or drop any schema object at startup or at any
  point during normal operation.
- **FR-023**: A single documented command MUST apply all pending identity schema changes, and that
  same command MUST be usable locally, in continuous integration, and later as a deployment job.
- **FR-024**: The migrate command MUST be idempotent: a second run against an up-to-date database
  MUST succeed, change nothing, and report that there was nothing to apply.
- **FR-025**: When the database is empty or its schema is behind the version the application
  expects, the gateway MUST start, MUST report readiness as unhealthy, and MUST include in the
  readiness detail a message naming the command the operator needs to run.
- **FR-026**: Schema changes delivered by this feature MUST be forward-only and MUST state their
  rollback path, per the repository's small-reversible-steps rule.

**Health and observability**

- **FR-027**: The gateway MUST expose separate liveness and readiness endpoints; liveness MUST
  report only that the process is running, and MUST NOT depend on the database.
- **FR-028**: Readiness MUST check that the identity data store is reachable and at the expected
  schema version, and MUST report the failing dependency when it is not.
- **FR-029**: An unreachable database at startup MUST NOT prevent the process from starting, and
  readiness MUST return to healthy once the database is reachable again, without a restart.
- **FR-030**: Every token request, successful or failed, MUST produce one structured log entry and
  one trace span recording the client id (when supplied), the grant type, the outcome, and the error
  code on failure.
- **FR-031**: No client secret, token value, signing key or other credential may appear in any log
  entry, span attribute, health response or error response, and this MUST be verified by a test that
  captures emitted log output.
- **FR-031a**: The gateway MUST emit metrics over the standard telemetry protocol: a counter of
  token requests dimensioned by client id, grant type and outcome, and a measure of token endpoint
  duration. Dimension values MUST be drawn from bounded sets — a client id that is not a configured
  client MUST be recorded under a single catch-all value rather than as itself, so an attacker
  cannot inflate metric cardinality by guessing names. No metric may carry a secret or token value.
- **FR-031b**: Metric instruments MUST be verified by a test that exercises a successful and a
  failed token request and asserts the instruments recorded the expected values. Dashboards,
  alerting rules and a deployed metrics collector are explicitly NOT part of this feature.
- **FR-032**: Trace context received on an inbound request MUST be propagated, so a token request can
  be followed across process boundaries.

**Teaching deliverable**

- **FR-033**: The repository MUST contain executable request files that fetch the discovery
  document, obtain a token, and call the platform API's protected endpoint with that token against
  locally running services, requiring no edits beyond the documented local defaults.
- **FR-034**: The chapter MUST cover: what an identity gateway is; the OpenID Connect building
  blocks (issuer, discovery, key set, clients, scopes, protected resources, grant types); the
  difference between configuration and operational stores — including why the operational store is
  empty in this phase and which Phase 2 flows fill it; why migrations are an explicit step; and a
  "how the production system differs" box.
- **FR-035**: The feature MUST deliver two architecture decision records: **ADR-0004**, the choice
  of token server, including its licence obligation and the fully-open alternative (claiming the
  number already reserved for it), and **ADR-0008**, the decision to make migrations an explicit
  step. The ADR index MUST be updated so both appear in its table with their status and phase, and
  ADR-0004's entry MUST change from reserved to accepted.
- **FR-036**: The chapter and the decision record MUST state what running without a product licence
  key permits and when a licence becomes required.
- **FR-037**: Any domain term this feature introduces or redefines (issuer, discovery document, key
  set, client, scope, protected resource, grant type, configuration store, operational store,
  migration) MUST be defined in the repository glossary.

**Testing**

- **FR-038**: Discovery, the published key set, successful token issuance, and each refusal
  condition MUST be covered by automated integration tests running against a real database instance,
  and those tests MUST run in continuous integration without being skipped.
- **FR-039**: A test MUST prove that application startup performs no schema change.
- **FR-040**: A test MUST prove that a token issued by the gateway is accepted by the platform API's
  protected endpoint, and that expired, tampered and wrong-audience tokens are rejected by that same
  endpoint. The tests MUST drive the real endpoint, not a stand-in, so the shipped configuration is
  what gets verified.

### Key Entities

- **Issuer** — the gateway's stable identity as a token authority: one configured address that
  appears in the discovery document and in every token it signs.
- **Client** — a machine caller. Has an id, one or more hashed secrets, the grant types it may use,
  and the scopes it is allowed to request.
- **Scope** — a named permission a client can ask for. Belongs to a protected resource.
- **Protected resource (API)** — a service that accepts the gateway's tokens. Has a name used as the
  token audience and owns one or more scopes. In this feature there is exactly one, realised by the
  platform API's single protected endpoint.
- **Signing key** — the key pair used to sign tokens; only its public half is published, identified
  by a key identifier so that validators can select the right one.
- **Access token** — a short-lived signed assertion carrying issuer, audience, scope, client id,
  token identifier, issued-at and expiry.
- **Grant record** — an operational record of something the gateway issued, with an expiry, subject
  to automatic cleanup.
- **Migration** — one versioned, ordered schema change to the identity schema, applied only by the
  explicit migrate command and recorded in a history the application reads to judge readiness.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Discovery, the published key set, and client-credentials token issuance — including
  every documented refusal condition — are covered by automated integration tests that run against a
  real database instance on every pull request, with zero skipped or ignored tests in that suite.
- **SC-002**: Starting from a clean clone with only the documented prerequisites installed, a reader
  obtains an access token in under 5 minutes of elapsed time by following the chapter.
- **SC-003**: Application startup performs zero schema changes — no object created, altered or
  dropped — against an empty database, proven by an automated test that inspects the database after
  startup.
- **SC-004**: No client secret, token value or signing key appears in captured log output, span
  attributes or metric dimensions for any of the covered request paths, proven by an automated test
  that captures that output.
- **SC-004a**: Every token request path emits all three signals — one log entry, one span and one
  counter increment with a recorded duration — with 100% of covered paths carrying client id, grant
  type and outcome, so no request path is observable in logs alone.
- **SC-005**: Restarting the gateway requires zero reconfiguration steps: the same client obtains a
  token immediately after a restart.
- **SC-006**: The platform API's protected endpoint, configured with only the gateway's address and
  its expected audience, accepts a valid gateway token and rejects 100% of the expired, tampered and
  wrong-audience tokens presented to it in the test suite — with no gateway-specific code in its
  configuration.
- **SC-007**: Running the migrate command twice in succession succeeds both times and leaves an
  identical schema, verified by comparing the schema state before and after the second run.
- **SC-008**: With the database unreachable, liveness reports healthy and readiness reports
  unhealthy in 100% of probes, and readiness returns to healthy within one probe interval of the
  database becoming reachable, with no restart.
- **SC-009**: The chapter and both decision records (ADR-0004 and ADR-0008) are merged with the
  feature, the ADR index lists both with ADR-0004 no longer marked reserved, and every claim a
  reader sees in a decoded token is explained in the chapter.

## Assumptions

- **Fixed technology.** The relational database engine, the token server product, the data-access
  technology and the test tooling are already fixed by the constitution's Technology Stack section
  and by roadmap decision D2; this specification therefore describes capabilities rather than
  naming products, and the plan selects nothing new.
- **Phase 0 output is in place.** The identity gateway host, the platform API host, the local
  development environment, the continuous integration workflow and the documentation site already
  exist and are green. The platform API is an empty host with health endpoints; this feature adds
  its first protected endpoint and its token validation, and nothing else.
- **One test client.** This feature defines a single client, one protected resource and one scope,
  in code, for its own tests and local use only. Loading configuration from files is feature 003, so
  no configuration file format is introduced here.
- **Default development signing key.** The token server product's default development key handling is
  acceptable for this feature; durable, rotatable key management is feature 004. The chapter states
  this is not production-ready and why.
- **Unlicensed local use is permitted.** The chosen token server product can be run without a licence
  key for development and automated testing. If that turns out not to hold, the feature falls back to
  the fully-open alternative already named on the roadmap and the decision record says so.
- **Token lifetime default.** Where the description does not state one, a short access token lifetime
  of one hour is assumed for machine-to-machine access, and it is configurable.
- **Clock tolerance default.** A validation tolerance of a few minutes (the common library default)
  is assumed, documented rather than invented in code.
- **Secret handling locally.** The test client's secret is a well-known development value committed
  to the repository and clearly marked as such; it is not a real credential, and nothing in this
  feature requires a secret store.
- **No rate limiting or lockout.** Throttling of repeated failed client authentication is deferred to
  the hardening phase and called out in the chapter.
- **Roadmap entry for the migrations decision.** ADR-0004 implements roadmap decision D2, which
  already exists. The migrations decision (ADR-0008) has no roadmap identifier, because it was taken
  during this feature rather than before Phase 0; the record stands on its own and the roadmap
  column reads "—".

## Dependencies

- **Feature 001 (repository foundation)** — solution structure, local dependency orchestration,
  continuous integration with required checks, documentation site, decision record practice and
  glossary.
- **A reachable database instance** in local development and a disposable one in continuous
  integration, for the integration tests.
- **The token server product** and its data-store packages, available from public registries under
  terms the decision record states.
- **Roadmap decision D2** (token server) and the reserved decision record it names.

## Out of Scope

- Interactive login of any kind: login screens, user accounts, passwords, sessions, consent,
  sign-out, the authorization code flow and refresh tokens (Phase 2).
- External identity providers and federation (Phase 2).
- Tenants, tenant resolution and any tenant claim in a token (Phase 2).
- A portal or any browser-based client (Phase 3).
- Any platform API capability beyond the single protected echo endpoint: no domain endpoints, no
  database or schema of its own, no persistence (Phase 6 onward).
- Loading client, scope and resource configuration from files or a database-backed admin surface
  (feature 003).
- Durable, rotatable signing-key management and key rollover (feature 004).
- Cloud deployment, cloud secrets and deployment pipelines for this gateway (Phases 4 and 5).
- Row-level security and per-tenant data isolation inside the identity schema (Phase 6).
- Dashboards, alerting rules, service-level objectives, and a deployed metrics collector or backend
  — this feature emits the instruments only (Phase 8).
- Rate limiting, lockout, audit logging and security headers (Phase 8).
- Dynamic client registration and any public integration surface (Phase 9).

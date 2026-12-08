<!--
SYNC IMPACT REPORT (temporary scratch for human review — remove before committing)
================================================================================
Version change: [CONSTITUTION_VERSION] (unfilled template) → 1.0.0

Rationale: Initial ratification. The previous file was the unmodified scaffold with
no adopted content, so this is the first real version rather than an amendment.

Modified principles: none (no prior principles existed)

Added sections:
  - Core Principles I–X (Teaching First; Public and Clean-Room; Modular Monolith;
    One Source of Truth per Concept; Explicit Multi-Tenancy; Security by Default;
    Test-First Quality Gates; Everything as Code; Small, Reversible Steps;
    Observable by Default)
  - Technology Stack (template slot [SECTION_2_NAME])
  - Development Workflow and Quality Gates (template slot [SECTION_3_NAME])
  - Governance

Removed sections: none

Template deviation: the resolved scaffold carries five principle slots; the adopted
constitution defines ten, as supplied by the ratifying input. Heading hierarchy and
the Governance/version footer are unchanged.

Deferred items / TODOs: none. RATIFICATION_DATE is set to the date of this first
adoption (2026-12-08); no earlier adoption date exists in repo history (single
"Initial commit", 4b85a47).
================================================================================
-->

# Stepwise SaaS Constitution

Stepwise SaaS is a public, step-by-step teaching repository that builds a multi-tenant SaaS
platform — identity gateway, portal, and tenant, user and authorization modules — as a modular
monolith first, extracting microservices later. This constitution governs every feature, commit
and release in the repository.

## Core Principles

### I. Teaching First

The repository exists to teach, so the explanation is part of the deliverable. Every feature MUST
ship with a docs chapter section that states the problem being solved, the design chosen and why,
and how a production system would differ from what the chapter builds. Code without its docs
section is not done and MUST NOT be merged. Chapters MUST be written for a reader following the
repository in order, not for someone who already knows the finished architecture.

**Rationale**: A repository whose only artifact is working code teaches nothing beyond its own
final state. The reasoning and the production gap are the lesson; the code is the exhibit.

### II. Public and Clean-Room

The repository is public and MUST remain clean-room with respect to any employer. No proprietary
source code, configuration, tenant names, customer names, internal URLs, hostnames, or private
packages from any employer may appear in code, docs, tests, fixtures, commit messages or issue
history. Concepts MAY be re-implemented from public knowledge; docs MAY state that a design is
"modelled on a production identity gateway" without naming or describing a specific one.
Dependencies MUST be open source and available from public registries. Where a dependency carries
licence obligations or commercial terms — Duende IdentityServer in particular — the docs MUST
state the obligation and name the fully-open alternative.

**Rationale**: A public teaching repository is only publishable if every line in it is ours to
publish, and only trustworthy if a reader can take a dependency on it knowing its licence costs.

### III. Modular Monolith

During the monolith stage, modules MUST communicate only through another module's Contracts
project or over HTTP. Direct references to another module's internal types, services, handlers or
`DbContext` are forbidden, and architecture tests MUST enforce this — the rule is a failing build,
not a convention. No database table may be shared across modules: each module owns exactly one
PostgreSQL schema and reads and writes only that schema. Cross-module data is obtained through
contracts, never by querying another module's tables.

**Rationale**: Microservice extraction is cheap only if the seams already exist. Enforcing them
mechanically in the monolith is what makes the later strangler-pattern phases demonstrable rather
than aspirational.

### IV. One Source of Truth per Concept

Every concept has exactly one owner. There is one tenant catalog, owned by one module. There is
one glossary at `docs/CONTEXT.md`, and it is authoritative for the meaning of every domain term.
Any PR that introduces a new domain term, or changes what an existing term means, MUST update
`docs/CONTEXT.md` in that same PR. Duplicate registries, parallel context types, or a second
definition of an existing term MUST be rejected in review; superseded code is deleted rather than
kept for comparison, with per-phase git tags serving that purpose instead.

**Rationale**: The predecessor project accumulated three tenant registries and two unrelated
context types. Duplication of a core concept is the failure mode this repository was restarted to
avoid.

### V. Multi-Tenancy Is Explicit

Tenancy is never implicit or ambient-by-accident. Every inbound request MUST carry a resolved
tenant id; every database query MUST be scoped by it; every structured log entry and every metric
MUST be tagged with it. Tenant data isolation MUST be enforced in PostgreSQL through Row-Level
Security policies, not by application-layer filtering alone — application filtering is defence in
depth on top of RLS, never a substitute for it. Any query path that can execute without a tenant
id MUST be an explicit, reviewed, documented exception (such as platform administration), not a
default.

**Rationale**: Application-layer tenant filtering fails open: one forgotten `WHERE` clause leaks
another tenant's data. A database policy fails closed, and the difference is the whole lesson.

### VI. Security by Default

Authentication and authorization MUST follow OIDC and OAuth 2.1 current best practice:
authorization code flow with PKCE, no implicit flow, no resource owner password credentials.
Tokens MUST NOT be stored in the browser — no access or refresh token in `localStorage`,
`sessionStorage` or JavaScript-readable cookies; the browser holds only an encrypted, HttpOnly,
SameSite session cookie issued by a Backend-for-Frontend. Secrets MUST NOT appear in the
repository or in pipeline definitions: pipelines authenticate to the cloud via OIDC federation,
and runtime secrets come from Azure Key Vault. All identities — human, workload and pipeline —
MUST be granted least privilege.

**Rationale**: The security posture is itself teaching material; a repository that demonstrates
convenient-but-wrong token handling teaches the wrong habit to everyone who copies it.

### VII. Test-First Quality Gates (NON-NEGOTIABLE)

Tests are written before the implementation they cover. Business logic MUST have unit tests.
Anything that touches the database MUST have integration tests running against a real PostgreSQL
instance via Testcontainers — in-memory or SQLite substitutes are forbidden, because they cannot
exercise Row-Level Security, schemas, or Npgsql behaviour. Each user journey described in a docs
chapter MUST have a Playwright end-to-end test. Architecture tests enforcing Principle III are
part of this gate. CI MUST be green for a PR to merge; failing or skipped tests block the merge,
and a test is never disabled to make a build pass.

**Rationale**: Integration tests against a real engine are the only ones that can prove the
isolation claims this repository makes.

### VIII. Everything as Code

Nothing is created by hand. Infrastructure MUST be defined in Terraform; pipelines MUST be defined
in GitHub Actions YAML in the repository; application and environment configuration MUST live in
versioned files. Manual creation or mutation of any cloud resource through the portal or an ad-hoc
CLI command is forbidden, including for troubleshooting: a resource that exists must be
reproducible from a clean subscription by running the committed code. Drift found in a review MUST
be corrected by changing the code, never by editing the resource.

**Rationale**: A reader cannot follow a step that happened in someone else's browser.

### IX. Small, Reversible Steps

Each Spec Kit feature MUST be independently deployable and MUST leave the system working when
deployed alone. Database migrations MUST be backward compatible with the previously deployed
application version: columns and tables are added before use and dropped only in a later feature,
and a destructive migration MUST be split across features. Every release MUST be rollable back to
its predecessor without data loss, and the rollback path MUST be stated in the feature's plan.
Phases are planned in the roadmap before they are built; a new phase requires a roadmap edit
first.

**Rationale**: A teaching repository is read one commit at a time. A step that cannot be shipped
or reversed on its own is a step a reader cannot follow or recover from.

### X. Observable by Default

Every deployable MUST emit structured logs (not string-formatted messages), OpenTelemetry traces
and metrics, and MUST expose liveness and readiness health endpoints. Trace context MUST propagate
across process boundaries, including through the BFF and the identity gateway. Every log line,
span and metric that relates to tenant-scoped work MUST carry the tenant id, per Principle V. Logs
and traces MUST NOT contain tokens, secrets, passwords, or personal data beyond stable
identifiers.

**Rationale**: Observability added after a system is built is retrofitted and partial;
observability present from the first phase is a design constraint a reader can watch being met.

## Technology Stack

The following stack is the committed, default technology for the repository. Substituting any of
it requires an ADR under the Governance rules below.

- **Backend**: .NET 10, ASP.NET Core
- **Identity**: Duende IdentityServer (licence terms stated in docs per Principle II)
- **Data**: EF Core with Npgsql, PostgreSQL 17 — one schema per module, Row-Level Security enabled
- **Frontend**: React with TypeScript, built with Vite; server-side session via a .NET BFF
- **Testing**: xUnit, Testcontainers, Playwright
- **Packaging and CI**: Docker, GitHub Actions
- **Infrastructure**: Terraform with the `azurerm` and `azuread` providers
- **Cloud**: Azure Container Apps, Azure Database for PostgreSQL Flexible Server, Azure Key Vault

Dependencies outside this list MUST be open source, actively maintained, and introduced by a
feature whose docs section explains why they are needed.

## Development Workflow and Quality Gates

Work flows through Spec Kit: `/speckit.specify` → `/speckit.clarify` → `/speckit.plan` →
`/speckit.tasks` → `/speckit.analyze` → `/speckit.implement`. Each feature produces three things
and is not complete without all three: **working code**, a **docs chapter section**, and the
**CI/CD and infrastructure changes** that deploy it.

Merge gates — all MUST pass:

1. CI is green: build, unit tests, integration tests on real PostgreSQL, architecture tests, and
   the Playwright journeys for affected flows.
2. The docs chapter section for the feature is present (Principle I).
3. `docs/CONTEXT.md` is updated if the feature introduces or redefines a term (Principle IV).
4. No secrets, proprietary content or employer-specific identifiers are introduced (Principle II);
   secret scanning is part of CI.
5. Migrations are backward compatible and the rollback path is stated (Principle IX).
6. `/speckit.analyze` reports no constitution violations.

Review verifies compliance with these principles explicitly, not incidentally. A reviewer who
finds a violation blocks the PR and names the principle.

## Governance

This constitution supersedes all other practices, conventions and preferences in the repository.
Where a tool default, a template, or a habit conflicts with a principle here, the principle wins.

**Amendments**: Any change to this document — adding, removing, redefining or materially
reinterpreting a principle, section or governance rule — requires an Architectural Decision Record
committed under `docs/adr`. The ADR MUST state the context, the decision, the alternatives
considered, and the consequences, and MUST reference the resulting constitution version. An
amendment merged without its ADR is invalid and MUST be reverted.

**Versioning**: This constitution is versioned with semantic versioning.

- **MAJOR**: a principle is removed, or redefined in a way that invalidates previously compliant
  work; a governance rule is relaxed or removed.
- **MINOR**: a principle or section is added, or existing guidance is materially expanded.
- **PATCH**: clarification, wording, or typo fixes that do not change what is required.

**Compliance review**: `/speckit.analyze` MUST report no constitution violations before
`/speckit.implement` is run for a feature. Every PR review verifies compliance against the merge
gates above. Complexity that appears to conflict with a principle MUST be justified in the
feature's plan or resolved; it is never left unexplained. Deviations discovered after merge are
tracked and corrected in a follow-up feature, not grandfathered.

**Version**: 1.0.0 | **Ratified**: 2026-12-08 | **Last Amended**: 2026-12-08

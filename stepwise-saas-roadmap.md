# Stepwise SaaS — Roadmap (v1)

A public, step-by-step guide to building a **multi-tenant, scalable, easy-to-integrate SaaS platform**, modelled on the DIT ecosystem (Identity Gateway, Tenant/User/Authorization services, Portal, Libraries.Infrastructure, PipelineTemplates, terraform.modules) and rebuilt from scratch with public tools.

Each phase is built with **GitHub Spec Kit** (`/speckit.specify → clarify → plan → tasks → analyze → implement`), and each phase produces three things: **working code**, a **docs chapter**, and **CI/CD + infra changes**. No phase is "done" without all three.

---

## 1. Ground rules (what's different from `stepwise_identity`)

The first attempt (`C:\MyWork\stepwise_identity`) grew to 24 phases organically. What made it hard to follow:

| Problem in v0 | Rule in v1 |
|---|---|
| Phases were discovered as we went (19–24 were a messaging arc nobody planned) | Phases are planned up front here; a new phase needs a roadmap edit first |
| Three different "tenant registries" and two unrelated `TenantContext` types | **One** tenant catalog, owned by one module, from day one. One glossary (`CONTEXT.md`) kept from Phase 0 |
| Stubs kept "for comparison" (ExternalServicesStub) — the repo carried dead code | Use git tags per phase (`phase-03-done`) for comparison; delete superseded code |
| SQL Server, local-only, PowerShell test script per phase | PostgreSQL, CI from Phase 0, cloud deploy from Phase 4, tests in the test projects (not scripts) |
| `Mini.Infrastructure` extracted late by de-duplication | `BuildingBlocks` exists from Phase 0, with explicit rules on what may go in it |

**Public-repo rules (important):**
- Do not copy Equisoft source, config, tenant names, URLs or Confluence content. Re-implement the *concepts*; the docs may say "modelled on a production identity gateway".
- The real IdG depends on private `DigitalInsuranceTools.*` NuGet packages and licensed ComponentSpace SAML. The public version replaces them with open packages (Serilog/OpenTelemetry, Npgsql, Polly/`Microsoft.Extensions.Http.Resilience`, etc.) and skips SAML at first.
- Duende IdentityServer needs a licence for commercial use (check the current terms — there is a free community tier). The docs must say this. OpenIddict is the fully-open alternative; see Decision D2.

---

## 2. Target architecture

### 2.1 Monolith stage (Phases 0–9): one repo, three deployables

```
                ┌──────────────── stepwise-saas (one repo) ────────────────┐
 Browser ──► Portal (React + .NET BFF) ──cookies──► Platform API (modular monolith)
                │                                     ├─ Tenants module
                │ OIDC (acr_values=tenant:{key})      ├─ Users module
                ▼                                     ├─ Authorization module
           Identity Gateway (Duende) ──federates──►  Entra ID / other IdPs per tenant
                │                                     │
                └──────────── PostgreSQL (one server, a schema per module) ─┘
```

Why three deployables rather than one process: the identity server is its own trust boundary (signing keys, public endpoints) and the real IdG is deployed alone. Everything *behind* it — tenants, users, authorization — is the monolith. That keeps "monolith first" honest without putting the token issuer and the business APIs in one process.

### 2.2 Microservices stage (Phases 10–11)

Modules are lifted out of the Platform API one at a time (strangler pattern), each into its own repo, its own database, and its own pipeline built from shared templates.

### 2.3 Concept map: DIT → Stepwise

| DIT (private) | Stepwise (public) | First appears |
|---|---|---|
| Applications.IdentityGateway | `Stepwise.Identity` | Phase 1 |
| `acr_values=tenant:{key}`, `EcosystemTenant` per IdP scheme | Same pattern | Phase 2 |
| Dynamic identity providers (DB-backed) | Same | Phase 2 |
| Applications.Portal / Apply BFF | `Stepwise.Portal` (React) + `Stepwise.Portal.Bff` | Phase 3 |
| terraform.modules + terraform.infra.azure.* | `stepwise-saas-infra` (modules + envs) | Phase 4 |
| Azure Pipelines + PipelineTemplates + Octopus | GitHub Actions + reusable workflows + Environments | Phases 0, 5 |
| Tenant Management Service (`TenantClient`) | Tenants module | Phase 6 |
| Services.User (`UserClient.GetRoleAsync`) | Users module | Phase 6 |
| Services.Authorization / `DIT.Authorization.Client` | Authorization module | Phase 7 |
| DIT.Logging / Metrics / HealthChecks / Audit | `Stepwise.BuildingBlocks.*` | Phase 0 → 8 |
| Event Notification System (webhooks + HMAC) | Integration module | Phase 9 |
| DIT.MessageQueue (Service Bus / RabbitMQ) | Messaging building block + outbox | Phase 9 |
| Libraries.Infrastructure (NuGet) | `stepwise-saas-building-blocks` | Phase 10 |
| dit-base-config-* repos | `stepwise-saas-config` | Phase 10 |
| DIT.Extensions.FeatureFlags | Feature flags | Phase 11 |

---

## 3. Repositories

### Created now (Phase 0)

| Repo | Purpose |
|---|---|
| **`stepwise-saas`** | Monorepo: Identity, Platform API (modular monolith), Portal, BuildingBlocks, tests, `docs/`, `specs/` (Spec Kit), `.github/workflows/` |
| **`stepwise-saas-infra`** | Terraform: `modules/` (reusable) + `envs/dev`, `envs/prod` (live config), its own plan/apply pipeline |

Two repos, not one, because app code and infrastructure have different lifecycles, reviewers and pipelines — that separation is itself something the guide teaches (and it's how `C:\work\Infra` is organised).

### Created later (Phase 10)

| Repo | Extracted from |
|---|---|
| `stepwise-saas-identity` | `src/Identity` |
| `stepwise-saas-tenant-service` | Tenants module |
| `stepwise-saas-user-service` | Users module |
| `stepwise-saas-authorization-service` | Authorization module |
| `stepwise-saas-portal` | `src/Portal` |
| `stepwise-saas-building-blocks` | `src/BuildingBlocks` → versioned NuGet packages |
| `stepwise-saas-pipeline-templates` | `.github/workflows/_reusable-*` |
| `stepwise-saas-terraform-modules` | `stepwise-saas-infra/modules` → versioned modules |
| `stepwise-saas-config` | Per-tenant / per-environment configuration |

### `stepwise-saas` layout

```
stepwise-saas/
├─ .specify/                    # Spec Kit (constitution in .specify/memory/)
├─ specs/                       # one folder per Spec Kit feature (001-…, 002-…)
├─ docs/
│  ├─ guide/                    # public chapters, one per phase
│  ├─ adr/                      # architecture decision records
│  └─ CONTEXT.md                # the single glossary
├─ src/
│  ├─ Identity/Stepwise.Identity
│  ├─ Platform/
│  │  ├─ Stepwise.Platform.Api              # host / composition root
│  │  ├─ Modules/Tenants/{Contracts,Core,Infrastructure}
│  │  ├─ Modules/Users/{…}
│  │  └─ Modules/Authorization/{…}
│  ├─ Portal/{Stepwise.Portal.Bff, portal-web (React + TS)}
│  ├─ BuildingBlocks/Stepwise.BuildingBlocks.{Observability,Persistence,Http,Security,MultiTenancy}
│  └─ Tools/Stepwise.ConfigSeeder
├─ tests/{Unit, Integration (Testcontainers + Postgres), Architecture, E2E (Playwright)}
├─ deploy/docker-compose.yml    # Postgres, pgAdmin, Seq/Jaeger, all three apps
├─ .github/workflows/
├─ Directory.Build.props, Directory.Packages.props, GitVersion.yml, global.json
└─ README.md
```

Module rule (enforced by architecture tests): a module may only reference another module's `Contracts` project. That rule is what makes Phase 10 extraction cheap.

---

## 4. Phases

Every phase lists: **Goal**, **DIT concept**, **Spec Kit features**, **SDLC/CI/CD/infra work**, **Docs chapter**, **Done when**.

### Phase 0 — Foundations and SDLC setup
- **Goal:** an empty-but-real platform: everything builds, tests and lints in CI before any feature exists.
- **DIT concept:** repo conventions (GitVersion, PR template, commitlint/husky in Portal, renovate), PipelineTemplates.
- **Spec Kit features:** `001-repo-foundation`.
- **Work:**
  - `specify init` + **constitution** (see §6).
  - .NET 10 solution skeleton (projects above, empty), central package management, `.editorconfig`, nullable + warnings-as-errors.
  - Branching: trunk-based with short-lived branches + PR, protected `main`, Conventional Commits, GitVersion, CODEOWNERS, PR template, issue templates.
  - `docker-compose` with PostgreSQL 17 + Seq (or Jaeger).
  - CI (`ci.yml`): restore → build → unit tests → format check → CodeQL → dependency review; Renovate/Dependabot.
  - Docs site skeleton (MkDocs Material or DocFX — Decision D5) published to GitHub Pages.
  - ADR-0001 "Record architecture decisions", ADR-0002 "Monorepo + modular monolith".
- **Docs chapter:** *00 — How this guide works & the SDLC we follow*.
- **Done when:** a PR runs green CI; docs site is live; `docker compose up` starts Postgres.

### Phase 1 — Identity Gateway core
- **Goal:** a working OIDC server on PostgreSQL with local test users, no tenants yet.
- **DIT concept:** IdG's IdentityServer setup, DB-backed config/operational stores, `config/*.json` seeding, `User`/`UserProviders`/`UserClaims` tables, signing-key modes (developer / Key Vault).
- **Spec Kit features:** `002-identity-core` (host, EF Core + Npgsql stores, migrations), `003-config-seeder` (clients/scopes/resources from JSON), `004-signing-keys` (dev key now, Key Vault abstraction ready for Phase 4).
- **Work:** health checks (`/health/live`, `/health/ready`), structured logging, OpenTelemetry; integration tests with `WebApplicationFactory` + Testcontainers (discovery doc, `client_credentials` token, JWKS).
- **Docs chapter:** *01 — What an identity gateway is, and why apps never see passwords*.
- **Done when:** a test client gets a token via `client_credentials`; migrations run in CI against a real Postgres container.

### Phase 2 — Multi-tenant federated login (Entra ID)
- **Goal:** a user picks/arrives with a tenant and logs in through that tenant's Entra ID.
- **DIT concept:** `acr_values=tenant:{key}` (mandatory unless a client opts out), IdP scheme → `EcosystemTenant`, dynamic identity providers, auto-provisioning, external subject kept as a claim (local GUID ≠ external id), forbidden-claims check.
- **Spec Kit features:** `005-tenant-resolution`, `006-dynamic-idp-entra`, `007-user-provisioning`.
- **Improve on the real IdG on purpose (and document why):**
  - Provisioning gate: per-tenant allowed email domains / invite-only flag (IdG has no gate).
  - Deterministic display-name claim (IdG picks one at random when ambiguous).
  - Unique DB constraint on `(Provider, ProviderSubjectId)` (IdG relies on `FirstOrDefault`).
  - Keep the redirect-URI vs CORS wildcard asymmetry, and explain it.
- **Work:** two Entra ID test tenants (or one tenant + one generic OIDC IdP) to prove isolation; integration tests with a fake IdP.
- **Docs chapter:** *02 — Multi-tenancy at the front door: resolving the tenant before you know the user*.
- **Done when:** the same browser can log in as tenant A via IdP A, and tenant A's IdP is refused for tenant B.

### Phase 3 — Portal sample app (first milestone ✅)
- **Goal:** the end-to-end story: open Portal → redirected to IdG → Entra ID → back in Portal, seeing tenant, user and claims, and calling a protected Platform API endpoint.
- **DIT concept:** Portal (React) + Apply's .NET BFF; tokens stay server-side.
- **Spec Kit features:** `008-portal-bff` (cookie session, token refresh, YARP/Duende.BFF proxy to Platform API), `009-portal-web` (React + TS, login/logout, "who am I" page, tenant switcher), `010-platform-api-skeleton` (JWT bearer, `/api/v1/me`).
- **Work:** Playwright E2E in CI against docker-compose; front-end lint/test (ESLint, Vitest).
- **Docs chapter:** *03 — The BFF pattern: why the browser never holds an access token*.
- **Done when:** Playwright E2E for login → API call → logout is green in CI. **This is the "first step" target.**

### Phase 4 — Terraform and the first cloud environment (dev)
- **Goal:** everything from Phase 3 running in Azure `dev`, provisioned only by Terraform.
- **DIT concept:** terraform.modules + per-environment live repos, Key Vault for signing certs.
- **Spec Kit features (in `stepwise-saas-infra`):** `001-tf-foundation` (remote state, naming, tagging, providers), `002-tf-platform` (RG, Log Analytics, App Insights, Container Apps env, PostgreSQL Flexible Server, Key Vault, managed identities, GHCR or ACR), `003-tf-entra` (app registrations via `azuread` provider).
- **Work:** GitHub → Azure via OIDC federated credentials (no stored secrets); PR = `fmt`/`validate`/`tflint`/`checkov` + `plan` posted as a comment; merge = `apply` behind an environment approval.
- **Docs chapter:** *04 — Infrastructure as code: modules vs environments, state, and least privilege*.
- **Done when:** `dev` can be destroyed and recreated from Terraform alone.

### Phase 5 — Continuous delivery and release management
- **Goal:** merge to `main` → image built, scanned, deployed to `dev`, smoke-tested; tagged release → promoted to `prod` with approval.
- **DIT concept:** Azure Pipelines build template + Octopus channels/releases.
- **Spec Kit features:** `011-cd-pipeline`, `012-db-migrations-in-cd` (EF migration bundle run as a Container Apps job before rollout), `013-release-process` (GitVersion tags, changelog, release notes).
- **Work:** Trivy image scan, SBOM, revision-based rollback, post-deploy smoke tests, deployment docs/runbook.
- **Docs chapter:** *05 — From commit to production: versioning, promotion, migrations, rollback*.
- **Done when:** a release can be promoted and rolled back without touching a console.

### Phase 6 — Tenants and Users modules
- **Goal:** the platform owns its tenant catalog and user roles; IdG asks for them at token time.
- **DIT concept:** Tenant Management Service + User Service, called by IdG via self-issued client-credential tokens.
- **Spec Kit features:** `014-tenants-module` (catalog, onboarding API, Portal admin screen), `015-users-module` (users, roles per tenant), `016-idg-claims-enrichment` (IdG calls both over HTTP with its own service token — HTTP even inside the "monolith", because IdG is a separate deployable).
- **Design decisions to record as ADRs:**
  - Data isolation: shared schema + `tenant_id` + **PostgreSQL Row-Level Security** (recommended), vs schema-per-tenant vs database-per-tenant.
  - One explicit failure policy for enrichment calls (IdG's TenantClient and UserClient disagree today — fail closed vs open). Pick one and test it.
- **Docs chapter:** *06 — Owning tenant data: isolation models and Row-Level Security*.
- **Done when:** onboarding a tenant in the Portal makes it able to log in, with no config-file edit.

### Phase 7 — Authorization module
- **Goal:** permissions are decided by a service, not baked into tokens.
- **DIT concept:** Services.Authorization + `DIT.Authorization.Client`; "role is data, decisions happen downstream".
- **Spec Kit features:** `017-authorization-module` (policies per tenant, evaluate endpoint, decision cache), `018-authorization-client` (BuildingBlocks client + ASP.NET Core policy provider), `019-portal-authorization` (UI hides/shows by permission).
- **Docs chapter:** *07 — Authentication vs authorization, and why roles in tokens aren't enough*.

### Phase 8 — Production hardening
- **Goal:** observable, auditable, secure enough to run for real.
- **DIT concept:** DIT.Audit, DIT.Metrics, DIT.HealthChecks, NWebsec, signing-key rotation (Current/Next/Last), NeoLoad performance tests.
- **Spec Kit features:** `020-observability` (OpenTelemetry → App Insights, dashboards, alerts), `021-audit-log`, `022-security-hardening` (headers, rate limiting, key rotation, secrets rotation), `023-performance-tests` (k6 in a nightly pipeline), `024-dast` (OWASP ZAP baseline).
- **Docs chapter:** *08 — Operating a multi-tenant platform: telemetry per tenant, audit, keys*.

### Phase 9 — Integration surface ("easy to integrate")
- **Goal:** third-party apps can integrate without talking to us.
- **DIT concept:** Event Notification System (webhooks + HMAC), DIT.MessageQueue, machine clients via `client_credentials`, API Management.
- **Spec Kit features:** `025-public-api` (versioning, OpenAPI, per-tenant API clients), `026-domain-events-outbox`, `027-webhooks` (subscriptions, HMAC signing, retries, delivery log), `028-integration-sample` (a tiny external app that registers, gets a token, receives a webhook).
- **Docs chapter:** *09 — Designing for integrators: contracts, events, webhooks*.

### Phase 10 — From modular monolith to microservices
- **Goal:** extract modules into services *only where it pays off*, with the reason written down.
- **Work:** extraction criteria ADR; extract Tenants first (strangler: Platform API proxies to the new service, then cut over); own database per service; BuildingBlocks → NuGet packages; workflows → reusable templates repo; Terraform modules → versioned repo; contract tests (Pact) between Identity ↔ Tenant/User services; gateway (YARP or Azure API Management).
- **Docs chapter:** *10 — When and how to split a monolith*.

### Phase 11 — Scale and operate
- Autoscaling rules, PostgreSQL backups/PITR and a tested restore, DR drill, SLOs and error budgets, cost per tenant, feature flags, runbooks, incident template.
- **Docs chapter:** *11 — Running it: SLOs, scaling, DR, cost*.

---

## 5. SDLC checklist applied in every phase

1. **Specify** — `/speckit.specify` with user stories + acceptance criteria; `/speckit.clarify` until no open questions.
2. **Design** — `/speckit.plan`; ADR for any non-obvious choice; update `CONTEXT.md` glossary.
3. **Plan work** — `/speckit.tasks` → `/speckit.analyze` (must pass) → optional `/speckit.taskstoissues`.
4. **Build** — `/speckit.implement` on a feature branch; small PRs.
5. **Verify** — unit + integration + (where relevant) E2E; CI green; security scans clean.
6. **Release** — merge → dev deploy → smoke test; tag → prod.
7. **Document** — phase chapter + updated diagrams; tag `phase-NN-done`.
8. **Retro** — a short "what the real system does differently" section in the chapter.

---

## 6. Draft constitution prompt (Phase 0)

Run once in `stepwise-saas` after `specify init . --ai claude`:

```
/speckit.constitution Create the constitution for "Stepwise SaaS", a public, step-by-step teaching
repository that builds a multi-tenant SaaS platform (identity gateway, portal, tenant/user/authorization
modules) as a modular monolith first and extracts microservices later.

Principles (non-negotiable):
1. Teaching first: every feature ships with a docs chapter section explaining the problem, the design,
   and how a production system differs. Code without docs is not done.
2. Public and clean-room: no proprietary code, configuration, names, URLs or packages from any employer.
   Only open-source dependencies; licence requirements (e.g. Duende IdentityServer) are stated in docs.
3. Modular monolith: modules communicate only through their Contracts project or HTTP; architecture
   tests enforce this. No shared database tables across modules; one PostgreSQL schema per module.
4. One source of truth per concept: one tenant catalog, one glossary (docs/CONTEXT.md). New terms are
   added to the glossary in the same PR.
5. Multi-tenancy is explicit: every request, query, log entry and metric carries a tenant id; tenant
   data isolation is enforced in the database (Row-Level Security), not only in application code.
6. Security by default: OIDC/OAuth 2.1 best practice, tokens never stored in the browser (BFF), no
   secrets in repo or pipelines (OIDC federation, Key Vault), least-privilege identities.
7. Test-first quality gates: unit tests for logic, integration tests against real PostgreSQL via
   Testcontainers, Playwright E2E for user journeys; CI must be green to merge.
8. Everything as code: infrastructure in Terraform, pipelines in GitHub Actions YAML, config in
   versioned files; nothing is created by hand in the cloud console.
9. Small, reversible steps: each Spec Kit feature is independently deployable; database migrations are
   backward compatible; every release can be rolled back.
10. Observable by default: structured logs, OpenTelemetry traces and metrics, health endpoints in
    every deployable.

Tech stack: .NET 10, ASP.NET Core, Duende IdentityServer, EF Core + Npgsql, PostgreSQL 17,
React + TypeScript (Vite), xUnit, Testcontainers, Playwright, Docker, GitHub Actions, Terraform (azurerm,
azuread), Azure Container Apps, Azure Database for PostgreSQL Flexible Server, Azure Key Vault.

Governance: amendments require an ADR in docs/adr; /speckit.analyze must report no constitution
violations before /speckit.implement.
```

---

## 7. Decisions to confirm before Phase 0

| # | Decision | Recommendation | Alternative |
|---|---|---|---|
| D1 | Git host + CI | GitHub + GitHub Actions (public, free, Pages for docs) | Azure DevOps (mirrors DIT exactly) |
| D2 | Token server | Duende IdentityServer (mirrors IdG; licence note in docs) | OpenIddict (fully open source) |
| D3 | Local orchestration | docker-compose (mirrors DIT `DockerCompose`) | .NET Aspire |
| D4 | Cloud runtime | Azure Container Apps | AKS (heavier to teach) |
| D5 | Docs tool | MkDocs Material | DocFX (what IdG uses) |
| D6 | Tenant data isolation | Shared schema + RLS | Schema- or DB-per-tenant |
| D7 | Product/repo name | `stepwise-saas` | anything you prefer |

## 8. Next step

Phase 0, feature `001-repo-foundation`: finalise the constitution, then write the `/speckit.specify` prompt for the repo foundation.

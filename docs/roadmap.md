# Roadmap

Twelve phases, numbered 0 to 11. Each delivers something that runs, and each has one
chapter on this site explaining it.

The order is deliberate: identity before the application that uses it, a working
end-to-end login before any cloud, cloud before continuous delivery, and the split into
services last — after there is something worth splitting and a reason written down for
splitting it.

!!! note "Links ahead"

    Only phase 0's chapter exists today; the rest are written as their phase is built, and
    this page gains the link then. A phase's description here is the intent recorded before
    the work, so expect the chapter to correct it in places. That difference is part of
    what the guide is for.

## Where we are

**Phase 0 is in progress.** Everything below it is intent.

## The monolith stage — phases 0 to 9

One repository, three deployables: the identity gateway, the platform API, and the portal's
backend-for-frontend.

| Phase | Goal | Done when |
|---|---|---|
| **0 — Foundations and SDLC** | An empty but real platform: it builds, tests and lints in CI before a single feature exists. Solution skeleton, local environment, required checks, contribution conventions, versioning, this site. | A pull request runs green; the site is live; `docker compose up` starts PostgreSQL. |
| **1 — Identity gateway core** | A working OpenID Connect server on PostgreSQL with local test users and no tenants yet. Configuration and operational stores, signing-key handling. | A test client gets a token; migrations run in CI against a real PostgreSQL container. |
| **2 — Multi-tenant federated login** | A user arrives with a tenant and logs in through that tenant's own identity provider. Tenant resolution, dynamic providers, user provisioning. | The same browser logs in as tenant A through A's provider, and A's provider is refused for tenant B. |
| **3 — Portal sample app** | The end-to-end story: open the portal, get redirected to the gateway, log in, come back, see your tenant and claims, call a protected API. Tokens stay server-side. | A browser test for login, API call and logout is green in CI. **This is the first full milestone.** |
| **4 — Infrastructure as code** | Everything from phase 3 running in a cloud `dev` environment, provisioned only by Terraform, in a separate repository. No stored cloud secrets. | `dev` can be destroyed and recreated from Terraform alone. |
| **5 — Continuous delivery** | Merge to `master` builds, scans and deploys to `dev` and smoke-tests it; a tagged release is promoted with approval. Database migrations run as part of the rollout. | A release can be promoted and rolled back without touching a console. |
| **6 — Tenants and users modules** | The platform owns its tenant catalog and its user roles; the identity gateway asks for them at token time. Tenant data isolation is chosen and recorded as a decision. | Onboarding a tenant in the portal lets it log in, with no configuration file edited. |
| **7 — Authorization module** | Permissions are decided by a service rather than baked into tokens. A policy store, an evaluation endpoint, a client, and a UI that respects it. | The portal shows and hides by permission, and the decision comes from the service. |
| **8 — Production hardening** | Observable, auditable and secure enough to run for real: traces and metrics, an audit log, security headers, rate limiting, key rotation, performance and security testing. | Telemetry is per-tenant, keys rotate without downtime, and the tests run on a schedule. |
| **9 — Integration surface** | Third-party applications can integrate without asking us: a versioned public API, domain events, signed webhooks with retries and a delivery log. | A small external sample application registers, gets a token, and receives a webhook. |

## The services stage — phases 10 and 11

| Phase | Goal | Done when |
|---|---|---|
| **10 — Splitting the monolith** | Extract modules into services *only where it pays off*, with the criteria written down first. Tenants goes first, by strangler: the platform API proxies to the new service, then cuts over. Each service owns its database; shared building blocks become packages. | A module runs as its own service with its own data, and contract tests hold both sides to the agreement. |
| **11 — Scale and operate** | Autoscaling, backups with a *tested* restore, a disaster-recovery drill, service-level objectives and error budgets, cost per tenant, feature flags, runbooks. | A restore and a failover have both been rehearsed, not just configured. |

## Decisions taken before phase 0

Seven choices were settled before the first line of code, because each of them shapes every
phase after it. They are listed here with stable identifiers so that an
[architecture decision record](adr/index.md) can point at the one it implements, and so a
reader can see the whole set rather than meeting them one at a time.

A decision listed as **reserved** has been made in principle but not yet recorded: the
record is written in the phase that first depends on it, when there is real experience to
write down instead of an intention.

### D1 — Code host and pipeline platform

GitHub with GitHub Actions. Recorded in [ADR-0003](adr/0003-github-and-github-actions.md).

### D2 — Token server

Duende IdentityServer, with its licence obligation stated on the [home page](index.md)
and OpenIddict named as the fully-open alternative. **Reserved as ADR-0004**, to be written
in phase 1.

### D3 — Local orchestration

Docker Compose. Recorded in
[ADR-0005](adr/0005-docker-compose-for-local-orchestration.md).

### D4 — Cloud runtime

Azure Container Apps. **Reserved as ADR-0006**, to be written in phase 4, when an
environment actually exists to run on.

### D5 — Documentation site generator

MkDocs Material. Recorded in [ADR-0007](adr/0007-mkdocs-material-for-docs.md).

### D6 — Tenant data isolation

A shared schema with a tenant column and PostgreSQL row-level security, rather than a
schema or a database per tenant. Not yet recorded: this is the decision most likely to
change once there is real data behind it, and phase 6 writes the record with the next free
number.

### D7 — Project name

`stepwise-saas`. Not worth a record.

## What is deliberately not here

The guide does not cover billing, a mobile client, or a marketplace. It does not try to be
a product. Where a shortcut is taken for teaching reasons, the chapter says so and says what
you would do instead.

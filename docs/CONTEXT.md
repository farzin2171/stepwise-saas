# Glossary

The terms this project uses in one fixed sense. When a word here appears in a specification,
a plan, a chapter or a commit message, it means what this page says it means and nothing
looser.

A term is added here the first time the project needs to be precise about it — not in
advance. Where the guide must talk about something it has not yet built, the term is listed
as **provisional**: the definition is a working one, written from the roadmap rather than
from code, and the phase that builds the thing is expected to correct it. A provisional
definition that survives its phase unchanged is a small, pleasant surprise; one that changes
is the system teaching us something, and the change is worth a sentence in that phase's
chapter.

## Structural terms

These describe how this repository is organised. They are settled: the code they name exists.

**Deployable**
:   A process that can be started on its own and answers for its own health. This repository
    has three: the identity gateway, the platform API and the portal backend-for-frontend.
    A deployable is the unit that gets a container image, a health endpoint and a row in a
    deployment pipeline. A *module* is not a deployable.

**Module**
:   A vertical slice of the platform that owns a subject area end to end — its data, its
    rules and the contract it offers others. A module is three projects (**Contracts**,
    **Core**, **Infrastructure**) and, once there is data, one database schema that only it
    touches. Modules are the unit of possible extraction: the layout is arranged so that
    lifting one out into its own service is a move, not a rewrite.

**Contracts**
:   The only part of a module another module may reference. It holds the types that cross
    the boundary — requests, responses, events, identifiers — and no behaviour. The rule is
    enforced by an automated test, not by convention: see chapter 00.

**Building block**
:   Shared technical capability with no business meaning: logging setup, health-check
    registration, later a client for calling another service. A building block may be used
    by any deployable and any module. If something in a building block would need to know
    what a tenant *is*, it belongs in a module instead.

**Required check**
:   An automated check that must pass before a pull request can be merged, listed in the
    repository's ruleset rather than agreed informally. A check is required only if its
    failure means the author has work to do — which is why nothing outside the repository's
    control is ever made required.

**Architecture decision record (ADR)**
:   A short, numbered, immutable document recording one decision: the context, the decision,
    the alternative that was rejected, and the consequences accepted. A decision is not
    changed by editing its record; it is changed by writing a new record that supersedes it,
    so the reasoning that was true at the time stays readable.

**Chapter**
:   A numbered prose document on this site that explains one phase to a reader. Chapters are
    written for someone learning, not for someone maintaining; they explain why as well as
    what, and they are allowed to describe what did not work.

**Phase**
:   One step of the guide, numbered 0 to 11, delivering a working increment with its own
    chapter. See [the roadmap](roadmap.md). A phase contains one or more *features*, each of
    which gets its own specification under `specs/`.

## Platform terms

!!! warning "Provisional"

    Every term in this section describes something the repository has **not built yet**.
    The definitions are working ones, taken from the roadmap, and the phase named against
    each is expected to sharpen or correct it.

**Tenant** *(provisional — Phase 2 and Phase 6)*
:   One customer organisation, and the boundary that its data and its users may not cross.
    Every request, query, log entry and metric is expected to carry a tenant identifier;
    isolation is to be enforced in the database rather than only in application code.

**Tenant catalog** *(provisional — Phase 6)*
:   The platform's own record of which tenants exist and how each is configured — the
    source of truth that the identity gateway asks at login time, rather than a
    configuration file edited by hand.

**Identity gateway** *(provisional — Phase 1 and Phase 2)*
:   The deployable that authenticates people and issues tokens: an OpenID Connect provider
    that applications trust, so that no application ever sees a password. It is also where
    a user's organisation is resolved and their login is federated to that organisation's
    own identity provider.

**Portal** *(provisional — Phase 3)*
:   The user-facing web application: a browser front end plus the backend that serves it.

**Backend-for-frontend (BFF)** *(provisional — Phase 3)*
:   A server-side component that exists for exactly one front end. It holds the session and
    the tokens, and the browser holds only a cookie, so an access token is never exposed to
    JavaScript. The portal's BFF is one of this repository's three deployables.

**Row-level security (RLS)** *(provisional — Phase 6)*
:   A PostgreSQL feature that attaches a filtering policy to a table itself, so a query
    without the right tenant context returns nothing — regardless of what the application
    code asked for. The intent is that tenant isolation survives a bug in a repository
    method, not merely a careful one.

# Data Model: Repository Foundation

**Feature**: 001-repo-foundation | **Date**: 2026-12-08

## There is no domain data in this feature

No entity is persisted, no table is created, no migration is written, and no project opens a database
connection. PostgreSQL runs locally so that learners meet it on day one and so the Compose file is
established, but nothing in `src/` talks to it.

This file exists to make that absence explicit rather than to leave a reader wondering whether a data
model was forgotten. The first real data model arrives with the first module that owns data, which
will also stand up the Testcontainers integration-test harness and the row-level security policies
that Principle V requires.

## Structural entities

These are the concepts the feature *does* create. They are repository structures, not stored records.

| Entity | Represented by | Rules |
|---|---|---|
| Deployable | An ASP.NET Core host project under `src/` | Exactly three: Identity, Platform API, Portal BFF. Each exposes `/health/live` and `/health/ready`, emits structured logs, and reports the version it was built from. |
| Module | A folder under `src/Platform/Modules/` holding a `Contracts`, `Core` and `Infrastructure` project | Exactly three: Tenants, Users, Authorization. May be referenced by another module only through its `Contracts` project. `Core` must not reference `Infrastructure`. Will own exactly one PostgreSQL schema when it acquires data. |
| Contracts surface | A `*.Contracts` project | The only project in a module that another module may reference. Empty in this feature — the emptiness is the point. |
| Building block | A project under `src/BuildingBlocks/` | Only `Stepwise.BuildingBlocks.Observability` exists now. Admission rule, to be stated in chapter 00: a building block holds cross-cutting mechanism needed by two or more deployables, never domain concepts and never anything a single module could own. |
| Required check | A job named in `.github/rulesets/main.json` | Must pass before merge; must not depend on a secret; must fail rather than pass when it did nothing (FR-016). |
| Architecture decision record | A numbered file under `docs/adr/` | MADR format: context, decision, rejected alternative, consequences, link to the roadmap decision. Numbers 0004 and 0006 are reserved for later phases. |
| Glossary term | An entry in `docs/CONTEXT.md` | Exactly one definition per concept. A term defined before the feature that implements it is marked **provisional**, and that feature must confirm or amend it (FR-029). |
| Build version | A GitVersion-derived semantic version | Never hand-maintained in a tracked file. Tag `v*.*.*` on `main` yields a release version; the same tag off `main` does not. |

## Schema ownership, declared but unused

Each module will own one PostgreSQL schema, named after the module in lower case: `tenants`, `users`,
`authorization`. The names are fixed here, and recorded in the glossary and chapter 00, so that the
first feature to create tables inherits the decision instead of re-making it. **No schema is created
by this feature** — there is nothing to put in one, and creating empty schemas would be state that no
test covers.

# ADR-0005 — Docker Compose for the local environment

| | |
|---|---|
| **Status** | Accepted |
| **Date** | 2026-12-08 |
| **Phase** | 0 — Foundations and SDLC |
| **Implements** | [D3 — Local orchestration](../roadmap.md#d3-local-orchestration) |

## Context

A reader has to be able to clone this repository and reach a green build without asking
anyone a question. From phase 1 onward that means a PostgreSQL instance; it is useful from
phase 0 to have somewhere to look at structured logs as well.

The readers are on Windows, macOS and Linux, and the instructions have to be the same on
all three. They are also learning: what the local environment *is* should be visible rather
than hidden behind a wrapper script, because "what does `./dev up` actually start?" is a
question the guide should answer by construction.

A success criterion for this phase is that a new reader goes from clone to a green build in
under fifteen minutes, excluding installing prerequisites. Every prerequisite is a tax on
that budget, and every one that is unfamiliar is a larger tax than its install time
suggests.

## Decision

We define the local environment in `deploy/docker-compose.yml`: PostgreSQL with a named
volume and a health check, a log viewer, and pgAdmin behind an optional profile so it is
there when wanted and absent when not.

Ports and credentials come from `deploy/.env`, which is git-ignored, with a committed
`deploy/.env.example` to copy. The values in it are labelled as local development defaults
rather than secrets, because that is what they are, and pretending otherwise teaches the
wrong lesson about what a secret is.

The README shows the raw `docker compose` and `dotnet` commands. There is no wrapper
script.

## Rejected alternative

**.NET Aspire.** It is the direction Microsoft is taking for exactly this problem, it
models the dependencies in C# rather than YAML, it gives a dashboard with traces and logs
for free, and it would have made the observability work in this phase shorter.

It was rejected for two reasons, one of which may expire. The first is scope: Aspire is a
framework with its own model, and a reader would be learning it at the same time as
learning identity, tenancy and the rest. Compose is a smaller idea and a more transferable
one — the reader who understands it can read almost any project's local setup. The second
is that phase 4 deploys to Azure Container Apps through Terraform, and a Compose file keeps
the local environment honestly separate from the deployment description rather than looking
like a weaker version of it.

The scope objection is the one to revisit. If Aspire becomes the thing a .NET developer is
expected to already know, the balance reverses.

## Consequences

- One command starts the environment and one stops it; data survives a restart because the
  volume is named, and one documented command wipes it.
- Docker Desktop or an equivalent is a prerequisite, and Docker not running is the most
  likely first failure a reader hits. The README quotes that error verbatim rather than
  describing it, because a reader searching for an error message searches for its text.
- A reader who already has PostgreSQL on the default port can change ours by editing
  `deploy/.env`, which is not a tracked file — no local workaround ends up in a diff.
- The Compose file describes local development only. It is not a deployment artifact and
  must not grow into one; phase 4 introduces the real thing, and the gap between them is
  itself worth a chapter.
- Observability in this phase had to be built rather than inherited. That cost is real, and
  it is also why the logging setup is explicit enough to read.

# Architecture decision records

A decision record captures one choice at the moment it was made: what was true, what was
decided, what was rejected, and what that costs. Records are **immutable**. When a decision
changes, a new record supersedes the old one and the old one gets a pointer forward — it is
never edited to agree with the present. That is the whole point: the reasoning stays
readable because nothing in it is rewritten.

[ADR-0001](0001-record-architecture-decisions.md) explains the practice in full.
[The template](template.md) is what a new record starts from.

## The records

| # | Decision | Status | Roadmap | Phase |
|---|---|---|---|---|
| [0001](0001-record-architecture-decisions.md) | Record architecture decisions | Accepted | — | 0 |
| [0002](0002-monorepo-and-modular-monolith.md) | One repository, built as a modular monolith | Accepted | — | 0 |
| [0003](0003-github-and-github-actions.md) | GitHub and GitHub Actions | Accepted | [D1](../roadmap.md#d1-code-host-and-pipeline-platform) | 0 |
| 0004 | Token server | **Reserved** | [D2](../roadmap.md#d2-token-server) | 1 |
| [0005](0005-docker-compose-for-local-orchestration.md) | Docker Compose for the local environment | Accepted | [D3](../roadmap.md#d3-local-orchestration) | 0 |
| 0006 | Cloud runtime | **Reserved** | [D4](../roadmap.md#d4-cloud-runtime) | 4 |
| [0007](0007-mkdocs-material-for-docs.md) | MkDocs Material for the documentation site | Accepted | [D5](../roadmap.md#d5-documentation-site-generator) | 0 |

## Numbering

Numbers are assigned once and never reused, including for records that are later
superseded. A superseded record keeps its number and stays in the repository.

**0004 and 0006 are reserved, not missing.** The choices behind them are already made and
are listed on the [roadmap](../roadmap.md#decisions-taken-before-phase-0) — the token
server in [D2](../roadmap.md#d2-token-server), the cloud runtime in
[D4](../roadmap.md#d4-cloud-runtime). What does not exist yet is the record, and that is
deliberate.

Writing those two now would mean writing them from an intention. A record written in phase
0 about a cloud runtime nobody has deployed to would state a preference and call it a
decision; its consequences section — the part a reader actually needs — would be
guesswork. Reserving the number says the decision is taken and the experience is not yet
in, which is both true and more useful than a confident paragraph.

The gaps are therefore load-bearing. Without this section a reader seeing 0003 followed by
0005 would reasonably assume a file had been lost.

Two roadmap decisions have no number at all. [D6](../roadmap.md#d6-tenant-data-isolation),
tenant data isolation, gets the next free number in phase 6; it is the decision most likely
to change once there is real data behind it, so reserving a number for it now would be
guessing twice. [D7](../roadmap.md#d7-project-name), the project's name, is not the kind of
choice that needs a record.

## What earns a record

A decision that would be expensive to reverse, or that a reader could reasonably expect to
have gone the other way. Choosing a variable name is not a decision record; choosing how
tenants are isolated is.

If you are unsure, the test that works is the rejected-alternative section: if you cannot
argue the other option fairly and at length, either the decision is not significant or it
has not been thought through yet. Both are worth finding out before the code is written.

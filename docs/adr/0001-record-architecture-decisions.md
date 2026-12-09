# ADR-0001 — Record architecture decisions

| | |
|---|---|
| **Status** | Accepted |
| **Date** | 2026-12-08 |
| **Phase** | 0 — Foundations and SDLC |
| **Implements** | No roadmap decision. The [list of decisions](../roadmap.md#decisions-taken-before-phase-0) assumes a way of recording them; this record is that way. |

## Context

This guide is read by people who were not in the room. Every phase makes choices whose
reasoning is obvious on the day and invisible six months later, and the reasoning is the
part worth teaching: a reader who sees only the outcome learns what we did, while a reader
who sees the pressure behind it learns how to decide.

Commit messages are too small to hold an argument and are read linearly rather than looked
up. A single design document rots: it gets edited until it describes the present and no
longer explains how the present came about, and by then nobody can tell which sentences are
decisions and which are descriptions. Chat logs and pull request comments are searchable in
theory and unfindable in practice.

The decisions this project will have to justify are also ones where the losing option was
reasonable. "Why not a database per tenant?" deserves an answer, not a shrug.

## Decision

We record significant architecture decisions as numbered, immutable records in
`docs/adr/`, one decision per file, following the four-part shape in
[the template](template.md): context, decision, rejected alternative, consequences.

A record is never rewritten to change its decision. When a decision changes, a new record
supersedes the old one and the old one is marked superseded with a pointer forward. This is
the whole mechanism: the history stays readable because nothing in it is edited to agree
with the present.

"Significant" means a choice that would be expensive to reverse, or that a reader could
reasonably expect to have gone the other way. Not every choice qualifies — picking a
variable name is not a decision record.

## Rejected alternative

**Keeping the reasoning in the guide chapters.** The chapters already explain each phase,
and a reader might reasonably expect the explanation to live there. It would mean one place
to look instead of two.

It was rejected because chapters are *maintained*: when phase 6 changes how tenants are
isolated, chapter 06 is edited to describe the new arrangement, and the sentence explaining
why the old one was chosen is the first casualty. That edit is correct for a chapter and
fatal for a record. Separating the two gives each the property it needs — chapters stay
true to the present, records stay true to their moment.

If the project ever stopped maintaining the chapters, this reason would weaken, and the two
could reasonably merge.

## Consequences

- A reader can see what was considered and discarded, which is the part that usually goes
  unwritten.
- Each record carries its own date and status, so a reader can judge how much to trust it
  without asking anyone.
- Writing a record costs real effort at exactly the moment the work feels finished. This is
  the main reason ADR practices lapse, and it is why the bar is "significant" rather than
  "every decision".
- Numbers are permanent and immutable records accumulate. Some will be wrong and will stay
  in the repository being wrong, superseded rather than deleted. That is the intended
  outcome and it will occasionally look untidy.
- Numbers can be reserved before their record exists — see
  [the index](index.md#numbering) — so a gap in the sequence does not read as a lost file.

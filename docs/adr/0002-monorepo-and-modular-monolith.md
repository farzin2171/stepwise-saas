# ADR-0002 — One repository, built as a modular monolith

| | |
|---|---|
| **Status** | Accepted |
| **Date** | 2026-12-08 |
| **Phase** | 0 — Foundations and SDLC |
| **Implements** | No single roadmap decision. This is the repository shape every phase of the [roadmap](../roadmap.md) assumes, including the split in [phase 10](../roadmap.md#the-services-stage-phases-10-and-11). |

## Context

The platform this guide builds has recognisable seams from the start: identity, tenants,
users, authorization, and a portal in front of them. A reader who has seen a microservices
diagram will expect each of those to be a service, and the guide will eventually extract
some of them — [phase 10](../roadmap.md#the-services-stage-phases-10-and-11) is about
exactly that.

Starting with services would be the conventional demonstration. It would also mean
committing to boundaries drawn from a roadmap rather than from experience, at the point
where least is known about them. Moving a boundary between two services means a deployment,
a data migration and a contract negotiation. Moving one between two projects in the same
solution means moving files.

There is a second pressure particular to a teaching repository: a reader has to be able to
clone it and run it. Three deployables and a database already ask for Docker. A service per
module would ask for an orchestrator before the guide has explained what a tenant is.

## Decision

We build one repository containing a modular monolith: three deployables — the identity
gateway, the platform API and the portal's backend-for-frontend — with the business
capabilities as *modules* inside the platform API rather than as separate processes.

Each module is three projects. `Contracts` holds what crosses the boundary and nothing
else; `Core` holds the domain logic; `Infrastructure` holds the adapters. A module may
reference another module only through its `Contracts` project, and only a host may compose
module `Infrastructure`. That rule is enforced by tests that run in the normal suite, not
by review — see chapter 00.

Modules live under `src/Platform/Modules/` rather than beside the hosts, so that extraction
later lifts a whole folder out intact. The directory layout is a rehearsal for the move.

## Rejected alternative

**Services from the start, one repository per service.** It matches the destination, it
forces the boundaries to be real rather than aspirational, and it avoids the risk that the
monolith's conveniences quietly become dependencies that make extraction expensive.

It was rejected because it inverts what the guide is trying to teach. The interesting
question is not how to build services; it is *when a split pays for itself and how to find
out*. A guide that starts with services answers that question by assumption on page one,
and the reader never sees the evidence. It also front-loads the operational cost —
discovery, contracts, distributed tracing, local orchestration — onto chapters whose
subject is supposed to be identity.

The risk it names is real, and the boundary tests are the specific answer to it: a module
that drifts into reaching through another module's internals fails the build on the day it
happens rather than on the day someone tries to extract it.

## Consequences

- Boundaries can be moved cheaply while they are still being learned, which is when they
  move most.
- One clone, one `dotnet build`, one test command. A reader can follow the guide on a
  laptop without an orchestrator.
- A change that spans modules is one pull request and one review, with no version skew
  between contracts.
- The whole platform deploys together. One module's bug can take down capabilities that
  have nothing to do with it, and one module's load is the whole process's load. Until
  phase 4 nothing is deployed, so this cost is deferred rather than avoided.
- The boundary rules must be enforced mechanically or they will not hold. Convention alone
  does not survive a deadline — which is why they were tested by deliberate violation
  rather than assumed to work.
- Extraction in phase 10 becomes a real decision with evidence behind it, rather than a
  foregone conclusion. If a module turns out not to be worth extracting, the guide will say
  so, and that is a more useful chapter than the alternative.

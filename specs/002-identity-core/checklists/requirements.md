# Specification Quality Checklist: Identity Gateway Core

**Purpose**: Validate specification completeness and quality before proceeding to planning
**Created**: 2026-12-09
**Feature**: [spec.md](../spec.md)

## Content Quality

- [x] No implementation details (languages, frameworks, APIs)
- [x] Focused on user value and business needs
- [x] Written for non-technical stakeholders
- [x] All mandatory sections completed

## Requirement Completeness

- [x] No [NEEDS CLARIFICATION] markers remain
- [x] Requirements are testable and unambiguous
- [x] Success criteria are measurable
- [x] Success criteria are technology-agnostic (no implementation details)
- [x] All acceptance scenarios are defined
- [x] Edge cases are identified
- [x] Scope is clearly bounded
- [x] Dependencies and assumptions identified

## Feature Readiness

- [x] All functional requirements have clear acceptance criteria
- [x] User scenarios cover primary flows
- [x] Feature meets measurable outcomes defined in Success Criteria
- [x] No implementation details leak into specification

## Validation Record

**Iteration 1** (2026-12-09): all items pass. Issues found and corrected during drafting:

1. *Product names in requirements.* The source description implied concrete products (a specific
   token server, PostgreSQL, a specific data-access stack). All were rewritten to capability terms —
   "the token server product", "a durable store", "a real database instance" — and moved to the
   Assumptions and Dependencies sections as constraints already fixed by the constitution's
   Technology Stack section and roadmap decision D2. The plan selects the products; the spec does
   not presume them.

   The protocol vocabulary — OpenID Connect, OAuth 2.0, discovery document, key set, client
   credentials, JSON Web Token — is deliberately retained. These are the public standards the
   feature implements and the contract an external consumer relies on, not an implementation choice;
   replacing them with invented synonyms would make the requirements untestable.

2. *"Short-lived" was unmeasurable.* The source said tokens are short-lived without saying how
   short. FR-010 now requires the lifetime to be configurable and reflected in the token response,
   and the Assumptions section records the assumed one-hour default rather than leaving it to the
   implementer.

3. *"Standard OAuth error" was unverifiable in the aggregate.* The single source bullet covering
   unknown client / wrong secret / disallowed scope was split into three acceptance scenarios
   (US2 #3, #4, #5) plus FR-011 and FR-012, so each refusal condition names its own expected error
   and each is independently assertable.

4. *Partial scope grants were undefined.* The source said nothing about a request naming several
   scopes where only some are allowed. An edge case now fixes the behaviour (refuse in full, never
   partially grant) and FR-011 covers it, removing a silent security ambiguity.

5. *Readiness vs. migrations was stated only as a message.* "Fails the readiness check with a clear
   message" was made testable by splitting it into FR-025 (readiness unhealthy, detail names the
   command) and FR-022/FR-039 (no schema object created at startup, proven by a test that inspects
   the database). Without the second half, an application could satisfy the message requirement and
   still create tables.

6. *Cleanup concurrency was unaddressed.* Automatic cleanup of expired operational data plus the
   constitution's expectation of a deployable service implies more than one instance. FR-021 and a
   matching edge case were added so the behaviour is specified rather than discovered.

7. *Logging prohibition widened.* The source forbade logging the secret and the token. FR-031
   extends this to signing keys and to span attributes, health responses and error responses, since
   a test that only inspects log text would otherwise pass while a credential leaked through a trace
   attribute or an error body.

8. *Decision record number conflict.* The description asks for ADR-0009 for the migrations decision,
   but the repository's ADR index allocates numbers 0001–0007 with 0004 and 0006 reserved, leaving
   0008 unallocated and no reservation for 0009. Rather than silently contradicting the index's
   "numbers are assigned once, in order" rule, FR-035 requires the record without fixing its number,
   and an assumption flags the choice for the plan to settle. This is recorded here because it is a
   known deviation from the literal input, not an oversight.

**Iteration 2** (2026-12-09, after `/speckit-clarify`): all items still pass; 16/16 unchanged. Five
clarifications were integrated and each closed a real weakness rather than adding detail:

1. *Untestable cleanup promise (US3).* A client-credentials-only gateway issuing self-contained
   tokens writes nothing to the operational store, so the "expired data is cleaned up" acceptance
   scenario had nothing to act on. The store, its schema and its cleanup job are still delivered,
   but the scenario now seeds an expired record directly, and a new scenario asserts the store stays
   empty in normal use. The emptiness became a documented teaching point instead of a silent
   contradiction.
2. *A requirement that required nothing (FR-006).* "Define and document its handling" of a
   trailing-slash or mis-cased issuer was a placeholder, not a behaviour. It now names the rule
   (validate and refuse at startup; publish verbatim thereafter), which made it testable and
   surfaced a second distinction worth stating — invalid configuration is fatal, an unreachable
   dependency is not — now an edge case of its own.
3. *A deployable decided by omission.* The protected API that proves validation was unscoped; it is
   now the platform API with one real endpoint rather than a test fixture, which changed the local
   startup story, the request files, FR-014/FR-033/FR-040 and SC-006, and added an explicit bound in
   Out of Scope so the endpoint does not grow.
4. *A constitution gap.* FR-030 covered logs and traces; Principle X requires metrics too. Metric
   instruments are now in scope (FR-031a/FR-031b, SC-004a), with a cardinality rule so an unknown
   client id cannot multiply metric series — a detail that would otherwise have shipped as a defect.
5. *Decision record numbering.* Resolved to ADR-0008, the next free number, rather than the ADR-0009
   named in the brief; the index's "assigned in order, never reused" rule holds with no gap to
   explain. FR-035 now also requires the index entry for ADR-0004 to move from reserved to accepted.

Re-checked specifically after these edits: requirement identifiers remain unique (FR-014a, FR-031a,
FR-031b and SC-004a were suffixed rather than renumbering the list, to avoid invalidating the
references in this file); no superseded wording survives (the generic "a protected API" and "a
minimal protected API" were replaced throughout); and no new heading levels were introduced beyond
`## Clarifications` and its dated subsection.

## Notes

- Items marked incomplete require spec updates before `/speckit-clarify` or `/speckit-plan`.
- No `[NEEDS CLARIFICATION]` markers were raised: every gap in the input had a defensible default
  within the constitution and the roadmap, and each default was recorded in the Assumptions section
  so `/speckit-clarify` could challenge it cheaply. Five were challenged and five changed.

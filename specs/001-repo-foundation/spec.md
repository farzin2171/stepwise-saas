# Feature Specification: Repository Foundation

**Feature Branch**: `001-repo-foundation`

**Created**: 2026-12-08

**Status**: Draft

**Input**: User description: "Repository foundation for Stepwise SaaS (feature 001-repo-foundation) — the empty solution structure, local development environment, continuous integration, contribution conventions, versioning, and the public documentation site. No business functionality."

## Overview

Stepwise SaaS is a public, step-by-step guide that builds a multi-tenant SaaS platform — identity
gateway, portal, and tenant, user and authorization modules — as a modular monolith in one
repository, extracting microservices later. This first feature contains **no business
functionality**. It creates the foundation every later phase builds on, and because readers clone
the repository and follow it phase by phase, the foundation itself must be understandable and
documented.

**Audiences**

- **Learner** — reads the documentation site and runs the code locally on Windows, macOS or Linux.
- **Contributor** — opens pull requests, including from forks.
- **Maintainer** — reviews and merges pull requests, and cuts releases.

## Clarifications

### Session 2026-12-08

- Q: How much observability must each of the three deployables have by the end of this foundation
  feature? → A: Structured logging plus liveness and readiness endpoints; OpenTelemetry traces and
  metrics deferred to a later phase.
- Q: Which integration tests should exist in this feature, given that no module has any database
  tables yet? → A: None. The integration-test job and its container-runtime requirement are dropped
  from this feature and arrive with the first module that needs a database.
- Q: When the project has only one maintainer, who approves a pull request before it can be merged?
  → A: Nobody — approvals are not required while there is a single maintainer. The protected branch
  requires green checks, linear history and no force-push instead, and the ruleset records the
  trigger for adding a required-review rule once a second maintainer joins.
- Q: Should the pipeline mechanically enforce that a code change also updates the documentation and
  glossary? → A: No. The obligation is verified during review, supported by the pull request
  template; no automated docs-coupling check is built in this feature.
- Q: Which terms must the glossary already define when this feature is finished? → A: The structural
  terms this feature introduces (deployable, module, contracts, building block, required check,
  architecture decision record, chapter, phase) plus the roadmap's platform vocabulary (tenant,
  tenant catalog, identity gateway, portal, backend-for-frontend, row-level security). Terms defined
  ahead of their implementation are marked provisional.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Learner runs the project locally (Priority: P1)

A learner clones the repository and, by following one short documented section, starts the local
dependencies (a database and a log viewer), builds the whole solution, and runs all tests
successfully — on a machine that has only the documented prerequisites installed.

**Why this priority**: If a learner cannot reach a green build in their first session, every later
chapter is unreachable. This is the entry point to the entire guide and the one thing that must
never be broken.

**Independent Test**: On a clean machine with only the documented prerequisites, follow the "Run it
locally" section top to bottom and confirm the build and the full test run both succeed with no step
taken that the section does not describe.

**Acceptance Scenarios**:

1. **Given** a machine with only the documented prerequisites installed, **When** the learner
   follows the "Run it locally" section exactly, **Then** the solution builds and all tests pass,
   and no undocumented step was required.
2. **Given** a clean clone, **When** the learner runs the documented start command, **Then** the
   local dependencies are running and reachable; **When** the learner runs the documented stop
   command, **Then** they are stopped.
3. **Given** local dependencies that have been stopped and started again, **When** the learner
   inspects previously written data, **Then** the data is still present.
4. **Given** running local dependencies, **When** the learner runs the documented wipe command,
   **Then** all local data is destroyed and the next start begins from an empty state.
5. **Given** a learner whose machine already uses one of the default ports, **When** they follow the
   documented port-override instructions, **Then** the dependencies start on different ports with no
   tracked file modified.
6. **Given** the solution has been built, **When** the learner starts each of the three deployables
   (identity gateway, platform API, portal backend), **Then** each starts, answers its liveness and
   readiness checks as healthy, and writes a structured startup log entry that is visible in the
   local log viewer — even though none has any features yet.

---

### User Story 2 - Every pull request is verified automatically (Priority: P1)

Every pull request is automatically built, tested, checked for formatting, scanned for security
issues, and checked for vulnerable dependencies. A pull request that fails any of these cannot be
merged.

**Why this priority**: The constitution makes a green pipeline a merge gate. Without automated
verification from the first commit, every later phase inherits an unenforced standard, and the guide
cannot honestly claim its checks protect anything.

**Independent Test**: Open demonstration pull requests that each introduce one defect — a failing
test, a formatting violation, a broken documentation link, a non-conforming title — and confirm each
is blocked, then confirm a clean pull request passes.

**Acceptance Scenarios**:

1. **Given** a pull request containing a failing test, **When** the checks run, **Then** the checks
   fail and merging is blocked.
2. **Given** a pull request containing a formatting violation, **When** the checks run, **Then** the
   checks fail and merging is blocked.
3. **Given** a pull request that breaks the documentation build or an internal documentation link,
   **When** the checks run, **Then** the checks fail and merging is blocked.
4. **Given** a pull request that introduces a dependency with a known vulnerability at or above the
   configured severity threshold, **When** the checks run, **Then** the checks fail and merging is
   blocked.
5. **Given** a pull request opened from a fork, **When** the checks run, **Then** the same checks run
   and complete without access to any repository secret.
6. **Given** a pull request against this foundation-sized solution, **When** the checks run, **Then**
   results are reported on the pull request within 10 minutes.
7. **Given** the repository's protection rules have been changed or lost, **When** the maintainer
   runs the one documented command, **Then** the rules defined in the repository's versioned
   configuration are re-applied in full: pull-request-only changes to main, every required check
   passing, linear history, and no force-push or deletion.
8. **Given** a pull request whose checks are all green and a project with a single maintainer,
   **When** the maintainer merges it, **Then** the merge succeeds without an approving review, and
   no protection rule had to be overridden or switched off to allow it.

---

### User Story 3 - Module boundaries are enforced from day one (Priority: P1)

An automated test fails the build when one module references another module's internals instead of
its published contracts, so that later extraction into microservices stays cheap.

**Why this priority**: Constitution Principle III requires that this be a failing build rather than a
convention. The seam is only free if it is enforced before any code exists to violate it;
retrofitting the rule onto a grown codebase is the failure this guide exists to avoid.

**Independent Test**: Temporarily add a reference from one module to another module's non-contract
project, run the test suite, confirm it fails with a message naming both modules, then remove the
reference and confirm the suite passes.

**Acceptance Scenarios**:

1. **Given** a module that references another module's non-contract project, **When** the test suite
   runs locally or in the pipeline, **Then** it fails with a message naming the referencing module,
   the referenced module, and the forbidden reference.
2. **Given** a module that consumes another module only through its contracts, **When** the test
   suite runs, **Then** the boundary test passes.
3. **Given** a module that declares a database schema, **When** the boundary test suite runs, **Then**
   it confirms no module reads or writes a schema it does not own.

---

### User Story 4 - Public documentation site (Priority: P2)

A learner reads the guide on a public website that is rebuilt and published automatically whenever
the main branch changes.

**Why this priority**: The documentation is half the deliverable under Principle I, but a learner can
still read the Markdown in the repository if the published site lags. Publication is essential,
though less immediately blocking than a working build.

**Independent Test**: Merge a documentation change to main and confirm the published site reflects it
without any manual publishing step.

**Acceptance Scenarios**:

1. **Given** a merge to the main branch, **When** publication completes, **Then** the public site
   serves the updated content.
2. **Given** the published site, **When** a learner opens it, **Then** it offers a home page
   explaining what the guide is and who it is for, chapter 00 "How this guide works & the SDLC we
   follow", an index of architecture decision records, and the glossary.
3. **Given** the published site, **When** a learner reads the home page, **Then** it states plainly
   that this is a clean-room, educational project, and states the licence requirement of the identity
   server product used in later phases together with its fully-open alternative.
4. **Given** a documentation change containing a broken internal link, **When** the pull request
   checks run, **Then** they fail (see User Story 2).
5. **Given** the published glossary, **When** a learner looks up any domain term used in chapter 00
   or in the decision records, **Then** they find an entry for it, and entries for terms whose
   implementation is still in a later phase are visibly marked provisional.

---

### User Story 5 - Consistent contribution conventions (Priority: P2)

A contributor knows exactly how to name branches, write commit messages and pull request titles, and
describe a change; the conventions are enforced automatically wherever enforcement is possible.

**Why this priority**: Conventions make the guide's history readable and make versioning derivable,
but a contributor can still contribute without them. They matter more as the number of contributors
grows.

**Independent Test**: Open a pull request with a non-conforming title and confirm it is rejected;
open one with a conforming title and confirm the template and reviewer assignment appear as
described.

**Acceptance Scenarios**:

1. **Given** a pull request whose title does not follow the Conventional Commits format, **When** the
   checks run, **Then** the title check fails and merging is blocked.
2. **Given** a contributor opening a pull request, **When** the form loads, **Then** it is
   pre-populated with a template asking for the linked spec or feature, what changed, how it was
   tested, whether documentation was updated (yes/no), and whether the glossary was updated (yes/no).
3. **Given** a contributor opening an issue, **When** they choose a type, **Then** templates are
   offered for a bug report, a feature request that directs them to the Spec Kit workflow, and a
   documentation issue.
4. **Given** a pull request touching any part of the repository, **When** it is opened, **Then** the
   maintainer is requested as a reviewer automatically through the declared code ownership — a
   request to look, not a gate that blocks the merge (FR-018).
5. **Given** a new contributor, **When** they read the contribution guide, **Then** it explains branch
   naming and the Spec Kit workflow (specify → clarify → plan → tasks → analyze → implement) used for
   every feature.

---

### User Story 6 - Versioning derived from git (Priority: P2)

Every build carries a semantic version derived from git history and tags, with no version number
edited by hand, and a tag on the main branch produces a release version.

**Why this priority**: Hand-edited versions drift and make releases unreproducible, but nothing is
being released yet in this feature, so it ranks below the gates that protect every later phase.

**Independent Test**: Build from a feature branch and from a tagged main commit and confirm the two
versions differ in the documented way, with no version literal present in any tracked file.

**Acceptance Scenarios**:

1. **Given** any commit, **When** the solution is built, **Then** the build produces a semantic
   version derived from git history and tags.
2. **Given** the repository's tracked files, **When** they are searched for a hand-maintained version
   literal, **Then** none is found.
3. **Given** a semantic version tag on a main-branch commit, **When** that commit is built, **Then**
   the result is a release version.
4. **Given** a semantic version tag on a commit that is not on the main branch, **When** that commit
   is built, **Then** the result is a pre-release version, not a release version.
5. **Given** a running deployable, **When** its liveness or version information is requested, **Then**
   it reports the version it was built from.

---

### User Story 7 - Architecture decisions recorded (Priority: P3)

A learner can read why the foundational choices were made, in a consistent, indexed format.

**Why this priority**: Valuable teaching material, and required by the constitution for amendments,
but the decisions themselves are already made and implemented by the higher-priority stories.

**Independent Test**: Open the ADR index on the site and confirm each listed record opens and
contains the four required parts.

**Acceptance Scenarios**:

1. **Given** the documentation, **When** a learner opens the ADR index, **Then** records exist for
   recording architecture decisions (ADR-0001), monorepo plus modular monolith (ADR-0002), the chosen
   code host and pipeline platform (ADR-0003), the chosen local orchestration tool (ADR-0005), and the
   chosen documentation site generator (ADR-0007).
2. **Given** any of those records, **When** a learner reads it, **Then** it states the context, the
   decision, the alternative that was rejected and why, and the consequences.
3. **Given** any of those records, **When** a learner reads it, **Then** it links to the roadmap
   decision it implements.
4. **Given** a contributor recording a new decision, **When** they look for guidance, **Then** a
   template and the numbering convention are documented, including which numbers are reserved for
   decisions deferred to later phases.

---

### User Story 8 - Dependencies stay current (Priority: P3)

Dependency update pull requests are opened automatically on a weekly schedule for every package
ecosystem in the repository, grouped so the volume stays reviewable.

**Why this priority**: Prevents slow decay and keeps the vulnerability gate in User Story 2 from
becoming a permanent blocker, but has no effect in the first weeks of the project.

**Independent Test**: Trigger the update process off-schedule and confirm it opens grouped pull
requests covering each ecosystem present in the repository.

**Acceptance Scenarios**:

1. **Given** the configured weekly schedule, **When** it elapses and updates are available, **Then**
   update pull requests are opened automatically.
2. **Given** several outdated dependencies within one ecosystem, **When** update pull requests are
   opened, **Then** they are grouped rather than opened one per package.
3. **Given** every package ecosystem present in the repository, **When** the update configuration is
   reviewed, **Then** each ecosystem is covered.
4. **Given** an automatically opened update pull request, **When** it is created, **Then** it is
   subject to the same required checks as any other pull request.

---

### Edge Cases

- **Line endings across platforms**: a contributor on Windows commits files with platform-native line
  endings. The repository normalises line endings so formatting checks do not fail spuriously and no
  pull request shows a whole-file diff.
- **Container runtime not running locally**: the learner starts the local dependencies with the
  container runtime stopped. The documentation names the exact error text they will see and the
  action to take.
- **A check that quietly does nothing**: a test job runs, discovers no tests, and reports success; or
  a check is skipped because its trigger conditions did not match. Either case means a green pull
  request that was never verified, so both MUST fail instead (FR-016).
- **Default port already occupied**: a learner already runs a database on the default port. The
  documented override changes the port without modifying any tracked file.
- **Tag on a non-main commit**: a tag is pushed on a commit that is not on the main branch. No release
  version is produced.
- **Fork pull request needing a secret**: a check that cannot run without a secret would silently pass
  or be skipped for fork contributors. No required check may depend on a secret.
- **Stale required checks**: a required check is renamed or removed. Re-applying the versioned
  repository rules restores the correct required set rather than leaving a gap.
- **Empty solution with no tests**: the test run must not report success vacuously; at minimum the
  module boundary test and each deployable's liveness test execute and are counted.

## Requirements *(mandatory)*

### Functional Requirements

**Solution structure**

- **FR-001**: The repository MUST contain a single solution covering all deployables, modules, shared
  building blocks and test projects, buildable with one command from the repository root.
- **FR-002**: The solution MUST contain three independently runnable deployables — identity gateway,
  platform API, portal backend — each of which starts and answers liveness and readiness checks reporting healthy
  with no business features present.
- **FR-003**: The solution MUST contain, for each planned business module (tenants, users,
  authorization), a published contracts project and a separate internal implementation project,
  containing no business logic at this stage.
- **FR-004**: The build MUST treat compiler warnings as errors and MUST enable null-safety analysis
  across every project.
- **FR-005**: Dependency versions MUST be declared centrally in one versioned file; no individual
  project declares its own dependency version.
- **FR-006**: Shared building blocks MUST exist as a distinct area of the solution, with documented
  rules stating what may and may not be placed there.

**Local development**

- **FR-007**: Local dependencies (a database and a log viewer) MUST start with one documented command
  and stop with one documented command.
- **FR-008**: Local dependency data MUST survive a stop-and-start cycle, and MUST be destroyable with
  one documented command.
- **FR-009**: Default ports MUST be overridable through an untracked local configuration file or
  environment variables; the override MUST require no change to any tracked file, and the untracked
  file MUST be excluded from version control.
- **FR-010**: The repository MUST contain a "Run it locally" section listing every prerequisite and
  every step, sufficient to reach a green build and a green test run with no undocumented step, on
  Windows, macOS and Linux.
- **FR-011**: The documentation MUST describe the error shown when the container runtime is not
  running and the action to take, and MUST describe what to do when a default port is already in use.

**Automated verification**

- **FR-012**: Every pull request targeting the main branch MUST automatically run: restore and build;
  the test suite (unit tests and the module boundary tests); a formatting check; static security
  analysis; a dependency vulnerability check; a documentation build including internal link
  validation; and a pull request title convention check.
- **FR-013**: All checks in FR-012 MUST be required for merge; a pull request MUST NOT be mergeable
  while any required check is failing or has not reported.
- **FR-014**: Pull requests from forks MUST run the same required checks, and no required check may
  depend on a repository secret.
- **FR-015**: The required checks MUST report results on a pull request within 10 minutes for a
  solution of this size.
- **FR-016**: No required check may report success without having done its work. A test job whose
  discovery finds zero tests MUST fail rather than pass; no required check may be marked as
  continuing on error, and none may be skipped on the path that leads to a mergeable pull request.
  (This requirement previously governed an integration-test job; that job is not part of this feature
  — see Clarifications — but the rule that produced it still applies to every job that is.)
- **FR-017**: Repository protection rules MUST be defined in a versioned file in the repository and
  MUST be re-appliable by one documented command rather than only through the hosting platform's
  interface. The rules MUST require: that changes to the main branch arrive by pull request; that
  every required check passes; a linear history; and no force-push to or deletion of the main branch.
- **FR-018**: Approving reviews MUST NOT be required for merge while the project has a single
  maintainer, because the platform forbids self-approval and an unsatisfiable rule would be disabled
  in practice rather than obeyed. The versioned rules file MUST carry a comment stating this, naming
  the condition that reverses it — a second person gaining merge rights — and the contribution guide
  MUST state that outside pull requests are reviewed by the maintainer as a matter of practice even
  though the platform does not enforce it.
- **FR-019**: Secret scanning MUST be enabled, and the repository MUST contain no secrets and no
  proprietary or employer-specific names, URLs or identifiers.

**Module boundaries**

- **FR-020**: An automated test that runs as part of the normal test suite MUST fail when any module
  project references another module's non-contract project.
- **FR-021**: The failure message of that test MUST name the referencing module, the referenced
  module, and the forbidden reference.
- **FR-022**: The boundary test MUST be runnable locally with the same command as the rest of the test
  suite and MUST be part of the required checks.

**Documentation site**

- **FR-023**: The documentation site MUST be rebuilt and published automatically on every change to
  the main branch, with no manual publishing step.
- **FR-024**: The site MUST contain a home page explaining what the guide is and who it is for,
  chapter 00 "How this guide works & the SDLC we follow", an index of architecture decision records,
  and the glossary.
- **FR-025**: The documentation build MUST fail on a broken internal link or a build error, and that
  failure MUST block the pull request.
- **FR-026**: The site MUST state that the project is clean-room and educational, and MUST state the
  licence requirement of the identity server product used in later phases together with its
  fully-open alternative.
- **FR-027**: The glossary MUST be the single source of truth for domain terms and MUST live at the
  location named in the constitution (`docs/CONTEXT.md`), reachable from the published site.
- **FR-028**: The glossary MUST define, by the end of this feature, both (a) the structural terms this
  feature introduces and uses throughout chapter 00 and the decision records — deployable, module,
  contracts, building block, required check, architecture decision record, chapter, phase — and
  (b) the platform vocabulary the roadmap depends on — tenant, tenant catalog, identity gateway,
  portal, backend-for-frontend, row-level security.
- **FR-029**: Every glossary term in group (b) of FR-028, and any other term defined before the
  feature that implements it, MUST be marked provisional. The feature that implements such a term
  MUST, in its own pull request, either confirm the definition unchanged or amend it — so a
  forward definition cannot silently drift away from what is eventually built.
- **FR-030**: Every domain term used in chapter 00 and in the decision records delivered by this
  feature MUST have a glossary entry, so the glossary is demonstrably sufficient for the
  documentation that ships with it.
- **FR-031**: Chapter 00 MUST explain the repository layout and the reasoning behind its shape, the
  Spec Kit workflow used for every feature, each automated check and what it protects against,
  branching and versioning, and how to read the architecture decision records.

**Contribution conventions**

- **FR-032**: Pull request titles MUST follow the Conventional Commits format, enforced by an
  automated check.
- **FR-033**: A pull request template MUST ask for the linked spec or feature, what changed, how it
  was tested, whether documentation was updated (yes/no), and whether the glossary was updated
  (yes/no).
- **FR-034**: Issue templates MUST exist for a bug report, a feature request that directs the author
  to the Spec Kit workflow, and a documentation issue.
- **FR-035**: Code ownership MUST be declared so that the maintainer is automatically requested as a
  reviewer on every pull request.
- **FR-036**: The obligation that a change ships with its documentation and glossary updates MUST be
  verified during review rather than by an automated check. To make that reviewable rather than
  remembered, the pull request template MUST carry the explicit questions (FR-033), the contribution
  guide MUST state the obligation and cite the constitution principle behind it, and chapter 00 MUST
  record that this particular gate is human, naming what would have to change for it to be automated
  later.
- **FR-037**: A contribution guide MUST document branch naming, the commit and title conventions, the
  Spec Kit workflow (specify → clarify → plan → tasks → analyze → implement), and how pull requests
  are reviewed and merged under the current single-maintainer arrangement.
- **FR-038**: The repository MUST normalise line endings so that formatting checks do not fail because
  of a contributor's platform.

**Versioning**

- **FR-039**: Every build MUST derive a semantic version from git history and tags; no version number
  may be maintained by hand in any tracked file.
- **FR-040**: A semantic version tag on a main-branch commit MUST produce a release version; the same
  tag on a commit not on the main branch MUST NOT produce a release version.
- **FR-041**: Each deployable MUST report the version it was built from.

**Decision records and dependency currency**

- **FR-042**: Architecture decision records MUST exist for: recording architecture decisions
  (ADR-0001); monorepo plus modular monolith (ADR-0002); the code host and pipeline platform
  (ADR-0003); local orchestration (ADR-0005); and the documentation site generator (ADR-0007).
- **FR-043**: Each record MUST state context, decision, the rejected alternative, and consequences,
  and MUST link to the roadmap decision it implements.
- **FR-044**: A record template and the numbering convention MUST be documented, including which
  numbers are reserved for decisions deferred to later phases.
- **FR-045**: Dependency update pull requests MUST be opened automatically on a weekly schedule,
  covering every package ecosystem present in the repository, grouped to limit volume, and subject to
  the same required checks as any other pull request.

**Observability baseline**

- **FR-046**: Every deployable MUST emit structured log events — machine-readable fields, not
  formatted message strings — from startup onward, using one shared logging configuration rather than
  a per-deployable setup.
- **FR-047**: Every deployable MUST expose separate liveness and readiness checks, and the difference
  between them MUST be documented so later phases know which one to extend when dependencies are
  added.
- **FR-048**: Running the documented local setup MUST route every deployable's structured logs to the
  local log viewer, where a learner can see them without extra configuration.
- **FR-049**: Logs MUST NOT contain secrets, credentials or tokens; this MUST hold for the
  frameworks' own default output as well as for log events the project writes.

### Key Entities

- **Deployable**: an independently startable process in the solution (identity gateway, platform API,
  portal backend). Reports liveness, readiness, structured logs, and the version it was built from.
- **Module**: a bounded unit of the monolith (tenants, users, authorization). Owns one database
  schema, publishes one contracts surface, and keeps everything else internal.
- **Building block**: shared cross-cutting code usable by any module or deployable, governed by
  documented inclusion rules.
- **Required check**: a named automated verification that must report success before a pull request
  may be merged; the set is declared in the versioned repository rules.
- **Architecture decision record**: a numbered document capturing context, decision, rejected
  alternative, consequences, and the roadmap decision it implements.
- **Glossary term**: a domain word with exactly one authoritative definition, held in the glossary.
  A term may be marked provisional when it is defined before the feature that implements it; that
  feature then confirms or amends the definition.
- **Build version**: a semantic version derived from git history and tags, never hand-edited.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A learner who has the prerequisites installed goes from clone to a green build and a
  green test run in under 15 minutes, following only the README.
- **SC-002**: 100% of merges to the main branch have passed every required check; none is merged with
  a failing, skipped or missing check.
- **SC-003**: The published documentation site reflects a merge to the main branch within 10 minutes
  of that merge.
- **SC-004**: A deliberate module-boundary violation, a formatting error, a failing test, a broken
  internal documentation link, and a non-conforming pull request title are each caught and blocked by
  automated checks — verified once by demonstration pull requests and documented in chapter 00.
- **SC-005**: The repository contains zero secrets and zero proprietary or employer-specific names,
  verified by automated secret scanning and by a documented manual review recorded in the feature's
  closing notes.
- **SC-006**: Required checks report on a pull request within 10 minutes, measured across the
  demonstration pull requests from SC-004.
- **SC-007**: All three deployables start and report healthy liveness and readiness on a clean machine, with zero
  configuration beyond what the "Run it locally" section describes.
- **SC-008**: Zero tracked files contain a hand-maintained version number, verified by a repository
  search documented in chapter 00.
- **SC-009**: Repository protection rules can be destroyed and fully restored from the versioned
  definition by one documented command, verified once by the maintainer.
- **SC-010**: Starting all three deployables after the documented local setup produces structured
  startup log entries for each of them in the local log viewer, with no configuration beyond that
  setup.
- **SC-011**: Every domain term appearing in chapter 00 and in the delivered decision records
  resolves to a glossary entry, with zero terms used but undefined — verified by a documented pass
  over the delivered documentation.

## Assumptions

- **Hosting**: the repository is hosted publicly on the code host chosen in ADR-0003, and the
  maintainer holds administrative rights there. One-time platform enablement performed by the
  maintainer — making the repository public, enabling the documentation site hosting, enabling secret
  scanning — is part of this feature's documented setup, even though it is clicked once rather than
  run on every build.
- **Documentation coupling is a human gate**: constitution Principle I ("code without docs is not
  done") and the constitution's merge gates 2 and 3 are satisfied in this feature by review, not by
  automation — the constitution assigns them to review, so this is compliance rather than deviation.
  The accepted risk is that the gate is as reliable as the reviewer; the mitigation is that the
  reviewer is prompted by the template on every pull request, and that chapter 00 names the gate as
  human so no reader mistakes it for an enforced one.
- **Review in practice**: outside and fork pull requests are read by the maintainer before merge even
  though no rule enforces it. This is a stated practice, not an enforced control, and the
  specification does not claim otherwise.
- **Applying repository rules**: the documented command that applies protection rules is run by a
  maintainer with administrative credentials from their own machine, not by an automated pipeline, so
  no administrative token is stored in the repository.
- **Technology stack**: the technologies are fixed by the constitution's Technology Stack section and
  by the roadmap decisions that ADR-0003, ADR-0005 and ADR-0007 record. This specification therefore
  describes capabilities rather than naming tools; the plan selects the specific tools consistent with
  those decisions.
- **Log viewer**: the roadmap leaves the local log viewer open between two candidates. Because this
  feature emits structured logs but no traces (see Clarifications), the viewer must be one that
  ingests and queries structured log events; a trace-only viewer would not satisfy FR-048. Any such
  viewer the learner can start with the same single command and reach in a browser is acceptable —
  the specific choice is a planning decision.
- **Deferred observability, deliberately**: constitution Principle X requires traces and metrics in
  every deployable. This feature meets the structured-logging and health-endpoint halves of that
  principle and defers OpenTelemetry traces and metrics to the phase that introduces the first
  cross-process call worth tracing. The deferral is recorded here, and in the Out of Scope section, so
  it reads as a scheduled obligation rather than an omission; the phase that closes it MUST do so
  before any deployable is deployed to a shared environment.
- **Vulnerability threshold**: the dependency check blocks on newly introduced vulnerabilities of
  moderate severity or higher. Pre-existing findings in the base branch do not block an unrelated pull
  request.
- **Module placeholders**: the tenants, users and authorization modules exist in this feature only as
  empty project pairs, so the boundary rule has something real to enforce. Their behaviour arrives in
  later phases.
- **Database schemas**: each module's schema is declared and owned from this feature onward, but no
  tables are created until a later phase; the boundary test checks ownership declarations, not table
  contents.
- **ADR numbering**: ADR numbers follow the roadmap's decision list. ADR-0004 (token server) and
  ADR-0006 (cloud runtime) are deliberately reserved for later phases, which is why this feature's set
  has gaps.
- **Test suite content**: the suite is not empty — it contains the module boundary tests and a
  liveness and readiness test per deployable — so a green run is meaningful rather than vacuous.
  These run in-process and need no container runtime.
- **No database testing yet**: nothing in this feature reads or writes a database, so constitution
  Principle VII's requirement for integration tests against a real PostgreSQL instance via
  Testcontainers has nothing to bite on here and is not deferred — it applies in full to the first
  feature that touches data, which MUST stand up that harness as part of its own work rather than
  inheriting it.
- **Demonstration pull requests**: the SC-004 defect pull requests are opened, observed to fail, and
  closed without merging; they are evidence, not permanent repository content.

## Dependencies

- A public repository on the chosen code host, with its pipeline service and documentation site
  hosting available on the free tier for public repositories.
- A container runtime available on the learner's machine, for starting the local dependencies. The
  pipeline does not require one in this feature, because no required check runs a container.
- The project constitution at `.specify/memory/constitution.md`, which this feature must satisfy and
  whose merge gates it implements.
- The roadmap at `stepwise-saas-roadmap.md`, which this feature's decision records cite.

## Out of Scope

- Any identity, tenant, user, authorization or portal functionality (Phases 1–7).
- The front-end web application scaffold (feature 009-portal-web).
- Infrastructure as code and cloud environments (separate repository `stepwise-saas-infra`, Phase 4).
- Container image publishing and deployment (Phase 5).
- Database tables, migrations and row-level security policies (introduced with the first module that
  needs them).
- Integration tests against a real database, and the pipeline job that would run them (deferred with
  the database work above).
- End-to-end browser tests, which have no user interface to exercise until feature 009-portal-web.
- OpenTelemetry traces and metrics, and any dashboards built on them (deferred — see Clarifications
  and the Assumptions entry explaining the obligation this creates).

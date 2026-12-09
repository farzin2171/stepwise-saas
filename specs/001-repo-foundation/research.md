# Research: Repository Foundation

**Feature**: 001-repo-foundation | **Date**: 2026-12-08 | **Plan**: [plan.md](./plan.md)

Each entry records what was chosen, why, and what was rejected. Entries marked **Verify during
implementation** rest on a fact about a tool version that should be confirmed against current
documentation rather than taken from this document — they are flagged so the implementer checks
rather than assumes.

---

## 1. Enforcing module boundaries

**Decision**: Use **two complementary tests** in `Stepwise.ArchitectureTests`, not one.

1. A **project-reference graph test** that parses every `.csproj` under `src/` and asserts that a
   module project references another module only through a `*.Contracts` project, that `Core` never
   references `Infrastructure`, and that only the three hosts reference module `Infrastructure`
   projects.
2. **NetArchTest.Rules** assertions over compiled types, asserting the same rules at namespace level.

**Rationale**: These catch different failures, and either alone leaves a hole. A reflection-based
tool reads assembly metadata, so it cannot see a `ProjectReference` whose types are never used —
exactly the state a module sits in on the day someone adds the reference "to use later", which is
when the rule should fire. Conversely the csproj test cannot see a violation introduced through a
transitive reference or a shared `Directory.Build.props` import. FR-020 also requires the failure
message to name both modules and the forbidden reference; the csproj test produces that message
naturally because it is working with project names, whereas a type-level failure reports types.

**Alternatives considered**:

- *NetArchTest alone* — rejected for the unused-reference hole above.
- *ArchUnitNET alone* — richer rule language than NetArchTest, same metadata blind spot, and a
  heavier API for a reader meeting architecture tests for the first time. The teaching cost matters
  here (Principle I).
- *Roslyn analyzer or a custom MSBuild target failing the build directly* — gives the earliest
  possible feedback, but puts the rule in a place a learner cannot easily read or step through, and
  the spec asks for a *test* that fails (FR-019, FR-021).
- *`dotnet list reference` parsed in a shell script* — no cross-platform story worth the trouble, and
  it would not run under `dotnet test` as FR-021 requires.

**Verify during implementation**: NetArchTest.Rules' current support for .NET 10 target frameworks.
If it lags, the csproj graph test alone satisfies FR-019 and FR-020, and the type-level test can be
added when the package catches up — note that as a known gap rather than silently dropping it.

---

## 2. Health endpoints

**Decision**: `/health/live` and `/health/ready` on all three hosts, registered by a shared extension
method in `Stepwise.BuildingBlocks.Observability`, using
`Microsoft.Extensions.Diagnostics.HealthChecks` with tag-filtered endpoints.

**Rationale**: FR-047 requires both, and requires the *difference* between them to be documented so
later phases know which to extend. The distinction is only meaningful once a host has dependencies,
so the teaching value lies in writing it down now: liveness answers "is this process alive and worth
keeping", readiness answers "can this process serve traffic right now". In this feature both return
healthy with no registered checks; Phase 1 adds the database and signing-key checks to *readiness*
only, and the comment in the shared extension says so.

**Alternatives considered**:

- *One `/health` endpoint* — rejected: it conflates the two signals, and a container platform that
  restarts a pod because a downstream dependency is briefly unavailable is the classic failure this
  distinction prevents. Worth teaching early.
- *Per-host hand-rolled registration* — rejected: three copies that drift, against Principle IV.

---

## 3. Structured logging

**Decision**: **Serilog** configured once in `Stepwise.BuildingBlocks.Observability`, writing to the
console with a compact JSON formatter and to Seq when a Seq URL is configured.

**Rationale**: FR-046 requires machine-readable fields rather than formatted strings, from one shared
configuration. Serilog's message-template model makes the structured-versus-interpolated distinction
visible in the source — `logger.LogInformation("Started {Host} in {Env}", a, b)` versus a `$"..."`
string — which is precisely the habit chapter 00 needs to teach. Console output stays human-readable
in development and parseable in a container.

**Alternatives considered**:

- *`Microsoft.Extensions.Logging` alone with a JSON console formatter* — fewer dependencies and would
  satisfy FR-046, but the ergonomics for enrichment and sinks are poorer, and the roadmap's later
  phases want enrichment (tenant id, per Principle V).
- *OpenTelemetry logs* — deferred with traces and metrics by clarification 1.

**Note**: FR-049 forbids secrets in logs *including framework default output*. The implementation
must confirm that no connection string with a password reaches the log at startup — the default
ASP.NET Core startup messages are safe, but a future `UseNpgsql` call is not, which is worth a
comment where the logger is configured.

---

## 4. Local environment

**Decision**: `deploy/docker-compose.yml` with `postgres:17` (named volume, healthcheck), `datalust/seq`
(licence caveat in §9),
and `pgAdmin` behind an optional `tools` profile. Ports and passwords come from `deploy/.env`,
committed as `deploy/.env.example`; `.env` is git-ignored. **No wrapper scripts.**

**Rationale**: FR-009 requires port override without editing a tracked file, which Compose's `.env`
gives directly. FR-008 requires data to survive a restart and be destroyable in one command — a named
volume plus `docker compose down -v` is exactly that, and the asymmetry (`down` keeps data, `down -v`
destroys it) is worth one sentence in the README. The `tools` profile keeps pgAdmin out of the
default start, so the common path stays fast. No wrapper scripts because a learner who runs
`docker compose up -d` learns a transferable command, whereas one who runs `./start.sh` learns this
repository.

**Alternatives considered**:

- *.NET Aspire* — rejected for this phase and recorded in ADR-0005. It is the better developer
  experience and the worse teaching artifact: it hides the orchestration the guide is trying to show,
  and it would couple the local story to a .NET-specific tool at the point where learners most need
  to see plain containers. Worth revisiting when the system has many services.
- *Scripts wrapping Compose* — rejected per FR-010's "no undocumented step" and the reasoning above.
- *A locally installed PostgreSQL* — rejected: fails SC-001's 15-minute budget and the
  already-using-the-port edge case.

---

## 5. Continuous integration shape

**Decision**: Four workflows — `ci.yml` (jobs: `build-test`, `docs`, `dependency-review`),
`codeql.yml`, `pr-title.yml`, `docs.yml` — all third-party actions pinned to full commit SHAs, every
job declaring least-privilege `permissions:`, and **no job using a secret**.

**Rationale**: FR-014 requires fork pull requests to run the same checks, which holds only if no
required check needs a secret; the simplest way to guarantee that is to use none. SHA pinning rather
than tag pinning because a tag is mutable and a supply-chain compromise of a popular action is a
realistic threat — and explaining why the workflow files are full of hex strings is good chapter 00
material. CodeQL is separated from `ci.yml` because it runs on a schedule as well as on pull
requests, and mixing trigger shapes in one file makes both harder to read.

**Alternatives considered**:

- *One workflow with every job* — rejected: the schedule trigger and the Pages deployment have
  different permissions and different trigger sets; separate files keep each `permissions:` block
  honest and minimal.
- *Tag-pinned actions (`@v4`)* — rejected on supply-chain grounds above. Dependabot's
  `github-actions` ecosystem keeps the SHAs current, so the maintenance cost is a review, not a hunt.
- *A docs-coupling check* — explicitly out, by clarification 4. The obligation is a review gate.

**Verify during implementation**: that the `build-test` job completes within the 10-minute budget
(SC-006) on a cold cache. If restore dominates, add NuGet caching keyed on `Directory.Packages.props`
— cheap, and no correctness risk since central package management makes the key exact.

---

## 6. Repository rules as code

**Decision**: A GitHub **repository ruleset** in `.github/rulesets/main.json`, applied by
`scripts/apply-ruleset.ps1` (PowerShell 7, cross-platform) through `gh api`. The ruleset requires a
pull request, all required status checks, squash-only merges, linear history, no force-push and no
deletion — and **zero required approvals** (FR-018).

**Rationale**: Rulesets, unlike classic branch protection, have a JSON representation that round-trips
through the REST API, which is what makes FR-017's "re-appliable by one documented command" true
rather than aspirational. PowerShell is already this repository's scripting language (Spec Kit is
configured with `script: ps`), so a second language would be gratuitous. The script is run by a
maintainer with admin rights from their own machine — never from CI — so no admin token is stored
anywhere, as the spec's Assumptions state.

The zero-approvals decision is the uncomfortable one and chapter 00 should say so plainly: the
project requires review by practice and cannot require it by rule, because GitHub forbids
self-approval and a sole maintainer who sets `required_approving_review_count: 1` will either be
unable to merge or will quietly disable the rule. A rule that is routinely bypassed teaches worse
habits than an honest comment explaining why it is not set. `main.json` carries that comment and the
condition that reverses it.

**Alternatives considered**:

- *Terraform with the GitHub provider* — rejected for this repository: it would need state storage
  and a token, for one resource. Infrastructure as code arrives in Phase 4 in `stepwise-saas-infra`
  where it earns its keep; ADR-0003 notes the boundary.
- *Classic branch protection via the UI* — rejected by FR-017 outright.
- *A bypass actor for the maintainer with 1 approval required* — offered and declined; the record is
  in the spec's Clarifications.

**Verify during implementation**: required status check names must match the **job names** GitHub
reports, which are not always the job ids. Apply the ruleset after the first pipeline run and copy
the names from the pull request's check list, or the ruleset will block every merge waiting for a
check that never reports.

---

## 7. Versioning

**Decision**: **GitVersion** in `GitHubFlow`/mainline mode, run in CI via `gittools/actions`, with the
computed version stamped into `InformationalVersion` and echoed in the job summary. Tags matching
`v*.*.*` on `main` produce release versions.

**Rationale**: FR-039 forbids a hand-maintained version anywhere, and FR-041 requires each deployable
to report what it was built from. GitVersion derives both from history, and mainline mode suits
trunk-based development with short-lived branches, which is the branching model chapter 00 teaches.
Reading the version off `InformationalVersion` at startup means the health endpoint reports the real
build, not a constant someone forgot to update.

**Alternatives considered**:

- *Nerdbank.GitVersioning* — a good tool, but it keeps `version.json` in the repository, which reads
  as a hand-maintained version even though the build number is derived. Given FR-039's wording and
  SC-008's "zero tracked files contain a hand-maintained version number", GitVersion's
  configuration-light setup is the cleaner fit.
- *Manual `<Version>` in `Directory.Build.props`* — rejected by FR-039.

**Verify during implementation**: FR-040 requires a tag on a non-main commit *not* to produce a
release version. Confirm GitVersion's behaviour for this case with a scratch branch and tag before
claiming the requirement is met — this is the one versioning rule that is easy to assume and easy to
get wrong.

---

## 8. Documentation site

**Decision**: **MkDocs Material**, `docs/` as `docs_dir`, built with `--strict`, dependencies pinned
in `docs/requirements.txt`, deployed to GitHub Pages by `docs.yml` on push to `main` using
`actions/deploy-pages`.

**Rationale**: `--strict` turns a broken internal link or an unresolved navigation entry into a
non-zero exit, which is what makes FR-024 real — the same command runs in the pull request job and in
the deploy job, so what blocks a pull request is exactly what would have been published. Material
gives search, code copy and admonitions without custom work, and Mermaid via `pymdownx.superfences`
covers the architecture diagrams the roadmap already draws in ASCII.

**Alternatives considered**:

- *DocFX* — rejected in ADR-0007. It is the better choice for API reference generated from XML
  comments, which this guide does not need, and its authoring experience for long prose is worse.
- *A separate link-checking step* — unnecessary for internal links, which `--strict` covers. External
  link checking is deliberately *not* added: it makes the build fail for reasons outside the
  repository's control, which would undermine FR-013's premise that a red check means the author has
  work to do.

**Verify during implementation**: `--strict` catches broken *internal* Markdown links and nav
entries; confirm the behaviour for links to anchors within a page, which is the common case in
chapter 00, and add a link-checking plugin only if anchors are not covered.

**Resolved (2026-12-08, T041)**: probed against mkdocs 1.6.1 + mkdocs-material 9.8.2. `--strict`
alone catches a link to a **file** that does not exist (exit 1) but **not** a link to an anchor that
does not exist — neither `[x](#no-such-anchor)` on the same page nor `[x](index.md#no-such-anchor)`
on another; both built clean with exit 0. No third-party plugin was needed to close the gap: MkDocs
1.6 has its own `validation:` block, and setting `anchors: warn` (plus `omitted_files`,
`absolute_links` and `unrecognized_links`) turns both cases into warnings, which `--strict` then
promotes to failures — re-probed, exit 1 with a message naming the missing anchor. External links
remain unvalidated, for the reason given above.

---

## 9. Licensing

**Decision**: **MIT** for code (`LICENSE`), **CC BY 4.0** for prose, stated on the site. The site
states licence obligations for **two** third-party components, not one:

- **Duende IdentityServer** (Phase 1) — commercial licence required above a revenue threshold; the
  fully-open alternative is **OpenIddict**.
- **Seq** (this phase, local development only) — Seq is *not* open source. It is commercial software
  distributed under a free licence for individual and development use, which covers a learner running
  it locally but would not cover an organisation running it as shared infrastructure. The fully-open
  alternative is **Grafana Loki with Grafana**. This was missed on the first pass of this document
  and is corrected here in the open, because under Principle II stating the obligation is itself part
  of the deliverable.

**Rationale**: Principle II requires licence obligations to be stated in docs, and FR-025 requires it
on the site specifically. Stating the Duende position *now*, a phase before any Duende code exists,
means a reader evaluating whether to follow the guide commercially learns the cost before investing
time rather than after. The repository currently contains a `LICENSE` file that must be checked and
replaced if it is not MIT — flagged as a task, not assumed.

**Alternatives considered**: *Apache-2.0* — fine, and its patent grant is a real advantage for
production code, but MIT is shorter and this repository's value is pedagogical rather than
patentable. *A single licence for both code and prose* — rejected: CC BY is the better fit for a
guide, and the split is itself worth a sentence in chapter 00.

---

## 10. Open question deferred to implementation

**xUnit version.** The constitution names xUnit without pinning a major version. xUnit v3 changed the
project shape (tests are executables, different runner packages). Pick one at implementation time,
pin it in `Directory.Packages.props`, and record the choice in chapter 00 rather than leaving the two
possible shapes ambiguous for a reader. This does not block any requirement either way.

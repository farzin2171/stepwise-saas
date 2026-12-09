# 00 — How this guide works, and the SDLC we follow

This chapter is about the repository rather than the product. Nothing in it builds a
feature; everything in it is what the features will be built *with*. If you are here to
learn how a multi-tenant platform works, start at
[phase 1](../roadmap.md#the-monolith-stage-phases-0-to-9) and come back when something in
the process puzzles you.

It is worth reading anyway, because the process is half of what this guide is trying to
teach. Most explanations of a system describe the result. This one tries to show the
decisions, the checks that keep them honest, and the places where the first attempt was
wrong.

## The repository layout, and why it is shaped that way

Five top-level folders, each answering one question:

| Folder | Question |
|---|---|
| `src/` | What runs |
| `tests/` | What proves it |
| `docs/` | What explains it |
| `deploy/` | What it runs on locally |
| `.github/` | What governs it |

That split is not decoration. A reader looking for "how is this deployed locally" should
not have to guess between three plausible folders, and a contributor adding a check should
not have to wonder whether it belongs beside the code.

### Three deployables before a single feature

`src/` holds three [deployables](../CONTEXT.md): the identity gateway, the platform API,
and the portal's backend-for-frontend. All three exist, start, and answer health checks
while having no behaviour at all.

Creating them now rather than when they are needed is deliberate. Each is a separate trust
boundary — the identity gateway holds signing keys and faces the public internet, the
backend-for-frontend holds user sessions, the platform API holds tenant data — and
boundaries are far cheaper to draw before there is code sitting across them. Standing them
up empty also means the first feature is written into a shape that already exists, instead
of a shape invented under deadline.

### Modules, and the rule that keeps them separable

Inside the platform API, capabilities are [modules](../CONTEXT.md): tenants, users,
authorization. Each is three projects —

- **Contracts** — what crosses the boundary. Requests, responses, identifiers. No
  behaviour.
- **Core** — the domain logic. May reference its own Contracts and nothing else.
- **Infrastructure** — the adapters: database, HTTP clients, anything with an address.

and exactly one rule governs them: **a module may reference another module only through its
Contracts project, and only a host may compose a module's Infrastructure.**

Modules live under `src/Platform/Modules/` rather than beside the hosts, because
[extraction in phase 10](../roadmap.md#the-services-stage-phases-10-and-11) lifts a whole
module folder out intact. The directory layout is a rehearsal for a move that may or may
not happen — and [ADR-0002](../adr/0002-monorepo-and-modular-monolith.md) explains why the
guide starts as a monolith rather than ending as one.

The rule is enforced by tests in the normal suite, not by review. Conventions do not
survive deadlines; a failing build does.

### Building blocks

`src/BuildingBlocks/` holds shared technical capability with no business meaning: today,
logging setup and health-check registration. The test for whether something belongs there
is simple — if it would need to know what a tenant *is*, it belongs in a module instead.

Only one building block exists. Others arrive with the phase that needs them, rather than
being created speculatively, because an unused abstraction is a guess that nobody has to
defend.

## The workflow every phase follows

Every feature goes through the same six steps, and the artifacts of each are committed
beside the code under `specs/<nnn>-<name>/`:

| Step | Produces | What it is for |
|---|---|---|
| **specify** | `spec.md` | What must be true when this is done, in terms a user would recognise. No technology. |
| **clarify** | answers written back into `spec.md` | Questions whose answer changes the work — asked once, recorded, so no assumption is made silently later. |
| **plan** | `plan.md`, `research.md` | How it will be built, which alternatives were rejected, and which principles the approach strains. |
| **tasks** | `tasks.md` | The work, ordered, grouped by user story, each item small enough to be clearly finished or clearly not. |
| **analyze** | a report | A cross-check of spec against plan against tasks: contradictions, gaps, requirements with no task. |
| **implement** | the code, and `[X]` in `tasks.md` | The build, one phase at a time. |

### Why the ceremony

Because the artifacts are part of the guide. A reader can see what was specified, what was
unclear, what was considered and rejected, and what was actually built — and where those
four disagree. None of that survives being reconstructed afterwards.

Two properties matter more than the format. **Specification before plan** keeps the
question "what must be true?" separate from "which library?", so the second cannot quietly
answer the first. **Clarifications are written into the spec**, not left in a conversation,
so an assumption has to be stated to be made.

The process is not sacred. A typo fix needs none of it. What earns the full sequence is
work that adds behaviour someone could be surprised by.

### What the research file is for, specifically

`research.md` records decisions *and* the things that still need proving. Several entries
in this phase carried a line beginning "Verify during implementation", and each was closed
by running something rather than by reasoning about it. Two were closed in the wrong
direction — the behaviour was not what the decision had assumed — and those are the
entries that earned the file its place. See
[the evidence below](#evidence-recorded-in-this-chapter).

## Every automated check, and what it protects against

Five checks must pass before anything reaches `master`. The useful way to read the list is
not "what does it run" but "what goes wrong in a repository that does not have it".

| Check | Runs | Protects against |
|---|---|---|
| `build-test` | restore, build, format check, tests | The ordinary ways a change breaks: compile errors, failing tests, and style drift that turns every later diff into noise |
| `docs` | `mkdocs build --strict` | A published site whose cross-references are dead, so nobody trusts a link |
| `codeql` | C# static analysis | Vulnerability classes a reviewer reliably misses — injection, unsafe deserialization, leaked data |
| `dependency-review` | the dependency diff | A new dependency arriving with a known vulnerability, blocked at the moment it is introduced rather than found later by a scanner |
| `pr-title` | Conventional Commits | A history that cannot be read or versioned, since squash-merge makes the title the commit message |

### Three properties of the set, each one deliberate

**No check reads a secret.** This is why a fork's pull request runs the identical set
rather than a quietly reduced one. A reduced set produces a green tick that verified
nothing, which is worse than a red one. It is also a constraint on everything added later:
a future check needing a secret cannot be made required.

**Nothing outside the repository's control is required.** External link checking was
considered and rejected for this reason. A red check must mean the author has work to do.
The moment it can also mean "someone else's server is down", people learn to re-run it
without reading it, and the signal is gone.

**A check that cannot fail is not a check.** `dotnet test` exits 0 when it discovers no
tests at all, so a deleted or broken test project would have reported success. The
`build-test` job therefore parses the test results file and fails if the count is zero.
This was verified by trying it: a missing directory, a missing results file, and a run with
zero tests each produce a non-zero exit.

### One gate is human, and will stay that way for now

The constitution's fourth principle says a change ships with the documentation that
explains it, and that the [glossary](../CONTEXT.md) stays the single source of truth for
the project's vocabulary. **No automated check enforces this.** There is no required check
in the list above for it, and that is a decision rather than an oversight.

The reason is that no tool can judge whether prose matches code. A check could verify that
*some* file under `docs/` changed whenever a file under `src/` did, which would be
satisfied by a whitespace edit and would train people to make one — the worst outcome, a
green check that certifies a habit of gaming it.

What makes the obligation reviewable rather than merely remembered is that the pull request
template asks the two questions in writing:

- Documentation updated — or **not needed**, because:
- Glossary updated — or **not needed**, because:

"Not needed" is a legitimate answer. An unexplained "not needed" is not, and that is what a
reviewer is looking at.

**What would have to change to automate it.** The honest answer is that the check would
have to be able to tell whether a documented claim is still true, which means the claims
would have to be executable. Two paths exist and both are real work: extract the code
samples from the chapters and compile them in the test suite, so a sample that stops
compiling fails the build; and assert that every term used in a chapter has a glossary
entry, which is mechanical and would have caught a real omission more than once. Neither
checks whether the prose *means* the right thing. If this gate is ever automated it will be
those two narrow checks plus the same human review, not a replacement for it.

## Branching, versioning and releases

Trunk-based development. `master` is always releasable, every change arrives through a
short-lived branch and a pull request, and nobody pushes to `master` — including the
maintainer, because the ruleset forbids it rather than because of an agreement.

"Short-lived" means days. A branch open long enough to need a second merge from `master` is a
branch that should have been two pull requests.

### Rules are code

Branch protection lives in `.github/rulesets/main.json` and is applied with
`pwsh ./scripts/apply-ruleset.ps1`. Clicking the same change into a settings page leaves no
record of what changed, when, or why, and cannot be reproduced on a fresh clone of the
project.

One rule in that file is set to a value that looks wrong, and the file says why: approving
reviews are **not** required. GitHub forbids self-approval, so a one-maintainer project
that required an approval would make the maintainer's own changes unmergeable — and a rule
that cannot be satisfied gets switched off, not obeyed. The condition that reverses it is
named in the file: a second person gaining merge rights. The practical consequence is
stated plainly in `CONTRIBUTING.md` rather than buried: outside pull requests are reviewed
as a matter of practice, not because the platform enforces it.

### Versions come from git

No tracked file in this repository contains a version number anyone maintains by hand. The
version is derived by GitVersion from history and tags, stamped into each assembly at build
time, and reported by each deployable at startup and on its readiness endpoint.

A build that was not produced by the pipeline reports `unknown (not built from git)` rather
than a number. That matters more than it looks: the .NET SDK stamps `1.0.0+<commit>` on any
assembly that does not set a version, and on a health endpoint that reads exactly like a
real release.

### Checking that no version number is maintained by hand

The project's claim is that no tracked file contains a version number anyone has to
remember to change. A claim like that decays quietly, so here is the command that checks
it. Run it from the repository root:

```bash
# Every file git would track, minus the generated site and the spec folder,
# searched for a *declared* product version.
{ git ls-files; git ls-files --others --exclude-standard; } |
  sort -u |
  grep -vE '^(site/|specs/)' |
  tr '\n' '\0' |
  xargs -0 grep -nIE \
    -e '<(Version|VersionPrefix|VersionSuffix|AssemblyVersion|FileVersion|InformationalVersion)>[^<$]' \
    -e 'Assembly(Version|FileVersion|InformationalVersion)Attribute[[:space:]]*\(' \
    -e '^[[:space:]]*[Vv]ersion[[:space:]]*[:=][[:space:]]*"?[0-9]+\.[0-9]+'
```

Three things about it are deliberate:

- It searches **declarations**, not anything that looks like a version. A test fixture
  containing the string `1.4.0-7` is not a version somebody maintains, and a check that
  flags it teaches people to ignore the check.
- It uses `git ls-files`, so build output under `bin/` and `obj/` is out of scope. Those
  directories are full of generated `AssemblyInfo.cs` files carrying version attributes —
  which is the mechanism working, not a violation of it.
- Pinned **dependency** versions are not product versions and are not matched.
  `Directory.Packages.props` and `docs/requirements.txt` pin deliberately, and a pinned
  dependency is a decision recorded, not a chore deferred.

Last run on 2026-12-08: one match, and it is expected —

```text
.specify/workflows/speckit/workflow.yml:5:  version: "1.0.1"
```

That is the Spec Kit tooling's own schema version, which belongs to the tool rather than to
this product. Nothing in `src/`, `tests/`, the build files or the workflows declares a
version. The real versions come from GitVersion at build time.

### What a tag produces, verified rather than assumed

`GitVersion.yml` claims that a `v*.*.*` tag on `master` yields a release version and the
same tag elsewhere does not. That is the versioning rule most easily assumed and most
easily wrong, so it was tested in a throwaway clone rather than trusted:

| Situation | Version produced | Release? |
|---|---|---|
| `master`, no tag | `0.1.0-3` | no |
| `v1.0.0` tagged on a `master` commit | `1.0.0` | **yes** |
| `v2.0.0` tagged on a commit off `master` | `2.0.1-side.1+0` | no |
| back on `master`, with that stray `v2.0.0` still in the repository | `1.0.0` | yes, unchanged |

The last row is the one worth keeping. A tag pushed to the wrong branch does not quietly
raise `master`'s version — it stays on the branch it was pushed to, and it cannot produce a
release version there.

One detail in the configuration looks like an error and is not. The trunk is declared under
a key called `main`:

```yaml
branches:
  main:
    regex: ^master$
```

In GitVersion's configuration, `main` is the name of the *trunk role* inherited from the
GitHubFlow preset — it is not a git branch name. The `regex` is what matches a real branch.
Renaming the key to `master` would quietly detach these settings from the preset's trunk
rules and give feature-branch behaviour to the trunk.

## How to read an architecture decision record

A decision record captures one choice at the moment it was made. The records live in
[`docs/adr/`](../adr/index.md) and every one has the same four parts: context, decision,
rejected alternative, consequences.

**Read the rejected alternative first.** A decision tells you what someone did. The
alternative they argued against tells you what they were weighing — which is what you
actually need in order to judge whether their reasoning still holds in your situation. A
record whose alternative is a strawman is a record that was written to justify rather than
to remember, and you can spot one in about ten seconds.

**Read the consequences for the bad half.** Every record here is required to say what got
harder, not only what got easier. A record with only good consequences is an
advertisement.

**Records are never edited to change their decision.** When a decision changes, a new
record supersedes the old one and the old one gets a pointer forward. That is the whole
mechanism, and it is why the reasoning stays readable: nothing in the history has been
rewritten to agree with the present. Chapters are the opposite — they are maintained, and
describe how things are now. Keeping the two apart lets each have the property it needs.

**Gaps in the numbering are deliberate.** 0004 and 0006 are reserved for decisions already
taken but not yet lived with — the token server and the cloud runtime. Writing them today
would mean writing a consequences section from guesswork. The
[index explains the convention](../adr/index.md#numbering) so a gap does not read as a lost
file.

## Evidence recorded in this chapter

Claims above are cheap. This section is what was actually run, including the parts that did
not go as expected. Where a requirement was verified by trying to break it rather than by
asserting it holds, that is said explicitly — and where something is *not* yet verified,
that is said too.

### Module boundaries are enforced, and the enforcement was tested

The project-reference rules in `tests/Stepwise.ArchitectureTests` were verified by
deliberate violation rather than by assertion alone: a reference was added from
`Stepwise.Modules.Users.Core` to `Stepwise.Modules.Tenants.Core`, `dotnet test` failed with

```text
[modules-talk-through-contracts] Module 'Users' must not reference module 'Tenants'
through 'Stepwise.Modules.Tenants.Core'. ... A module may reference another module only
through its Contracts project ('Stepwise.Modules.Tenants.Contracts').
```

and the reference was reverted. The failure message is itself under test, against synthetic
project graphs, so the requirement that it names both modules cannot quietly regress.

### One rule currently passes without inspecting anything

The type-level rules, which use NetArchTest over the compiled module assemblies, run against
assemblies that contain **zero types** — no module has any code yet. They therefore pass
without rejecting anything, and that is not evidence of a boundary being held. A test asserts
that the type count is zero, so the first type added to any module breaks it deliberately and
forces the rules to be re-read against real code. The package itself is .NET 10 compatible;
there is no gap in tooling to report, only a gap in subject matter.
### Dependency updates arrive mergeable, which took one non-obvious setting

Dependabot watches five ecosystems weekly and groups each one into a single pull request.
The coverage was checked against the files actually in the repository rather than assumed:

| Ecosystem | Covers |
|---|---|
| `nuget` at `/` | `Directory.Packages.props` — central package management, so every version for all fifteen projects lives in one file |
| `dotnet-sdk` at `/` | `global.json`, the pinned SDK |
| `github-actions` at `/` | the four workflows, including the commit SHAs their actions are pinned to |
| `docker-compose` at `/deploy` | the local environment's images |
| `pip` at `/docs` | `docs/requirements.txt` |

Nothing else in the repository is a package manifest: there is no `package.json`, no
Dockerfile, no Terraform.

Two details are worth knowing because getting either wrong fails quietly rather than
loudly:

- **`github-actions` must use `directory: /`.** Dependabot looks inside `.github/workflows`
  itself. Writing `/.github/workflows` finds nothing and reports no error, which presents
  as "Dependabot just doesn't work on this repository".
- **The ecosystem for a Compose file is `docker-compose`, not `docker`.** The `docker`
  ecosystem reads Dockerfiles and Kubernetes manifests; aimed at a folder holding only a
  Compose file it reports that it found neither.

The third detail is the one that would have bitten hardest. Dependabot's default pull
request title is `Bump X from 1 to 2`, and the `pr-title` required check rejects it — it is
not Conventional Commits, and the subject starts with a capital. Every update pull request
would have arrived permanently unmergeable, and the obvious fix, exempting Dependabot from
the check, would have been the wrong one: an update that cannot pass the rules is an update
nobody should merge. Setting `commit-message.prefix` on each entry turns the title into
`chore(deps): bump x from 1 to 2`, which passes. Checked against the check's own
configuration rather than by eye:

```text
PASS | chore(deps): bump actions/checkout from 5 to 6
PASS | ci(deps): bump gittools/actions from 4.7.2 to 4.7.3
PASS | docs(deps): bump mkdocs-material from 9.8.2 to 9.9.0
PASS | chore(deps): bump the dotnet group with 3 updates
FAIL | Bump actions/checkout from 5 to 6     <- the default title
```

Update pull requests are subject to the same required checks as any other, because the
ruleset applies to the branch being merged into and not to who opened the pull request. No
check reads a secret, so none of them behaves differently for Dependabot than for a person.


### How long the whole thing actually takes

SC-001 gives a new reader fifteen minutes from clone to a green build, excluding
prerequisite installs. Measured on a clean copy with an **empty** package cache, so nothing
was already downloaded:

| Step | Time |
|---|---|
| `dotnet restore` (cold cache) | 16s |
| `dotnet build` | 6s |
| `dotnet test` (38 tests, all green) | 4s |
| **clone to green** | **26s** |
| `dotnet format --verify-no-changes` | 14s |
| Python environment + pinned docs dependencies (cold) | 38s |
| `mkdocs build --strict` | 1s |

Comfortably inside the budget, on a repository that does nothing yet — which is the point
at which to measure, because every later phase only adds. The number to watch is not the
total but its shape: restore is already the largest single step at roughly two-thirds of
the build time.

`research.md` §5 says to add NuGet caching to the pipeline if restore comes to dominate.
It dominates proportionally and not absolutely, so caching has been left out: sixteen
seconds does not justify a cache key that can go stale and produce a confusing failure.
Revisit when restore is a meaningful fraction of the ten-minute check budget rather than a
meaningful fraction of thirty seconds.

These timings are local. The pipeline's own budget (SC-006, ten minutes to report on a pull
request) cannot be measured until the pipeline has run; see the table below.

### The five demonstration pull requests — NOT YET RUN

SC-004 requires that each blocking check be shown blocking, once, on a real pull request,
with the result recorded here. This cannot be done from a working copy: it needs the
repository to exist on GitHub with its ruleset applied, which is the one-time setup in
[the quickstart](https://github.com/farzin2171/stepwise-saas/blob/master/specs/001-repo-foundation/quickstart.md).

Until those runs happen this table is empty, and an empty table is the honest state. A
chapter that described results nobody had produced would be the exact failure this whole
apparatus exists to prevent.

| Deliberate defect | Expected to be caught by | Result | Run |
|---|---|---|---|
| A failing unit test | `build-test` | — | — |
| A formatting violation | `build-test` | — | — |
| A module referencing another module's `Core` | `build-test` | — | — |
| A broken internal documentation link | `docs` | — | — |
| A pull request titled `updated stuff` | `pr-title` | — | — |

Two of the five have already been shown to fail locally, which is evidence of the rule but
not of the gate: the cross-module reference was
[verified by deliberate violation](#module-boundaries-are-enforced-and-the-enforcement-was-tested),
and the bad title was checked against the title rule's own configuration
[below](#dependency-updates-arrive-mergeable-which-took-one-non-obvious-setting). What
remains unproven for all five is the part only GitHub can demonstrate: that a red check
actually prevents the merge.

# Contributing to Stepwise SaaS

This repository is a guide that happens to compile. A change here is usually two
things at once — some code, and the explanation of why that code is shaped the
way it is — and the conventions below exist to keep those two from drifting
apart.

Contributions are welcome, including the kind that says "chapter 00 lost me on
the second page".

## Before you start

- For a **bug**, open an issue. Three templates are offered; pick the closest.
- For a **feature**, open a feature issue. It starts the conversation; it does
  not become the work item. See [the workflow](#the-spec-kit-workflow) below.
- For a **security problem**, do not open an issue at all — see
  [SECURITY.md](SECURITY.md).
- For a **typo or a broken link**, just open the pull request. No issue needed.

## Running it locally

The README has a "Run it locally" section that goes from a clean machine to a
green build. In short:

```bash
docker compose -f deploy/docker-compose.yml up -d   # PostgreSQL and the log viewer
dotnet build Stepwise.slnx
dotnet test Stepwise.slnx
```

Before you push, run what the pull request will run:

```bash
dotnet format Stepwise.slnx --verify-no-changes     # the formatting check
dotnet test Stepwise.slnx                           # unit + architecture tests
mkdocs build --strict                               # the docs build, if you touched docs/
```

Those three commands are the same ones CI runs, so a green local run is a
reliable predictor rather than a hopeful one.

## Branches

Trunk-based development: `master` is always releasable, and every change reaches
it through a short-lived branch and a pull request. Nobody pushes to `master`,
including the maintainer — the ruleset forbids it.

Name a branch after the work, lower-case, hyphen-separated:

| Work | Branch |
|---|---|
| A feature with a specification | `001-repo-foundation` — the spec directory name, which is what Spec Kit creates |
| A fix | `fix/health-check-returns-500` |
| Documentation only | `docs/clarify-chapter-00-layout` |
| Chores, dependencies, tooling | `chore/bump-mkdocs-material` |

Short-lived means days, not weeks. A branch that is open long enough to need a
merge from `master` twice is a branch that should have been two pull requests.

## Commit messages and pull request titles

The **pull request title** follows
[Conventional Commits](https://www.conventionalcommits.org/) and is enforced by
the `pr-title` check. This repository merges by squash, so the title becomes the
commit message on `master` — checking the title is checking the history.

```text
<type>(<optional scope>): <subject>

feat(tenants): add the tenant catalog endpoint
fix(identity): return 503 from readiness while the database is unreachable
docs: explain why the browser never holds an access token
ci: pin every third-party action to a commit SHA
```

The types accepted, which match the list in
[`.github/workflows/pr-title.yml`](.github/workflows/pr-title.yml):

| Type | For |
|---|---|
| `feat` | New behaviour someone can use |
| `fix` | A defect in existing behaviour |
| `docs` | The guide, the glossary, the decision records |
| `test` | Tests only, with no production change |
| `refactor` | Behaviour unchanged, shape improved |
| `perf` | Behaviour unchanged, faster |
| `build` | The build, the solution, dependencies |
| `ci` | Workflows, rulesets, scripts |
| `chore` | Everything else that is not any of the above |
| `revert` | Undoing a previous change |

The subject starts with a lower-case letter, has no trailing full stop, and is
written in the imperative — "add the endpoint", not "added" or "adds". Scopes
are optional and free-form; the areas of this repository change every phase, so
a fixed list of scopes would be wrong within two.

**Commit messages on your branch are yours.** They are squashed away, so write
whatever helps you. If a change is genuinely two changes, that is a sign it
wants to be two pull requests, not one commit message trying to cover both.

## The Spec Kit workflow

Every feature in this repository is built the same way, and the artifacts of
that process are committed alongside the code:

```text
specify → clarify → plan → tasks → analyze → implement
```

| Step | Produces | What it is for |
|---|---|---|
| `specify` | `specs/<nnn>-<name>/spec.md` | What must be true when this is done, in terms a user would recognise. No technology. |
| `clarify` | Answers recorded back into `spec.md` | Questions whose answer changes the work, asked once and written down — so an assumption cannot be made silently in the implementation. |
| `plan` | `plan.md`, `research.md`, and design notes | How it will be built, which alternatives were rejected, and which constitution principles the approach strains. |
| `tasks` | `tasks.md` | The work, ordered, grouped by user story, each item small enough to be finished or clearly not. |
| `analyze` | A report, not a file | A cross-check of spec against plan against tasks: gaps, contradictions, requirements with no task. |
| `implement` | The code, and `[X]` in `tasks.md` | The build, one phase at a time. |

Why so much ceremony for a teaching repository? Because the artifacts are
themselves part of the guide. A reader can see what was specified, what was
unclear, what was considered and rejected, and what was actually built — and
where those four disagree. That record is the thing this project is trying to
teach, and it does not survive being reconstructed afterwards.

You are not required to drive the whole workflow to contribute. A fix or a
documentation change needs none of it. But a change that adds behaviour should
be able to point at the specification it serves.

## Documentation and the glossary are part of the change

The constitution's fourth principle — one source of truth — means a change
arrives with the documentation that explains it, in the same pull request.

No automated check can judge whether prose matches code, so **this gate is
human**. What makes it reviewable rather than merely remembered is the pull
request template: it asks, in writing, whether documentation was updated and
whether the glossary was updated, and "not needed" is an acceptable answer when
accompanied by the reason.

The glossary, [`docs/CONTEXT.md`](docs/CONTEXT.md), is the single source of
truth for the project's vocabulary. Update it when you introduce a term — and
especially when you *build* something a term was defined **provisionally** for.
A provisional definition was written from the roadmap before the thing existed;
the pull request that makes it exist must either confirm the wording unchanged
or amend it. Leaving it provisional once it is real is how a glossary starts
lying.

## How pull requests are reviewed and merged

Open the pull request against `master` and fill in the template. Then:

1. The required checks run — the same set for a fork as for a branch in this
   repository, because no check reads a secret.
2. The maintainer is requested as a reviewer automatically, via
   [`.github/CODEOWNERS`](.github/CODEOWNERS).
3. Once the checks are green and the review is done, the pull request is merged
   by **squash**. Linear history, no merge commits.

### One honest note about approvals

This project currently has a single maintainer, and GitHub does not allow anyone
to approve their own pull request. A rule requiring one approving review would
therefore make the maintainer's own changes unmergeable — and a rule that cannot
be satisfied is a rule that gets switched off, not a rule that gets obeyed.

So the ruleset sets `required_approving_review_count` to **0**. The practical
consequence is worth stating plainly rather than burying:

> **An outside pull request is reviewed by the maintainer as a matter of
> practice, not because the platform enforces it.** Nothing in the repository's
> configuration would stop a maintainer from merging an unreviewed change.

The condition that reverses this is named in
[`.github/rulesets/README.md`](.github/rulesets/README.md): the day a second
person has merge rights, the approval requirement is turned on, and
`CODEOWNERS` stops being informational and starts gating.

What *is* enforced, for everyone including the maintainer: changes arrive by
pull request, every required check passes, history stays linear, and `master`
cannot be force-pushed or deleted.

## Repository rules are code

Branch protection lives in [`.github/rulesets/main.json`](.github/rulesets/main.json)
and is applied with one command:

```powershell
pwsh ./scripts/apply-ruleset.ps1
```

Change the file, open a pull request, apply it after merge. Clicking the same
change into the settings page leaves no record of what changed, when, or why.

## Licensing of what you contribute

Code is MIT-licensed; the prose under `docs/` is CC BY 4.0. Opening a pull
request means you are offering your contribution under those terms, and that it
is yours to offer.

One rule has no exceptions. This is a **clean-room** project: it must contain no
proprietary code, configuration, names, URLs, identifiers or packages from any
employer, yours or anyone else's. Reproduce the *idea* — a tenant catalog, a
claims-enrichment call — never an implementation, and never a name that would
identify where you saw it.

# ADR-0003 — GitHub and GitHub Actions

| | |
|---|---|
| **Status** | Accepted |
| **Date** | 2026-12-08 |
| **Phase** | 0 — Foundations and SDLC |
| **Implements** | [D1 — Code host and pipeline platform](../roadmap.md#d1-code-host-and-pipeline-platform) |

## Context

This repository is public and is meant to be read, cloned and contributed to by people with
no relationship to the project. That makes the host a product decision rather than an
internal one: whatever it is, a reader has to already have an account there, or the guide
loses them before chapter 00.

The foundation also needs several things to exist in the same place and interlock: pull
request checks, a protected trunk whose rules are defined as code rather than clicked,
dependency scanning, secret scanning, code scanning, automated dependency updates, and
somewhere to publish the documentation site. Assembling those from separate vendors is
possible and is more to explain.

Two constraints are specific to this project. Fork pull requests must run the complete set
of checks — a reduced set for outside contributors produces a green tick that verified
nothing. And no check may depend on a secret, because a secret is exactly what a fork
cannot have.

## Decision

We host the repository on GitHub and run every automated check in GitHub Actions.

Branch protection is expressed as a repository ruleset committed to
`.github/rulesets/main.json` and applied with a script, not configured by hand. The
documentation site is published to GitHub Pages by a workflow, authenticated with a
short-lived token minted for the run rather than a stored credential. Dependabot proposes
dependency and action upgrades. CodeQL scans on every pull request and weekly.

Every third-party action is pinned to a full commit SHA, with the tag it resolved from kept
as a trailing comment.

## Rejected alternative

**Azure DevOps.** Its pipeline templating is more capable than Actions' reusable workflows,
its approval and environment model is better suited to the release promotion that phase 5
introduces, and its board and repository features are more integrated.

It was rejected on reach. A public teaching repository lives or dies on how easily a
stranger can read it, fork it and open a pull request, and GitHub is where those strangers
already are. The template engine is better; the audience is smaller. For a product with an
internal audience the balance would plainly go the other way — which is the reason to
revisit this if the project's audience ever changes.

Pinning actions to SHAs rather than tags was not an alternative so much as a correction:
tags are mutable, so a tag reference is a standing invitation to have code swapped
underneath the build.

## Consequences

- A contributor needs one account to read the code, run the checks, file an issue and read
  the docs.
- Rules live in the repository, so a change to branch protection is reviewable, has a
  history, and can be re-applied to a fresh clone of the project with one command.
- No workflow reads a secret, so a fork's pull request runs the identical required set.
  This is a constraint on everything added later, not just a property of today's
  workflows — a future check that needs a secret cannot be made required.
- Actions pinned to SHAs do not drift, and do not pick up upstream fixes either. Dependabot
  proposes the moves; somebody still has to merge them.
- The project is tied to one vendor for source, CI, package scanning and site hosting. That
  concentration is the cost. The code and the docs are portable; the workflows and the
  ruleset are not, and moving would mean rewriting both.
- GitHub Actions' free tier applies to public repositories. If this repository ever became
  private, the economics change.

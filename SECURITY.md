# Security policy

Stepwise SaaS is an educational repository. Nothing here is a hosted service, so
there is no production system to attack — but the repository ships code that
readers are invited to run and to copy into their own projects, and a flaw in it
can travel. Reports are welcome and taken seriously.

## Reporting a vulnerability

**Please do not open a public issue for a security problem.**

Use GitHub's private vulnerability reporting:

> **[Report a vulnerability privately](https://github.com/farzin2171/stepwise-saas/security/advisories/new)**

That link opens a draft security advisory visible only to you and the
maintainer. If you cannot use it — it requires a GitHub account — open a public
issue that says only *"I would like to report a security issue privately"*, with
no details, and you will be invited to a private advisory.

There is deliberately no email address on this page. An address published in a
public repository is an address that collects spam and, in a clean-room project,
one more piece of personal information than the project needs.

## What to include

Whatever you have. The most useful report explains what an attacker could do,
not only what looks wrong — and a report with a flawed proof of concept is far
better than one that was never sent.

- Where the problem is: the file, the workflow, the dependency.
- What an attacker could achieve, and what access they would need to start.
- How to reproduce it, if you can.

## What to expect

This project has one maintainer and no service-level agreement. Expect an
acknowledgement within a week. If the report is valid you will be credited in
the advisory and in the fix, unless you ask not to be.

## Scope

**In scope** — anything in this repository:

- Source code, including example and teaching code. Teaching code that models an
  insecure pattern without saying so is itself a bug worth reporting: a reader
  copying it is exactly the harm this project could cause.
- GitHub Actions workflows: injection through untrusted input, over-broad
  `permissions:`, an unpinned or compromised action.
- The local development environment in `deploy/`, where a default that is
  convenient locally would be dangerous if it reached a shared environment.
- Dependencies, and the licence and provenance claims the documentation makes
  about them.
- Secrets, credentials or proprietary identifiers committed by mistake. Report
  these privately even if they look like placeholders.

**Out of scope:**

- The published documentation site, which is static content on GitHub Pages.
- Vulnerabilities in GitHub, Docker, PostgreSQL, Seq or any upstream project.
  Report those to their maintainers; if this repository's configuration makes
  such a flaw worse, that configuration *is* in scope and is worth reporting.
- Automated scanner output pasted without analysis. A finding you have thought
  about is welcome; a report that is only a tool's export is not.

## What is already done, and what is not

Being honest about the current posture saves you time:

- Secret scanning with push protection is enabled, and no workflow in this
  repository reads a secret.
- CodeQL analyses the C# on every pull request and weekly.
- Dependency review blocks newly introduced vulnerabilities on pull requests,
  and Dependabot proposes upgrades.
- Third-party actions are pinned to commit SHAs rather than mutable tags.
- There is **no** deployed environment, no threat model and no penetration test,
  because there is nothing deployed yet. Those arrive with the phase that
  deploys something; until then, do not read this repository's practices as a
  complete production posture.

# ADR-0007 — MkDocs Material for the documentation site

| | |
|---|---|
| **Status** | Accepted |
| **Date** | 2026-12-08 |
| **Phase** | 0 — Foundations and SDLC |
| **Implements** | [D5 — Documentation site generator](../roadmap.md#d5-documentation-site-generator) |

## Context

In this project the documentation is the product. The code exists to make the guide
concrete, not the other way round, so the site generator is not a peripheral tooling choice
— it decides how pleasant the main deliverable is to write and to read.

What the guide needs is long-form prose with code samples, admonitions, diagrams, search
and a navigable table of contents. What it does not need is API reference generated from
XML documentation comments: the audience is reading to understand a system, not to look up
a method signature.

One requirement is sharper than the rest. A broken internal link has to fail the build and
block the pull request. A documentation site that silently publishes dead links is a site
whose cross-references nobody trusts, and cross-references are most of what makes a guide
navigable.

## Decision

We build the site with MkDocs and the Material theme, from `docs/` as the source
directory, with Python dependencies pinned exactly in `docs/requirements.txt`.

The build runs as `mkdocs build --strict` in two places: the `docs` check on every pull
request, and the job that publishes to GitHub Pages. They are deliberately the same
command, so what blocks a pull request is exactly what would have been published.

`--strict` turns a broken file link, a missing navigation target or an unknown
configuration key into a non-zero exit. It does **not** catch a link to an anchor that does
not exist — verified by probe, not assumed — so MkDocs' own `validation:` block is
configured with `anchors: warn`, which `--strict` then promotes to a failure. External
links are deliberately not validated: a required check must fail only when the author has
work to do, and somebody else's server going down is not the author's work.

## Rejected alternative

**DocFX.** It is the .NET-native choice, it generates API reference from XML comments
directly, and it is what a .NET team would reach for by default.

It was rejected because its strength is the thing this guide does not want. Generated API
reference is a large feature to carry for a project that will never publish one, and its
authoring experience for long prose — the thing we do all day — is the weaker of the two.
Material's writing affordances, admonitions, content tabs, code annotations, are used on
nearly every page.

The reason could expire. If the platform ever ships a library that others consume, the
case for generated reference returns, and the honest answer then is probably both tools
rather than a swap.

## Consequences

- A broken internal link, including a broken anchor, fails a pull request. Cross-references
  can be trusted because the build will not tolerate a wrong one.
- The site publishes on merge with no manual step, from the same pinned dependencies the
  pull request used.
- The repository now has a second toolchain. A contributor touching documentation needs
  Python and a virtual environment, which the contribution guide has to explain, and
  Dependabot has a fourth ecosystem to watch.
- Material for MkDocs has announced end of life on 2027-05-05, with its maintained
  successor, Zensical, reading an existing `mkdocs.yml`. This is recorded rather than acted
  on: the pinned version is supported for well over a year, and migrating a small site is
  cheap whenever we choose to. It does mean this record has a known expiry date, which few
  do.
- Pinning exactly means a release cannot turn a green pull request red on its own. It also
  means upgrades are a deliberate act, which is what Dependabot is for.

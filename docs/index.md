# Stepwise SaaS

A step-by-step guide that builds a multi-tenant SaaS platform in public: an identity
gateway, a portal, and the tenant, user and authorization modules behind them — first as
a modular monolith in one repository, then, where it pays off, as separate services.

Every phase of the guide is a real pull request in a real repository, with the specification
that drove it, the decisions that shaped it, and the checks that proved it.

## Who this is for

Developers who can already write a web application and want to know what the other eighty
percent looks like: how tenants are isolated, why the browser never holds an access token,
what a required check is actually protecting, and when splitting a monolith is worth the
cost. You should be comfortable with C# and the command line. You do not need prior
experience with identity protocols, PostgreSQL or Azure — each arrives in the phase that
needs it.

## How to use it

Start with [the roadmap](roadmap.md) for the shape of the whole journey, then read
[chapter 00](guide/00-how-this-guide-works.md), which explains the repository layout, the
workflow every phase follows, and what each automated check defends against. The
[glossary](CONTEXT.md) carries the terms this project uses in one fixed sense.

You can read the guide without running anything. If you want to run it, the repository's
README has a "Run it locally" section that takes a clean machine to a green build.

## This is a clean-room, educational project

!!! info "Clean-room"

    Stepwise SaaS is written from public documentation and first principles. It contains
    no proprietary code, configuration, names, URLs or packages from any employer, past or
    present. Where it draws on experience of how such systems are built, it reproduces the
    *idea* — a tenant catalog, a backend-for-frontend, a claims-enrichment call — and never
    an implementation.

    It is a teaching artifact. It aims to be correct and honest about its limits, not to be
    a product you deploy as-is.

## Licences

Two licences, because the repository holds two kinds of thing. The **source code** is
licensed under the [MIT License](https://github.com/farzin2171/stepwise-saas/blob/master/LICENSE).
The **prose** — this site, and the README, contribution and security documents — is published
under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), so you may share and adapt
it, including commercially, as long as you give credit and say what you changed.

MIT is written for software and says little that is useful about a document; CC BY is
written for creative work, and its attribution requirement is the one that matters for a
guide people are encouraged to quote, translate and teach from.

Two third-party components the guide uses carry terms you should know about **before** you
follow it commercially, each with a fully-open alternative named:

| Component | When it appears | Licence position | Fully-open alternative |
|---|---|---|---|
| [Duende IdentityServer](https://duendesoftware.com/products/identityserver) | Phase 1, the identity gateway | Commercial product. Free for development and for organisations below a published revenue threshold; a paid licence is required above it. | [OpenIddict](https://documentation.openiddict.com/) |
| [Seq](https://datalust.co/seq) | This phase, local log viewer only | **Not open source.** Commercial software distributed under a free licence for individual and development use. That covers a learner running it on their own machine; it does not cover an organisation running it as shared infrastructure. | [Grafana Loki](https://grafana.com/oss/loki/) with [Grafana](https://grafana.com/oss/grafana/) |

Neither component is required to read the guide, and Seq is not required to run it — it is
a convenience for looking at structured logs locally, and the logs are written to the
console regardless.

Check the current terms with the vendor rather than trusting this table's date: thresholds
and editions change, and this page does not update itself.

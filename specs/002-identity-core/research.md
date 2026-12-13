# Phase 0 Research: Identity Gateway Core

**Feature**: 002-identity-core | **Date**: 2026-12-09

Everything the plan asserts about an external package is recorded here with the reasoning, so a
reader can tell a verified fact from a reasonable guess. Where verification failed, this document
says so rather than rounding up to confidence.

---

## 1. Token server version and .NET 10 support

**Decision**: Duende IdentityServer **8.1.x**, packages `Duende.IdentityServer` and
`Duende.IdentityServer.EntityFramework`, versions pinned in `Directory.Packages.props`.

**Rationale**: The 8.x line targets .NET 10 exclusively, which is what this repository builds
against. 8.1 is current (released 7 December 2026) and supported until November 2028. The 7.4 line
also supports .NET 10, but it is the previous major and starting a twelve-phase guide one major
behind would guarantee an upgrade chapter nobody asked for.

**Alternatives considered**:

- **7.4.x** — still supported and its .NET 10 support is real. Rejected: no benefit, and 8.x is
  where the documentation and samples are heading.
- **OpenIddict** — fully open source, no licence obligation, and the alternative this repository
  already names publicly. Genuinely in contention and argued properly in ADR-0004. Rejected for the
  guide's purpose: the stated aim is a platform modelled on a production identity gateway, and
  Duende is what that market standardised on, so a reader's transferable knowledge is larger. The
  cost — a commercial licence above a revenue threshold — is disclosed rather than hidden, which is
  what Principle II requires.

**Caveat worth carrying into ADR-0004**: Duende shipped a security patch (8.0.12) for three SAML
vulnerabilities. SAML is not used here and 7.x was unaffected, but it is a reminder that the licence
buys a support relationship, not only a legal right.

---

## 2. EF Core store registration — a renamed API

**Decision**: Register the stores with **`AddEntityFrameworkConfigurationStore`** and
**`AddEntityFrameworkOperationalStore`**.

**Rationale**: In IdentityServer 8.1 the older `AddConfigurationStore` / `AddOperationalStore`
methods were renamed to the `AddEntityFramework…` forms and the originals marked `[Obsolete]`. This
repository sets `TreatWarningsAsErrors` in `Directory.Build.props`, so calling the obsolete overload
is not a warning to tidy up later — it **fails the build**. The planning input specified the old
names; this is the one place where following the input literally would not compile.

**Alternatives considered**: Suppressing the obsolete warning with a pragma. Rejected: it would
model exactly the habit the warnings-as-errors setting exists to prevent, in the first feature that
could demonstrate it.

**Related finding, not adopted**: IdentityServer 8.1 also offers **Duende Storage 2.0**, a separate
first-party persistence layer supporting PostgreSQL, wired with `AddStorage(...)` plus
`AddConfigurationStorage()` / `AddOperationalStorage()`. Not used here. The constitution's technology
stack names EF Core with Npgsql, and the chapter's teaching value lies in showing migrations through
the same EF Core machinery every later module will use. Worth revisiting if the EF stores become the
legacy path.

---

## 3. Licence key behaviour when absent

**Decision**: Read the licence key from `Identity:LicenseKey`; leave it empty locally and in CI.

**Rationale**: Duende's licensing documentation states that the key is loaded and parsed at startup
and that, when none is configured, IdentityServer logs a warning and **startup continues**. Running
without a licence is explicitly permitted for development and testing. This satisfies the spec's
edge case directly: the gateway runs locally and in CI, and the only visible difference is a log
line. The warning is left visible on purpose — a reader should see it and understand it rather than
meet a suppressed obligation.

**What could not be confirmed**: whether 8.x retains the "trial mode" wording used in 7.x and
earlier, and whether any tier limit (client count, user count) applies to unlicensed use. The docs
describe a revenue-based threshold, which the repository's home page and README already state.
ADR-0004 should cite the licensing page rather than paraphrase a threshold from memory, and the
chapter should link to it rather than restate a number that can move.

---

## 4. Audience claim: `EmitStaticAudienceClaim = false` requires a real API resource

**Decision**: Set `EmitStaticAudienceClaim = false` **and** define an `ApiResource`
(`platform-api`) that owns the `ApiScope` (`platform.api`).

**Rationale**: These two settings are a pair, and getting one without the other is the most likely
way this feature ships a token the API silently rejects. With the static audience claim disabled,
the `aud` claim is populated from the API resource that owns the granted scope. If only an
`ApiScope` is defined and no `ApiResource` wraps it, the issued token carries **no `aud` claim at
all**, and a JwtBearer handler configured with an expected audience refuses it. Spec FR-013 requires
the audience to come from the resource owning the scope, so the resource is mandatory here, not
decorative.

**Alternatives considered**: `EmitStaticAudienceClaim = true`, which emits `{issuer}/resources` as a
fixed audience. Rejected: it teaches a legacy compatibility shim as though it were the model, and it
makes the audience meaningless as a routing signal once there is more than one API.

---

## 5. Schema layout, migrations and naming

**Decision**: One schema, `identity`, set as the default schema on both contexts. Two contexts
(`IdentityConfigurationDbContext`, `IdentityOperationalDbContext`), each with its **own migrations
history table** inside that schema, and migrations generated into
`Data/Migrations/{Configuration,Operational}`.

**Rationale**: One schema per module is Principle III, mechanically. Separate history tables are
what keep the two migration sets from interleaving — EF Core resolves migrations per context, and a
shared history table would make the ordering between them implicit and fragile. The split also
matches the spec's requirement (FR-018) that configuration and operational concerns stay separable,
since feature 003 replaces the configuration side only.

**Open question resolved by deferral — snake_case naming**: The planning input specifies
`EFCore.NamingConventions` for snake_case table and column names. Searching could not confirm that
the package supports EF Core 10; it is a community plugin that the Npgsql documentation itself warns
can lag behind EF releases, and no release notes naming EF 10 were found. This is recorded as risk
**R-2** rather than resolved on optimism:

- **If it resolves for `net10.0`**: use it. PostgreSQL convention is snake_case and quoted
  PascalCase identifiers are a persistent nuisance at the `psql` prompt.
- **If it does not**: drop it and accept Duende's default table names. No requirement in the spec
  mentions identifier casing, no test asserts it, and the schema is created by migration either way.

The decision is forced at the first task that configures the DbContexts, so it cannot drift.

---

## 6. Where the test client lives, and how a learner gets one

**Decision**: Clients are defined in **two** places, neither of them the running web host:

1. The integration-test fixture inserts `test-service` directly into the configuration store.
2. A **`seed-dev` verb** on the host executable inserts the same client, and **refuses to run unless
   the environment is Development**.

**Rationale**: The planning input covered only the first, which is correct for tests and leaves US6
broken: a learner who runs `migrate` then starts the gateway has a valid, empty configuration store
and no client to authenticate as. SC-002 gives them five minutes to hold a token; there has to be a
supported way to create one. Putting the seed behind an explicit verb keeps the promise that matters
— the **web host** contains no client definitions and writes no configuration — while giving the
documented local path a real command. The environment guard means the verb cannot be the mechanism
by which a production gateway acquires a client.

**Alternatives considered**:

- **Seed on startup in Development.** Rejected: it makes startup mutate data, which is the sibling
  of the behaviour FR-022 forbids, and it would blur the lesson in the same chapter that teaches it.
- **Commit a SQL script the learner runs by hand.** Rejected: hand-maintained SQL duplicating
  Duende's entity shape would rot at the first package upgrade.
- **Wait for feature 003** (configuration from files). Rejected: that is the right long-term home,
  but it is a later feature, and this one has to be usable when it ships.

---

## 7. Observability wiring

**Decision**: Extend `Stepwise.BuildingBlocks.Observability` with OpenTelemetry tracing
(ASP.NET Core, HttpClient, Npgsql instrumentation, plus Duende's own `ActivitySource`) and metrics
(ASP.NET Core and a feature-owned meter). Add a Serilog destructuring policy masking `client_secret`,
`password`, `assertion` and token-bearing fields. Keep Serilog JSON to console and Seq locally.

**Rationale**: The building block's own source comment records the Phase 0 deferral of traces and
metrics as "a recorded obligation… the phase that introduces the first cross-process call closes
it". This is that phase: the platform API calls the gateway's discovery endpoint. The comment must be
deleted as part of the work, not left in place contradicting the code.

**Metric cardinality (FR-031a)**: the token-request counter is dimensioned by client id, and client
id is attacker-supplied on a failed request. Unknown client ids are therefore recorded under a single
`unknown` value. Without that rule, anyone able to reach the token endpoint can create unbounded
metric series by guessing names — a denial-of-service against the metrics backend rather than the
gateway. The spec requires the rule; it is restated here because it is easy to lose during
implementation.

**Masking is defence in depth, not the primary control.** The first control is not logging the value
at all. The destructuring policy exists because Duende's own event and diagnostic logging is outside
our control, and because the test that proves SC-004 should be proving a property of the system, not
of our discipline.

---

## 8. Testing approach

**Decision**: Testcontainers with `postgres:17`, one container per test collection; the fixture runs
`MigrationRunner` and then seeds, before building the `WebApplicationFactory` hosts.

**Rationale**: Principle VII forbids in-memory and SQLite substitutes outright, and the reasons apply
directly here: schema-qualified tables and Npgsql behaviour are the things under test. `postgres:17`
matches both the Compose file and the constitution's stated version, so a test that passes in CI is
testing the engine a learner is running.

**Negative-path tokens**: minted in-test rather than by standing up a second issuer. An expired token
and a wrong-audience token are signed with the gateway's development key through a helper; a tampered
token is a valid token with one payload character changed, which must fail signature validation. This
keeps the real platform API endpoint as the system under test in every case (FR-040), which a second
in-test API would have quietly prevented.

**Container runtime in CI**: `ubuntu-latest` runners provide Docker, so the existing
`dotnet test Stepwise.slnx` step picks the new project up with no workflow change. The suite must
**fail**, not skip, when no runtime is present (FR-038). Feature 001 dropped the integration-test job
precisely because nothing needed a database yet; the obligation returns here, and the README gains
the container-runtime prerequisite it has not needed until now.

---

## 9. What this research did not settle

| Question | Status | Who settles it |
|---|---|---|
| `EFCore.NamingConventions` support for EF Core 10 | Unconfirmed — risk R-2 with a decided fallback | The first implementation task touching the DbContexts |
| Exact patch versions of the Duende, Npgsql and OpenTelemetry packages | Deliberately not pinned here | `/speckit-tasks`, by resolving against the feed at implementation time and writing the result into `Directory.Packages.props` |
| Whether 8.x still uses the phrase "trial mode" for unlicensed operation | Unconfirmed | ADR-0004, by citing the licensing page rather than paraphrasing it |

## Sources

- [Duende Software on NuGet](https://www.nuget.org/profiles/DuendeSoftware)
- [Duende IdentityServer v7.4 to v8.0 upgrade guide](https://docs.duendesoftware.com/identityserver/upgrades/v7_4-to-v8_0/)
- [DuendeSoftware/products releases](https://github.com/duendesoftware/products/releases)
- [Entity Framework Core Integration](https://docs.duendesoftware.com/identityserver/data/ef/)
- [Duende Storage](https://docs.duendesoftware.com/identityserver/data/providers/duende-storage/)
- [Duende licensing](https://docs.duendesoftware.com/general/licensing/)
- [EFCore.NamingConventions](https://github.com/efcore/EFCore.NamingConventions)
- [Npgsql EF Core — table naming](https://www.npgsql.org/efcore/modeling/tables.html)

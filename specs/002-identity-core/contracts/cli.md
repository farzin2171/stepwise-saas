# Contract: Command-line verbs

**Feature**: 002-identity-core | Covers FR-022 – FR-024 | Consumer: an operator, CI, and later a deployment job

The identity gateway's executable takes an optional first argument. With none, it is a web server.
With one, it does a job and exits. There is no separate CLI project: the same binary and the same
configuration serve both, which is what makes "the same command locally, in CI and in a deployment
job" true rather than aspirational.

```text
dotnet run --project src/Identity/Stepwise.Identity -- <verb>
```

| Verb | Effect | Exit code |
|---|---|---|
| *(none)* | Runs the web host. **Never touches the schema.** | — |
| `migrate` | Applies all pending migrations for both contexts, then exits | `0` success, `1` failure |
| `seed-dev` | Inserts the development client, resource and scope, then exits. Refuses outside Development. | `0` success, `1` refused or failed |

---

## `migrate`

Applies the configuration context's migrations, then the operational context's. Creates the
`identity` schema if it does not exist, as part of the first migration.

**Output** on a database that needs work:

```text
identity: applying 1 migration(s) to the configuration store...
identity: applying 1 migration(s) to the operational store...
identity: migration complete.
```

**Output** on an up-to-date database (FR-024 — idempotent):

```text
identity: configuration store is up to date (0 pending).
identity: operational store is up to date (0 pending).
identity: nothing to apply.
```

Exits `0` in both cases and changes nothing in the second. "Nothing to apply" is printed rather than
staying silent: an operator running this in a deployment job needs to see that it ran and decided,
not wonder whether it was skipped.

**Failure** — unreachable database, insufficient privileges, a migration that throws — prints the
reason and exits `1`. No partial state is reported as success. Each context's migrations run in
their own transaction, so a failure in the operational set leaves the configuration set applied and
recorded; re-running continues from there.

### What `migrate` is not

It never runs implicitly. No code path in the web host calls `Database.Migrate()`, `EnsureCreated()`
or any equivalent, and a test asserts that starting the host against an empty database leaves it
empty (FR-022, FR-039). This is the whole point of ADR-0008: schema change is a step somebody takes,
visible in a deployment log, reviewable and separately rollbackable — not a side effect of a process
starting, which is unsafe the moment two instances start at once.

---

## `seed-dev`

Inserts the development client, API resource and API scope described in
[data-model.md](../data-model.md), if they are not already present. Idempotent: running it twice is
safe and reports what it found.

**Guard**: if `ASPNETCORE_ENVIRONMENT` is not `Development`, it prints a refusal and exits `1`
without touching the database:

```text
seed-dev refused: environment is 'Production'. This verb exists for local development only;
configuration for a real environment arrives in feature 003.
```

The guard is the reason this verb is acceptable at all. Without it, the convenient path for creating
a production client would be a command whose own name says it is not for production — and that is
how a committed development secret ends up trusted somewhere real.

---

## Use in CI and deployment

- **CI**: the integration-test fixture calls the same `MigrationRunner` the verb calls, against the
  Testcontainers database. The code path under test is the one operators run.
- **Deployment (Phase 5)**: the same image, the same verb, run as a job before the new version
  starts. Nothing in this contract changes then; that is the point of fixing it now.

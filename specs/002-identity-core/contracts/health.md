# Contract: Health endpoints

**Feature**: 002-identity-core | Covers FR-025, FR-027 – FR-029 | Consumer: an operator or orchestrator

Phase 0 created both endpoints and the tagging convention; this feature gives readiness something
real to check. The existing response shape (status, version, named checks) is kept.

## `GET /health/live`

**Always** `200` while the process is running. No check is registered against the liveness tag, and
none may be: a liveness failure gets the process restarted, so a dependency check here would restart
a healthy gateway because the database blinked. That reasoning is already written into
`ObservabilityExtensions`; this feature must not quietly contradict it.

## `GET /health/ready`

Two checks, both tagged `ready`, reported separately so the payload names which one failed.

| Check | Name | Unhealthy when |
|---|---|---|
| Database connectivity | `identity-db` | The connection cannot be opened |
| Migrations up to date | `identity-migrations` | Either context has a migration in the assembly that is absent from its history table |

### Healthy — `200`

```json
{
  "status": "Healthy",
  "version": "0.2.0-...",
  "checks": [
    { "name": "identity-db", "status": "Healthy" },
    { "name": "identity-migrations", "status": "Healthy" }
  ]
}
```

### Migrations pending — `503`

```json
{
  "status": "Unhealthy",
  "version": "0.2.0-...",
  "checks": [
    { "name": "identity-db", "status": "Healthy" },
    { "name": "identity-migrations", "status": "Unhealthy" }
  ]
}
```

The `identity-migrations` entry's description names the command to run (FR-025):

> The identity database is behind the application. 2 migration(s) are pending. Run:
> `dotnet run --project src/Identity/Stepwise.Identity -- migrate`

Naming the command in the payload, rather than only in a log, is the difference between an operator
fixing this in thirty seconds and filing a ticket. The message is asserted by a test, because a
message nobody checks drifts out of date the first time the command changes.

### Database unreachable — `503`

Both checks report unhealthy (`identity-migrations` cannot determine its state without a
connection, and reports unhealthy rather than guessing). The **process stays up and liveness stays
`200`** (FR-029). When the database comes back, readiness returns to healthy on the next probe with
no restart — there is no cached failure and no startup-time connection to have missed.

---

## The asymmetry, stated once

| Condition | Fatal at startup? |
|---|---|
| Malformed `Identity:Issuer` | **Yes** — refuse to serve |
| Missing connection string | **Yes** — refuse to serve |
| Database unreachable | **No** — start, report unready |
| Migrations pending | **No** — start, report unready |

The rule: a value that can never become correct by itself is fatal; a dependency that may recover is
not. Both halves are tested, and the chapter explains the distinction rather than leaving a reader
to infer it from two endpoints behaving differently.

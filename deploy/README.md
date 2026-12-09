# Local environment

Three containers, defined in [docker-compose.yml](docker-compose.yml). None of
them is used by application code yet — this feature builds the foundation, not
the features — but they are here from the first phase so the guide never has a
chapter that says "now go and install a database".

| Service | Why it is here | Where |
|---|---|---|
| `postgres` | PostgreSQL 17. Each module will own one schema (Principle III). Nothing connects to it yet. | `localhost:${POSTGRES_PORT}` |
| `seq` | Structured log viewer. Every deployable ships its logs here (FR-048). | <http://localhost:5341> |
| `pgadmin` | Optional database GUI. Started only with `--profile tools`. | <http://localhost:5050> |

## Commands

```bash
# Start (from the repository root)
docker compose -f deploy/docker-compose.yml up -d

# Start including pgAdmin
docker compose -f deploy/docker-compose.yml --profile tools up -d

# Stop, keeping your data
docker compose -f deploy/docker-compose.yml down

# Stop and destroy your data
docker compose -f deploy/docker-compose.yml down -v
```

The difference between the last two matters and is easy to miss. `down` removes
the containers and leaves the named volumes, so the next `up` finds your data
where you left it. `down -v` removes the volumes too, which is how you get back
to an empty database — the only reliable way, once migrations exist, to prove a
migration works from nothing.

## Licence note

Seq is free for individual and development use but is **not** open source.
Running it locally while following this guide is covered by that licence;
running it as shared team infrastructure is not. The fully-open alternative is
Grafana Loki with Grafana. See `docs/index.md`.

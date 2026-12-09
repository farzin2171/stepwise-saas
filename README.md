# Stepwise SaaS

A public, step-by-step guide that builds a multi-tenant SaaS platform — identity
gateway, portal, and tenant, user and authorization modules — as a modular
monolith first, extracting microservices later.

This repository is the guide. Each phase produces working code, a documentation
chapter, and the pipeline and infrastructure changes that ship it. No phase is
finished without all three.

> **Clean-room and educational.** Nothing here is copied from any employer's
> codebase, configuration or documentation. Concepts are re-implemented from
> public knowledge using open dependencies.

## Run it locally

### Prerequisites

| Tool | Why | Check it |
|---|---|---|
| [.NET 10 SDK](https://dotnet.microsoft.com/download) | Builds and tests the solution | `dotnet --version` |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) or Docker Engine with Compose v2 | Runs PostgreSQL and the log viewer | `docker compose version` |
| [Git](https://git-scm.com/) | Clone, and the version number is derived from history | `git --version` |

Nothing else: no global .NET tools, no Node, no package manager beyond these.

### Steps

```bash
git clone <repository-url>
cd stepwise-saas

# Local settings: ports and local-only passwords. deploy/.env is git-ignored.
cp deploy/.env.example deploy/.env          # Windows PowerShell: Copy-Item deploy/.env.example deploy/.env

# Start PostgreSQL and Seq
docker compose -f deploy/docker-compose.yml up -d

# Build and test everything
dotnet build
dotnet test
```

The build must finish with **zero warnings** — warnings are errors here — and
the test run must report passing tests. A run that reports *no* tests is a
failure, not a success.

### Run a deployable

```bash
dotnet run --project src/Platform/Stepwise.Platform.Api
```

Then, using the port printed in the console:

```bash
curl http://localhost:<port>/health/live     # Healthy
curl http://localhost:<port>/health/ready    # Healthy
```

The same works for `src/Identity/Stepwise.Identity` and
`src/Portal/Stepwise.Portal.Bff`. Each writes a structured startup log event,
which you can see in Seq at <http://localhost:5341>.

Two endpoints rather than one, deliberately: **liveness** answers "is this
process alive and worth keeping", **readiness** answers "can it serve traffic
right now". Later phases add dependency checks to readiness only — a database
blip should take a host out of rotation, not restart it.

### Stopping, keeping data, wiping data

```bash
docker compose -f deploy/docker-compose.yml down      # stop, keep data
docker compose -f deploy/docker-compose.yml down -v   # stop and destroy data
```

### If a port is already in use

Edit `deploy/.env`. It is git-ignored, so no tracked file changes. Every
variable and its default is documented in `deploy/.env.example`.

### If Docker is not running

On Windows with Docker Desktop stopped, the command fails like this:

```text
error during connect: Get "http://%2F%2F.%2Fpipe%2FdockerDesktopLinuxEngine/v1.49/info":
open //./pipe/dockerDesktopLinuxEngine: The system cannot find the file specified.
```

Start Docker Desktop and wait for it to report **Engine running**, then retry.
On Linux, `sudo systemctl start docker`. The message differs by platform, but it
always says, in one wording or another, that it could not reach the Docker
daemon.

## Repository layout

| Path | What is in it |
|---|---|
| `src/Identity` | Identity gateway host |
| `src/Platform` | Platform API host and the three business modules |
| `src/Portal` | Portal backend-for-frontend host |
| `src/BuildingBlocks` | Cross-cutting code shared by the hosts |
| `tests/` | Unit and architecture tests |
| `deploy/` | Local environment ([details](deploy/README.md)) |
| `docs/` | The guide itself |
| `specs/` | Spec Kit feature specifications, plans and tasks |

Modules may reference each other only through a `*.Contracts` project, and
architecture tests fail the build when they do not. That rule exists from the
first commit because the later extraction into microservices is only cheap if
the seams were never crossed.

## Licensing

Two licences, because the repository holds two kinds of thing:

| What | Licence | File |
|---|---|---|
| Source code | MIT | [LICENSE](LICENSE) |
| Prose — everything under `docs/`, plus this README, `CONTRIBUTING.md` and `SECURITY.md` | CC BY 4.0 | [LICENSE-docs](LICENSE-docs) |

MIT is written for software and says little that is useful about a document;
CC BY is written for creative work, and its attribution requirement is the one
that matters for a guide people are encouraged to quote, translate and teach
from.

Two third-party components used by the guide carry terms worth knowing before
you follow it commercially, each with a fully-open alternative:

- **Duende IdentityServer** (phase 1) — a commercial product, free below a
  published revenue threshold. Fully-open alternative: **OpenIddict**.
- **Seq** (this phase, local log viewer only) — **not open source**; free for
  individual and development use, which covers a learner on their own machine
  but not an organisation running it as shared infrastructure. Fully-open
  alternative: **Grafana Loki** with **Grafana**. Seq is optional: logs go to
  the console regardless.

The site states the same thing, with the current detail, on its home page.
Check the terms with the vendor rather than trusting this list's date.

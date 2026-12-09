# Quickstart: Repository Foundation

**Feature**: 001-repo-foundation | **Date**: 2026-12-08

This is the validation guide for the feature, and the source for the README's "Run it locally"
section. Every command here must work on Windows, macOS and Linux with only the prerequisites listed.
If a step needs anything not written down, FR-010 is not met.

---

## Prerequisites

| Tool | Why | Check |
|---|---|---|
| .NET 10 SDK | Builds and tests the solution | `dotnet --version` |
| Docker Desktop or Docker Engine + Compose v2 | Runs PostgreSQL and Seq | `docker compose version` |
| Git | Clone, and GitVersion needs real history | `git --version` |
| GitHub CLI (`gh`) | Maintainers only — applies the repository ruleset | `gh auth status` |
| Python 3.11+ | Only to build the docs site locally | `python --version` |

Nothing else. No global .NET tool install, no Node, no package manager beyond these.

> **Licence note.** Seq is free for individual and development use but is not open source. Running it
> locally while following this guide is covered; running it as shared team infrastructure is not. The
> fully-open alternative is Grafana Loki with Grafana. See research.md §9.

---

## Run it locally

```bash
git clone <repository-url>
cd stepwise-saas

cp deploy/.env.example deploy/.env      # Windows PowerShell: Copy-Item deploy/.env.example deploy/.env
docker compose -f deploy/docker-compose.yml up -d

dotnet build
dotnet test
```

**Expected**: the build succeeds with zero warnings (warnings are errors), and the test run reports
all tests passed across `Stepwise.UnitTests` and `Stepwise.ArchitectureTests`. A run reporting zero
tests is a failure, not a pass (FR-016).

Then start any host:

```bash
dotnet run --project src/Platform/Stepwise.Platform.Api
```

**Expected**: a structured startup log line on the console, the same event visible in Seq at
<http://localhost:5341>, and both endpoints answering:

```bash
curl http://localhost:<port>/health/live     # 200
curl http://localhost:<port>/health/ready    # 200
```

Repeat for `src/Identity/Stepwise.Identity` and `src/Portal/Stepwise.Portal.Bff`. That sequence
validates SC-007 and SC-010.

### Stopping, keeping data, wiping data

```bash
docker compose -f deploy/docker-compose.yml down      # stop, keep data
docker compose -f deploy/docker-compose.yml down -v   # stop and destroy data
```

The difference is deliberate and must be stated in the README: `down` preserves the named volume,
`down -v` removes it. That pair validates FR-008.

### Optional database GUI

```bash
docker compose -f deploy/docker-compose.yml --profile tools up -d
```

### If a port is already in use

Edit `deploy/.env` — it is git-ignored, so nothing tracked changes (FR-009). The variables and their
defaults are documented in `deploy/.env.example`.

### If Docker is not running

The command fails with a message like `cannot connect to the Docker daemon`. Start Docker Desktop (or
`sudo systemctl start docker`) and retry. The README must quote this error verbatim, per FR-011 — so
capture the real text on each platform during implementation rather than paraphrasing it here.

### Building the docs site locally

```bash
python -m venv .venv && . .venv/bin/activate      # Windows: .venv\Scripts\activate
pip install -r docs/requirements.txt
mkdocs serve
```

**Expected**: the site builds with no warnings and serves at <http://localhost:8000>. `mkdocs build
--strict` is what CI runs; a broken internal link fails it.

---

## Validating the feature

### Automated — these must pass

| Check | Validates |
|---|---|
| `dotnet build` with zero warnings | FR-004 |
| `dotnet test` green, non-zero test count | FR-012, FR-016 |
| `dotnet format --verify-no-changes` | FR-012, FR-038 |
| Health endpoints return 200 for all three hosts (`WebApplicationFactory` tests) | FR-002, FR-047 |
| Architecture tests fail on a deliberate cross-module reference, naming both modules | FR-019, FR-020 |
| `mkdocs build --strict` | FR-023, FR-024 |

### Manual, once — the demonstration pull requests (SC-004)

Open each as a real pull request, confirm it is blocked, screenshot or link the failing check into
chapter 00, then close it without merging. These are evidence, not content.

1. A failing unit test → `build-test` fails.
2. A formatting violation → `dotnet format --verify-no-changes` fails.
3. A module referencing another module's `Core` project → architecture test fails, naming both.
4. A broken internal documentation link → `docs` job fails.
5. A pull request titled `updated stuff` → `pr-title` fails.

Then open a clean pull request and confirm it passes and is mergeable with no approving review
(FR-018). That is the SC-002 and SC-004 evidence in one pass.

### Manual, once — repository rules (SC-009)

```powershell
pwsh ./scripts/apply-ruleset.ps1
```

Change a rule in the GitHub UI, re-run the script, and confirm the versioned state is restored.

### Manual, once — versioning (SC-008, FR-040)

Confirm `git grep` finds no hand-maintained version literal. Tag a scratch branch commit with
`v9.9.9`, build, and confirm it does **not** produce a release version; delete the tag and branch.

---

## One-time platform setup (maintainer)

These cannot be code. They are listed here so they are documented rather than remembered, and so a
reader forking the repository knows what to turn on.

1. Create the public GitHub repository and push `main`. The local repository currently has no remote.
2. Enable secret scanning **and push protection**.
3. Enable GitHub Pages with "GitHub Actions" as the source.
4. Run `scripts/apply-ruleset.ps1` **after** the first pipeline run, so the required check names match
   what GitHub actually reports (see research.md §6).

Order matters: applying the ruleset before any check has ever reported will block every merge on
checks that do not yet exist.

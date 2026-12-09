# Repository rules, as code

[main.json](main.json) is the GitHub ruleset protecting the default branch. It
is applied with:

```powershell
pwsh ./scripts/apply-ruleset.ps1
```

Run that from a maintainer's machine with an authenticated `gh`, never from a
pipeline — applying rules needs administrative rights, and storing an admin
token in the repository to automate a once-a-quarter action would trade a real
secret for a small convenience.

## Why zero required approvals

`required_approving_review_count` is **0**, and that is deliberate rather than
an oversight.

GitHub does not let anyone approve their own pull request. While this project
has a single maintainer, a rule requiring one approval would make every pull
request unmergeable; the predictable result is that the rule gets switched off
in the web interface, and the repository ends up with *less* protection than it
claims, plus a lie in its documentation.

So the branch is protected by the things that can actually hold with one
person: changes arrive only by pull request, every required check must pass,
history stays linear, and nothing may be force-pushed or deleted. Review
happens as a matter of practice, and `CODEOWNERS` requests it automatically —
but it is not enforced, and this file says so rather than implying otherwise.

**What reverses this:** a second person gaining merge rights. At that moment
set `required_approving_review_count` to 1 and re-run the script.

## Required checks

The contexts listed in `main.json` are the **job names** from the workflows, not
the file names:

| Context | Workflow |
|---|---|
| `build-test` | `.github/workflows/ci.yml` |
| `dependency-review` | `.github/workflows/ci.yml` |
| `codeql` | `.github/workflows/codeql.yml` |

Later phases add `pr-title` and `docs`.

Apply the ruleset **after** the first pipeline run and confirm the names match
what GitHub reports on a real pull request. A required context that never
reports blocks every merge, waiting for a check that does not exist.

None of these checks reads a secret, which is what lets a fork pull request run
the full required set instead of a quietly reduced one.

## `docs` was added to the required list in Phase 6

The `docs` job in `ci.yml` runs `mkdocs build --strict`. It is required because FR-024 asks
that a broken internal link block a pull request, and a check that only advises does not
block anything.

Note what is *not* required: `docs.yml`, the workflow that publishes the site. It runs only
on push to `master`, so it never reports on a pull request — and a required check that never
reports blocks every merge, permanently. The protection on a pull request is the `docs` job,
which runs the identical command against the identical pinned dependencies, so a green pull
request cannot fail at publish time.

The names here are still the *expected* check names. T064 reconciles this list against the
names GitHub actually reports on a real pull request before the ruleset is applied.

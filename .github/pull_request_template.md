<!--
Title: Conventional Commits, e.g. `feat(tenants): add the tenant catalog endpoint`.
A check enforces it, and because this repository merges by squash, the title
becomes the commit message on `master`. See CONTRIBUTING.md.
-->

## Linked spec or feature

<!-- e.g. `specs/001-repo-foundation` and the task IDs, or an issue number.
     If this change belongs to no feature, say so and say why. -->

## What changed

<!-- What a reviewer needs to understand the diff. Why, not just what. -->

## How it was tested

<!-- The command you ran and what it told you. "CI will tell us" is not an
     answer; neither is "tested locally" without saying what that means. If
     something could not be tested, say which part and why. -->

## Documentation and glossary

Principle IV of the constitution says a change ships with the documentation that
explains it. No automated check can judge whether prose matches code, so these
two questions are the gate, and they are answered here in the open rather than
remembered during review.

- [ ] Documentation updated — or **not needed**, because:
- [ ] Glossary (`docs/CONTEXT.md`) updated — or **not needed**, because:

<!-- The glossary needs an update when this change introduces a term, or when it
     builds something a term was defined *provisionally* for. In that second
     case, confirm the existing definition or amend it; do not leave it
     provisional once the thing exists. -->

## Anything a reviewer should look at first

<!-- Optional. A decision you are unsure about, a file worth reading before the
     others, a thing you would like challenged. -->

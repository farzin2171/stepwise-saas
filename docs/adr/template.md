# ADR template

Copy this page to `docs/adr/NNNN-short-kebab-title.md`, delete this first section, and fill
in the rest. The four headings below are not optional: a record missing one of them is
missing the part that makes it useful later.

Links in the skeleton are written as plain code spans rather than real links, so that this
template does not itself carry broken links into the site.

---

# ADR-NNNN — Short title naming the decision, not the problem

| | |
|---|---|
| **Status** | Proposed / Accepted / Superseded by `ADR-NNNN` |
| **Date** | YYYY-MM-DD |
| **Phase** | The phase in which this was decided |
| **Implements** | The roadmap decision, e.g. `D1 — Code host and pipeline platform`, or "none" |

## Context

What is true that forces a decision now? Constraints, pressures, the thing that would
otherwise be decided accidentally. Write it so that someone who disagrees with the decision
still recognises the situation.

State facts, not the conclusion. If the context supports only one answer, the context is
being written backwards from the decision.

## Decision

What was decided, in the present tense and in one or two sentences. "We use X." Not "we
should" or "we will consider".

Then the reasoning: why this option, given the context above.

## Rejected alternative

The option that was genuinely in contention, and what it would have cost. One real
alternative, argued fairly, is worth more than four strawmen — a reader can tell the
difference, and so can you in a year.

If the alternative was rejected for a reason that might stop being true, say which reason.
That sentence is what tells a future reader whether this is worth revisiting.

## Consequences

What follows, including the parts that are not improvements:

- What becomes easier.
- What becomes harder, or newly possible to get wrong.
- What this commits us to, and what it would cost to undo.

An ADR with only good consequences is an advertisement, not a record.

## Notes

Optional. Links, supporting measurements, related records.

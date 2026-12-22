Mode: here

# Progress

Current state only. Under 80 lines. A new session must be able to continue from this file alone.

## Now

- Phase: 1, "Two players, one hit". Michael approved the roadmap and lanes on 22 December 2026.
- In flight: none
- Next up, all free now: T-005, T-006, T-007, then T-008 and T-017. At most three at once
- An hourly cloud run follows `docs/LOOP.md`.

## Set up so far

- Public repo, project skeleton, `scripts/check.sh`, GitHub check on pull requests, run lock.
- The building blocks are going in. Nothing is playable yet. Zero of the spec's 44 acceptance cases have been run.

## Merged

| Ticket | What it did | Merged |
|---|---|---|
| T-001 | Whole-number geometry | 22 Dec |
| T-002 | Random streams and state checksums | 22 Dec |
| T-003 | Safe network reading and writing | 22 Dec |
| T-009 | Local test network with delay and loss | 22 Dec |
| T-004 | World state, commands and events | 22 Dec |

## Open

| Ticket | State | Waiting on |
|---|---|---|
| T-014 | todo | Unity 6000.3.31f1 on Michael's PC |

## Numbers

| Tickets merged | Check failures before a merge | Bugs the reviewer caught | Bugs found after a merge |
|---|---|---|---|
| 5 | 1 | 1 | 0 |

The check failure was the orchestrator pushing a ticket note to main without a passing check. Fixed within ten minutes.

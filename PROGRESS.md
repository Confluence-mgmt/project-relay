Mode: here
Heartbeat: 2026-12-22T06:58Z | run-20261222T0634-chat | fixing T-014; reviewing T-006

# Progress

Current state only. Under 80 lines. A new session must be able to continue from this file alone.

## Now

- Phase: 1, "Two players, one hit". Michael approved the roadmap and lanes on 22 December 2026.
- In flight: T-014 (one fix from review, then its first run on the PC). In review: T-006
- Next up: T-010, as soon as T-006 is merged
- When Phase 1 has no free ticket left, write Phase 2's and start them. No stop between phases.
- The loop runs in Michael's project chat. `docs/LOOP.md` says how.

## Set up so far

- Public repo, project skeleton, `scripts/check.sh`, GitHub check on pull requests, run lock.
- The building blocks are going in. Nothing is playable yet. Zero of the spec's 44 acceptance cases have been run.

## Merged

| Ticket | What it did | Merged |
|---|---|---|
| T-001 | Whole-number geometry | 22 Dec |
| T-007 | The basic attack | 22 Dec |
| T-017 | Closed a gap in the local test network | 22 Dec |
| T-008 | Network messages, version 1 | 22 Dec |
| T-005 | Order handling and rate limit | 22 Dec |
| T-002 | Random streams and state checksums | 22 Dec |
| T-003 | Safe network reading and writing | 22 Dec |
| T-009 | Local test network with delay and loss | 22 Dec |
| T-004 | World state, commands and events | 22 Dec |

## Open

| Ticket | State | Waiting on |
|---|---|---|
| T-014 | todo | Unity is installed. `C:\Project-Relay` is connected. Needs a first run in the editor |

## Numbers

| Tickets merged | Check failures before a merge | Bugs the reviewer caught | Bugs found after a merge |
|---|---|---|---|
| 9 | 1 | 2 | 0 |

The check failure was the orchestrator pushing a ticket note to main without a passing check. Fixed within ten minutes.

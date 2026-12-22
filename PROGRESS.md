Mode: away
Heartbeat: 2026-12-22T13:09Z | run-20261222T1241 | reviewing T-031 T-037 T-039; T-040 waits for review (#35); T-028 waits for T-031

# Progress

Current state only. Under 80 lines. A new session must be able to continue from this file alone.

## Now

- Phases: 1, "Two players, one hit", and the early parts of 2, "Jinwoo duel". Every phase is approved.
- In review: T-028, T-037 (round 2 next), T-039 (round 2 next), T-040
- Next up: T-029 after T-028 and T-037. T-015 needs the PC
- When Phase 1 has no free ticket left, write Phase 2's and start them. No stop between phases.
- The loop runs in Michael's project chat. `docs/LOOP.md` says how.

## On Michael's PC

- Repo at `C:\Project-Relay` (connected, git may replace files there). Unity 6000.3.31f1 and Unity Hub are approved for
  computer use in the project chat. Terminals can be seen and clicked, never typed into.
- `scripts/unity-setup.ps1` and `scripts/package-win.ps1` both passed there on 22 December.
- New shared `.cs` files get their `.meta` only when Unity next opens the project. Commit those from this one PC.

## Set up so far

- Public repo, project skeleton, `scripts/check.sh`, GitHub check on pull requests, run lock.
- The building blocks are going in. Nothing is playable yet.

Acceptance cases passed: 0 of the spec's 44.

## Merged

| Ticket | What it did | Merged |
|---|---|---|
| T-001 | Whole-number geometry | 22 Dec |
| T-031 | The shortest real walk | 22 Dec |
| T-034 | A crashed match still saves a good replay | 22 Dec |
| T-038 | The Smith's rules | 22 Dec |
| T-027 | Jinwoo's full kit | 22 Dec |
| T-036 | One lost packet never eats a button press | 22 Dec |
| T-035 | The match clock, gold and ranks | 22 Dec |
| T-032 | Tell the player why, and carry abilities | 22 Dec |
| T-026 | Parries, shields and control | 22 Dec |
| T-024 | Casting, cooldowns and the input buffer | 22 Dec |
| T-025 | Shots that fly and hit | 22 Dec |
| T-012 | A real server, two clients, one duel | 22 Dec |
| T-033 | Replay page fixes | 22 Dec |
| T-023 | The shared shapes for abilities | 22 Dec |
| T-013 | Watch a match in a web page | 22 Dec |
| T-019 | Steam networking, the half we can test | 22 Dec |
| T-011 | Record and verify a match | 22 Dec |
| T-022 | The Crossroads map | 22 Dec |
| T-020 | Finding a way around walls | 22 Dec |
| T-010 | The tick loop: all rules run as one match | 22 Dec |
| T-014 | The Unity project, proven on the PC | 22 Dec |
| T-021 | What each team can see | 22 Dec |
| T-006 | Moving and bumping | 22 Dec |
| T-018 | Unity references checked in the cloud | 22 Dec |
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
| Steam test | waits | T-019 proved the open-source half. The rest needs Michael to accept Valve's SDK agreement, then a follow-up ticket. See decision 0003 |

## Numbers

| Tickets merged | Check failures before a merge | Bugs the reviewer caught | Bugs found after a merge |
|---|---|---|---|
| 32 | 1 | 5 | 0 |

The check failure was the orchestrator pushing a ticket note to main without a passing check. Fixed within ten minutes.

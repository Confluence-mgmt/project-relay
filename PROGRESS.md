Mode: here
Heartbeat: 2026-12-22T23:37Z | run-20261222T1508-chat | T-059 joined with T-067, final review

# Progress

Current state only. Under 80 lines. A new session must be able to continue from this file alone.

## Now

- Phases: 1 is nearly done, 2, "Jinwoo duel", and 3, "A whole match", run side by side. Every phase is approved.
- Look A chosen (R40), only the map is bought (R48). In flight: T-064 (Kite is merged with T-065), T-077 (what ping we build for), T-078 (Jinwoo's moves and effects), T-079 (last stuck minions), T-080 (recall). In review: T-066, T-049 (waits for one Unity run), T-058, T-059, T-062 (waits for Michael's yes), T-072, T-075, T-076, T-061, T-064
- T-049 is approved. Its newest commit f4ac5227 still needs `relay-check.cmd` and the hand tests on Michael's PC, when he is not using it
- Approved, merge order is free, rules versions are handed out: T-059 1.14, T-064 1.15, T-079 1.16, T-076 1.17, T-080 1.18
- Bots (T-066): equal teams never break a core, all go to 15:00. T-071 must answer how a match ends
- Next up: T-068 after T-064 and T-065. T-016 closes Phase 1 when T-049 is merged
- Michael's design direction is in `docs/VISION.md`. Pace is answered: `docs/design/PACE.md`, tickets T-067 to T-071
- When Phase 1 has no free ticket left, write Phase 2's and start them. No stop between phases.
- The loop runs in Michael's project chat. `docs/LOOP.md` says how.

## On Michael's PC

- Repo at `C:\Project-Relay` (connected, git may replace files there). Unity 6000.3.31f1 and Unity Hub are approved for
  computer use in the project chat. Terminals can be seen and clicked, never typed into.
- `scripts/unity-setup.ps1` and `scripts/package-win.ps1` both passed there on 22 December.
- New shared `.cs` files get their `.meta` only when Unity next opens the project. Commit those from this one PC.

## Set up so far

- Public repo, project skeleton, `scripts/check.sh`, GitHub check on pull requests, run lock.
- Two duel programs fight over the network with all of Jinwoo's buttons on the real map. The duel can be played on Michael's PC (`scripts/play-duel.cmd`).

Acceptance cases passed: 0 of the spec's 44.

## Merged

| Ticket | What it did | Merged |
|---|---|---|
| T-065 | What the first matrix found | 22 Dec |
| T-063 | Every ability against every ability | 22 Dec |
| T-067 | A death, a price and a rank that matter | 22 Dec |
| T-060 | Braum sweeps, braces and charges | 22 Dec |
| T-051 | The lanes come alive | 22 Dec |
| T-030 | Your own hero answers at once | 22 Dec |
| T-056 | No attack orders on what you cannot see | 22 Dec |
| T-053 | Gold, ranks, death and return | 22 Dec |
| T-054 | A match that ends | 22 Dec |
| T-052 | The jungle comes alive | 22 Dec |
| T-048 | The animation workshop, proven on Jinwoo's Q | 22 Dec |
| T-057 | Good characters for free: the starting bodies | 22 Dec |
| T-050 | Minions, towers and camps exist in a match | 22 Dec |
| T-055 | A click never eats a skill, punches from brush show you | 22 Dec |
| T-046 | Jinwoo walks while he punches | 22 Dec |
| T-045 | The map is ready for falling gates and minions | 22 Dec |
| T-029 | Each player gets only what he may see | 22 Dec |
| T-047 | The best art we can borrow, Look A chosen | 22 Dec |
| T-042 | Shots that follow their target | 22 Dec |
| T-015 | Play the duel in Unity | 22 Dec |
| T-044 | What a test bot decides | 22 Dec |
| T-043 | Skill choices as rules | 22 Dec |
| T-041 | Real matches are played on the real map | 22 Dec |
| T-040 | Minions, towers and cores as rules | 22 Dec |

Earlier ones: `docs/archive/merged-2026-12.md`.

## Open

| Ticket | State | Waiting on |
|---|---|---|
| Steam test | waits | T-019 proved the open-source half. The rest needs Michael to accept Valve's SDK agreement, then a follow-up ticket. See decision 0003 |

## Numbers

| Tickets merged | Check failures before a merge | Bugs the reviewer caught | Bugs found after a merge |
|---|---|---|---|
| 59 | 2 | 25 | 1 |

Both check failures were ticket notes of the orchestrator that the heartbeat pushed to main unchecked. The script now refuses that.

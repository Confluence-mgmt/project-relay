Mode: here
Heartbeat: 2026-12-23T04:41Z | run-20261222T1508-chat | Bots in empty seats merged, 75 tickets

# Progress

Current state only. Under 80 lines. A new session must be able to continue from this file alone.

## Now

- Phases: 1 is nearly done, 2, "Jinwoo duel", and 3, "A whole match", run side by side. Every phase is approved.
- Look A chosen (R40), only the map is bought (R48). In flight: T-088 (Jinwoo in the match, cloud part), T-091 (who is who), T-092 (boxer's block), T-093 (stance, block, ultimate), T-094 (rooms as rules). In review: T-049 and T-073 (approved, wait for Michael's PC), T-062 (waits for Michael's yes), T-083 (back for one fix), T-090, T-084 (back for two fixes)
- T-049 is approved. Its newest commit f4ac5227 still needs `relay-check.cmd` and the hand tests on Michael's PC, when he is not using it
- Rules versions are handed out: main 1.29, T-083 1.30, T-090 1.31, T-092 1.33, T-069 1.34
- The new bots (T-066) break a core in 66 to 78% of equal matches. Compare rule sets with them, never read their minutes as what people do. Ideas to end matches: play the Smith's rams first, then gates that burn down from 11:00
- Next up: T-092 (Michael's boxer's block) after T-083 and T-090, T-093 (stance and ultimate) after T-089, then the whole match on the PC. T-016 closes Phase 1 when T-049 is merged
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
| T-081 | Bots fill the empty seats | 23 Dec |
| T-068 | Camps that bite and break | 23 Dec |
| T-087 | Verdicts by cause, before hero four | 23 Dec |
| T-078 | Jinwoo moves and hits like a champion | 23 Dec |
| T-077 | What ping we build for | 23 Dec |
| T-066 | Bots play a whole match to a winner | 23 Dec |
| T-080 | Recall | 23 Dec |
| T-082 | A punch reaches who walks away | 23 Dec |
| T-072 | Minions and camps answer at once | 23 Dec |
| T-059 | A whole match over the network | 23 Dec |
| T-061 | Pace, gold, death, jungle and boss, researched | 23 Dec |
| T-079 | No minion stands still for good | 22 Dec |
| T-064 | Kite the archer | 22 Dec |
| T-076 | The bounty, as League does it | 22 Dec |
| T-075 | Jinwoo, a face worth a close-up | 22 Dec |
| T-058 | The character factory | 22 Dec |
| T-065 | What the first matrix found | 22 Dec |
| T-063 | Every ability against every ability | 22 Dec |
| T-067 | A death, a price and a rank that matter | 22 Dec |
| T-060 | Braum sweeps, braces and charges | 22 Dec |

Earlier ones: `docs/archive/merged-2026-12.md`.

## Open

| Ticket | State | Waiting on |
|---|---|---|
| Steam test | waits | T-019 proved the open-source half. The rest needs Michael to accept Valve's SDK agreement, then a follow-up ticket. See decision 0003 |

## Numbers

| Tickets merged | Check failures before a merge | Bugs the reviewer caught | Bugs found after a merge |
|---|---|---|---|
| 75 | 2 | 27 | 1 |

Both check failures were ticket notes of the orchestrator that the heartbeat pushed to main unchecked. The script now refuses that.

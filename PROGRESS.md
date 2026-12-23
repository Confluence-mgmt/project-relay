Mode: here
Heartbeat: 2026-12-23T08:56Z | run-20261222T1508-chat | 88 tickets merged, Michael away

# Progress

Current state only. Under 80 lines. A new session must be able to continue from this file alone.

## Now

- Phases: 1 is done but for its written proof (T-016). 2 and 3 are about half done and run side by side. 4 has begun with rules only. Every phase is approved
- Look A chosen (R40), only the map is bought (R48). In flight: T-095 (items and trees), T-097 (bots a person can beat), T-069 (the Smith alive), T-103 (every press counts), T-101 and T-108 (Braum's and Kite's bodies), T-111 (one look for the screen), T-113 (the shop on screen), T-114 (keys and settings), T-100 (rooms over the network, after an attack review), T-115 (a server in a box). In review: T-107, T-098, T-099, T-109. T-016 waits only for a fresh build on Michael's PC
- Michael played his first whole match on 23 December: `docs/VISION.md` point 6, R108 to R110. **He plays only big milestones from now on (R111)**: `docs/ROADMAP.md`, "The next big test"
- Rules versions are handed out: main 1.36 (protocol 8, T-099 takes 9), T-069 1.37, T-103 1.38, T-086 1.39, T-110 1.40
- The new bots (T-066) break a core in 66 to 78% of equal matches. Compare rule sets with them, never read their minutes as what people do. Ideas to end matches: play the Smith's rams first, then gates that burn down from 11:00
- Next up: T-086 and T-069 after T-092, then stats and items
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
| T-092 | Jinwoo's guard is a boxer's block, a fast Dragon Kick | 23 Dec |
| T-093 | Jinwoo's stance, his block, and a real ultimate | 23 Dec |
| T-102 | Stats and levels, as plain rules | 23 Dec |
| T-096 | Brush that is fair | 23 Dec |
| T-085 | Short corrections glide | 23 Dec |
| T-090 | The attacker steps after him | 23 Dec |
| T-088 | Jinwoo alive in the match | 23 Dec |
| T-084 | Who gains from lag, checked by itself | 23 Dec |
| T-094 | A room for six friends, as rules | 23 Dec |
| T-091 | The match says who is who | 23 Dec |
| T-073 | See the whole match in Unity | 23 Dec |
| T-049 | The game window keeps up | 23 Dec |
| T-083 | Charging into a crowd without jumps | 23 Dec |
| T-081 | Bots fill the empty seats | 23 Dec |
| T-068 | Camps that bite and break | 23 Dec |
| T-087 | Verdicts by cause, before hero four | 23 Dec |
| T-078 | Jinwoo moves and hits like a champion | 23 Dec |
| T-077 | What ping we build for | 23 Dec |
| T-066 | Bots play a whole match to a winner | 23 Dec |
| T-080 | Recall | 23 Dec |

Earlier ones: `docs/archive/merged-2026-12.md`.

## Open

| Ticket | State | Waiting on |
|---|---|---|
| Steam test | waits | T-019 proved the open-source half. The rest needs Michael to accept Valve's SDK agreement, then a follow-up ticket. See decision 0003 |

## Numbers

| Tickets merged | Check failures before a merge | Bugs the reviewer caught | Bugs found after a merge |
|---|---|---|---|
| 88 | 6 | 62 | 1 |

The first two check failures were ticket notes of the orchestrator that the heartbeat pushed to main unchecked. The script now refuses that.

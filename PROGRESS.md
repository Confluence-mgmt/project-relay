Mode: here
Heartbeat: 2026-12-23T10:24Z | run-20261222T1508-chat | Merging T-069, T-109, T-107; 14 agents at work

# Progress

Current state only. Under 80 lines. A new session must be able to continue from this file alone.

## Now

- Phases: 1 is done but for its written proof (T-016). 2 and 3 are about half done and run side by side. 4 has begun with rules only. Every phase is approved
- Look A chosen (R40), only the map is bought (R48). In flight: T-086 (Braum's wall and his W), T-097 (bots a person can beat), T-100 (two last faults), T-101 and T-108 (Braum and Kite), T-111 (one look), T-113 (shop on screen), T-115 (server in a box), T-116 (dash on time), T-118 (specs as rules). In review: T-069, T-095, T-099, T-103, T-114. T-016 waits only for a fresh build on Michael's PC
- Michael played his first whole match on 23 December: `docs/VISION.md` point 6, R108 to R110. **He plays only big milestones from now on (R111)**: `docs/ROADMAP.md`, "The next big test"
- Rules versions are handed out: main 1.36 (protocol 8, T-099 takes 9), T-069 1.37 or 1.39, T-103 1.38, T-086 1.40, T-110 1.41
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
| T-117 | Choosing a skill tree on screen | 23 Dec |
| T-126 | The rehearsal for six costs less | 23 Dec |
| T-115 | A server in a box | 23 Dec |
| T-119 | The Smith over the network | 23 Dec |
| T-086 | Braum's Rampart and his held shield | 23 Dec |
| T-103 | Every press counts: dead presses 17.7% to 0.9% | 23 Dec |
| T-122 | Two item passives on one hit: only the larger pays | 23 Dec |
| T-097 | Bots a person can beat: beginners lose about 7 of 10 against average people | 23 Dec |
| T-118 | Specs as plain rules | 23 Dec |
| T-095 | Stats, items and two specs for each hero, designed and measured | 23 Dec |
| T-114 | Keys and settings, with colours for the colour-blind | 23 Dec |
| T-100 | Rooms over the network: open, join, pick, play, fetch the result | 23 Dec |
| T-111 | One look for the whole screen | 23 Dec |
| T-099 | The end of a match and the table on Tab | 23 Dec |
| T-107 | A bare machine can build the project | 23 Dec |
| T-109 | Items and the shop as plain rules | 23 Dec |
| T-069 | The Smith is in the match: he kneels, is claimed, strikes and returns | 23 Dec |
| T-098 | Our own playtest | 23 Dec |
| T-092 | Jinwoo's guard is a boxer's block, a fast Dragon Kick | 23 Dec |
| T-093 | Jinwoo's stance, his block, and a real ultimate | 23 Dec |

Earlier ones: `docs/archive/merged-2026-12.md`.

## Open

| Ticket | State | Waiting on |
|---|---|---|
| Steam test | waits | T-019 proved the open-source half. The rest needs Michael to accept Valve's SDK agreement, then a follow-up ticket. See decision 0003 |

## Numbers

| Tickets merged | Check failures before a merge | Bugs the reviewer caught | Bugs found after a merge |
|---|---|---|---|
| 106 | 6 | 100 | 1 |

The first two check failures were ticket notes of the orchestrator that the heartbeat pushed to main unchecked. The script now refuses that.

Mode: here
Heartbeat: 2026-12-25T04:20Z | run-20261222T1508-chat | 27 agents at work

# Progress

Current state only. Under 80 lines. A new session must be able to continue from this file alone.

## Now

- Phases: 1 is done but for its written proof (T-016). 2 and 3 run side by side and are in their last third: the whole match with buying, trees, item passives and six heroes is being joined. 4 has begun: rooms, Steam, the real look. Every phase is approved
- Look A chosen (R40), only the map is bought (R48). The tickets' states are in `docs/tickets/README.md`. The usage limit stopped everything on 23 December 21:30Z; all of it went on at 25 December 04:05Z, nothing was lost. T-016 waits only for a fresh build on Michael's PC
- Michael played his first whole match on 23 December: `docs/VISION.md` point 6, R108 to R110. **He plays only big milestones from now on (R111)**: `docs/ROADMAP.md`, "The next big test"
- Order into main: buying (#129), League prices with boots first (train-3), garbage-free guessing (#144), trees (#140), Vex, attack-move, Sable, Mira, item passives, attack speed. Each takes the next free rules number when it lands (main 1.42, protocol 12). Rulings: R135 is Vex, the next free one is R139
- The new bots (T-066) break a core in 66 to 78% of equal matches. Compare rule sets with them, never read their minutes as what people do. Ideas to end matches: play the Smith's rams first, then gates that burn down from 11:00
- Next up: T-149 and T-150, then T-070 (Forged Guard), T-120, T-062, T-071 (measure the pace with everything alive), T-074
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
| T-139 | Byte counts no longer go red by chance | 23 Dec |
| T-145 | No dash that never comes | 23 Dec |
| T-143 | The host chooses how strong the bots are | 23 Dec |
| T-116 | The dash starts on time | 23 Dec |
| T-114 | Keys and settings (now really on main) | 23 Dec |
| T-089 | Sounds of the duel | 23 Dec |
| T-121 | The Smith and the wall on the ground | 23 Dec |
| T-128 | A quiet frame stays quiet | 23 Dec |
| T-101 | Braum's body and moves | 23 Dec |
| T-110 | Stats and levels alive in the match | 23 Dec |
| T-113 | The shop on screen | 23 Dec |
| T-106 | The game client can join a room | 23 Dec |
| T-117 | Choosing a skill tree on screen | 23 Dec |
| T-126 | The rehearsal for six costs less | 23 Dec |
| T-115 | A server in a box | 23 Dec |
| T-119 | The Smith over the network | 23 Dec |
| T-086 | Braum's Rampart and his held shield | 23 Dec |
| T-103 | Every press counts: dead presses 17.7% to 0.9% | 23 Dec |
| T-122 | Two item passives on one hit: only the larger pays | 23 Dec |
| T-097 | Bots a person can beat: beginners lose about 7 of 10 against average people | 23 Dec |

Earlier ones: `docs/archive/merged-2026-12.md`.

## Open

| Ticket | State | Waiting on |
|---|---|---|
| Steam test | waits | T-019 proved the open-source half. The rest needs Michael to accept Valve's SDK agreement, then a follow-up ticket. See decision 0003 |

## Numbers

| Tickets merged | Check failures before a merge | Bugs the reviewer caught | Bugs found after a merge |
|---|---|---|---|
| 117 | 6 | 139 | 1 |

The first two check failures were ticket notes of the orchestrator that the heartbeat pushed to main unchecked. The script now refuses that.

Mode: paused since 2026-12-25T05:23Z, on Michael's word. Start nothing. Go on only when he says so: `docs/HANDOVER.md`
Heartbeat: 2026-12-25T04:20Z | run-20261222T1508-chat | 27 agents at work

# Progress

Current state only. Under 80 lines. A new session must be able to continue from this file alone.

## Now

- **Paused.** Read `docs/HANDOVER.md`: every open branch with commit, state and next step, the order into main, traps
- 120 tickets merged, main at f9a3bd94 is green. No agent works, no wake-up is set
- Phase 1 is done but for its written proof (T-016). Phases 2 and 3 are in their last third, 4 has begun. Every phase is approved
- He plays only big milestones (R111): `docs/ROADMAP.md`, "The next big test". His direction: `docs/VISION.md`
- Next free: ticket T-152, ruling R141. Check on the branches whether somebody took a later one
- After the order in the hand-over: T-070, T-120, T-062, T-071 (measure the pace with everything alive), T-074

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
| T-146 | Friends meet and play over Steam | 23 Dec |
| T-133 | Sounds in the game | 23 Dec |
| T-123 | Buying in a match | 23 Dec |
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

Earlier ones: `docs/archive/merged-2026-12.md`.

## Open

| Ticket | State | Waiting on |
|---|---|---|
| Steam test | waits | T-019 proved the open-source half. The rest needs Michael to accept Valve's SDK agreement, then a follow-up ticket. See decision 0003 |

## Numbers

| Tickets merged | Check failures before a merge | Bugs the reviewer caught | Bugs found after a merge |
|---|---|---|---|
| 120 | 6 | 151 | 1 |

The first two check failures were ticket notes of the orchestrator that the heartbeat pushed to main unchecked. The script now refuses that.

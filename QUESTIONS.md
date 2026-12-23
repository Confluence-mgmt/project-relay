# Questions

## Waiting on you

| # | Question | Why it matters | My suggestion |
|---|---|---|---|
| 3 | Read and accept Valve's Steamworks SDK agreement, download SDK 1.65, and say whether cloud runs may use the files | The real Steam connection cannot be tested without it. Everything else carries on | When convenient. No fee |
| 4 | Delete four branches on GitHub: `claude/T-089-sounds`, `claude/run-review-089-1`, `claude/run-T-093-1`, `claude/run-T-093-2` | They are public and hold sounds whose rights are not clean. Agents cannot delete branches here | Page "Branches" of the repo, the bin beside each name. Two minutes |
| 5 | Which sound feels like Jinwoo: dry, chi or a mix? File `two-flavours.mp4` in the chat, 19 seconds | The rest of his sounds, then Braum's and Kite's | Dry for normal punches, chi for the end of Q and for R |
| 6 | Look at `final.mp4` in the chat: new stance, block and Dragon Kick | Nothing waits, but it sets the bar for the others | Only say what bothers you |
| 7 | Turn on the PC with the Claude app open | One batch run in real Unity: tests and a build from a fresh copy. It closes Phase 1 and shows Jinwoo's new moves in the engine | Two or three minutes, nothing to play |
| 8 | Three questions of taste on stats, items and specs: crits you see coming or League's dice? Is "Killing Blow" the right name for Jinwoo's glass cannon? Is "every item 800, every part 200" pleasantly simple or too simple? | The first pages of `docs/design/STATS.md`, `ITEMS.md` and `TREES.md`, two minutes each | Crits you see coming, Killing Blow, simple |
| 9 | May I merge #96 "every press counts" and #102 (a small character tool)? | Both have passed the check and an independent review. At 13:45 UTC on 23 December the safety check blocked a merge, because I had put #102 into the command before anyone had reviewed it. I have tried neither again. Braum's wall (T-086), the Smith over the network (#106) and the exact dash (#108) contain #96, so they wait with it | Yes to both |

## Worth your eye when you play

Nothing waits on these. The map points follow section 06's own numbers, so I changed nothing.

- There is no short way from a lane to the pit: middle of the upper road to the pit is about 61 m, or 11 to 12 seconds.
  Middle of one road to the middle of the other is 91 m. Ganks and rotations may feel slow.
- The pit has six ways in, not four, because the two camp 2 paths also open into it.
- If one hero of each team finishes claiming the Smith on the very same tick, section 10's "lowest ID" rule gives it to
  blue every time. It takes two F presses in the same 1/30 s, and every such tie is logged. A fairer rule is possible.
- After a dash away from an enemy you were attacking, Jinwoo runs straight back to attack, because the order still
  stands. The other choice is that a dash ends the attack order. The spec does not say.

## Decided while you were away

| # | What came up | What I chose | How to undo it |
|---|---|---|---|
| 1 | Does forest block sight, or only the four sight walls? | Only the sight walls (R13) | Say so, or judge it in the first real match |
| 3 | Which way do equal routes break? | Mirrored for each team, so neither walks further (R15) | Change R15 |
| 4 | Small ability timing rules the spec left open | R16 to R21 in `docs/RULINGS.md` | Change the ruling |
| 2 | When does attacking from brush reveal you? | From the start of the windup (R14) | Change R14 |
| 6 | When exactly a skill pick counts, and what "safe" and "threatened" mean for test bots | R29 to R31 in `docs/RULINGS.md` | Change the ruling |
| 5 | Who is paid when something other than a hero kills, and what exactly happens at 15:00 | R22 to R25 in `docs/RULINGS.md` | Change the ruling |

Defaults chosen at kick-off are in `docs/RULINGS.md`, marked "Default".

## Stopped at a one-way door

| # | What is ready | The last step that is yours |
|---|---|---|

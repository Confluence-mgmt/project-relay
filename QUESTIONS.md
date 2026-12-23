# Questions

## Waiting on you

| # | Question | Why it matters | My suggestion |
|---|---|---|---|
| 1 | Do you approve the skill trees, or is there a line you want changed? The table is in the chat, the long version on branch `claude/T-062-trees`, `docs/design/TREES.md` | Nothing of the trees is built before your yes | Yes, with the names as they are |
| 2 | About 20 minutes on your PC while you are away from it | The new duel and the whole-match window have never run in Unity. After that you can play a whole match | Busy on 23 December, 00:08. He says when |
| 3 | Read and accept Valve's Steamworks SDK agreement, download SDK 1.65, and say whether cloud runs may use the files | The real Steam connection cannot be tested without it. Everything else carries on | When convenient. No fee |
| 4 | Delete four branches on GitHub: `claude/T-089-sounds`, `claude/run-review-089-1`, `claude/run-T-093-1`, `claude/run-T-093-2` | They are public and hold sounds whose rights are not clean. Agents cannot delete branches here | Page "Branches" of the repo, the bin beside each name. Two minutes |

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

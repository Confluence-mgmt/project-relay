# Hand-over: where we stopped on 25 December 2026

Michael asked for a pause ("put it on pause ... so we can just pick back up like we never left"). Everything was stopped at
01:23 in La Paz (05:23Z). Nobody works, no wake-up is set. Everything unfinished is saved on its own branch on GitHub.

**To go on, Michael pastes:** "We go on with Project Relay. Read AGENTS.md, PROGRESS.md and docs/HANDOVER.md, check whether
they are still true, set Mode: here, and go on with the loop in the order written there. You are the only orchestrator."

## What works on main (`f9a3bd94`, check green, 120 tickets)

A whole 3v3 match with bots, three heroes (Jinwoo, Braum, Kite), stats and levels, buying in the match, shop screen, the
Smith, camps, rooms on the server, keys and settings, sounds, and rooms over Steam (never tried with the real Steam yet).

## The order into main

Shared numbers (rules version, protocol, replay, checksums, matrix page) clash between these, so one after the other.
"Approved" is only for the commit named. After every join: new checksums, `relay-tools matrix accept`, `scripts/ci.sh`.

| # | What | Branch, commit | State | Next step |
|---|---|---|---|---|
| 1 | Room screens T-125, #130 | `T-125-rooms-on-screen` f0102da0 | Approved at 5962a7e9. After it: main joined, one doubled line out of a test stand-in, the settings file in the same folder as the match uses. **Red after the join:** `The_menu_in_a_match`, "that was for the other window" | Windows in a match (#141, below) holds this work joined with main and is green. Review #141 and merge that: it brings this along |
| 2 | Big join, train-3, #139: League prices, crits by luck, boots first, Vex, bots at the Smith (T-124) | `train-3` d8e8065e | Green. relay-1.46, protocol 15, replay 11. **Reviews missing:** the places where the sides meet, and T-124 (3d6ef67a) | Review `git show --remerge-diff` of its merges and T-124, then merge |
| 3 | No memory garbage while guessing T-144, #144 | `T-144-no-garbage` a3b02755 | Approved at 1565d4b3 if the test `Restart_empties_every_list` is added; it is, and 2f6a32cb is green. After main was joined in, a3b02755 is **red**: `A_guess_makes_no_garbage` for Kite at 140 ms. The same happens on the join with train-3 | Find what makes garbage for Kite. Join with train-3: every list in `TickData` needs a line in `Restart`; the test names what is missing |
| 4 | Attack speed, haste, move speed T-112, #147 | `T-112-pace` 493a3bf1 | **Approved**, green | Join after 2 |
| 5 | Skill trees T-130, #140, joined with T-112 | `train-6` 15313170 | T-130 approved at 22a37257. The join was stopped in the middle and stands on an older train-3 (73b89de6), but its last commit is green | Take in d8e8065e, see what the builder still had open (his commits and the diff), review the joins |
| 6 | More of the trees | `T-130-follow-up` 7021ab40 | Stopped in the middle. The last commit is green, but the work is not finished | Compare with the review findings in the ticket, finish, review |
| 7 | Vex's repairs T-137 | `T-137-vex-2` 3dfeca0b | Green, on top of train-3 | Review. Vex is weak: 47% regular, 36% strong |
| 8 | Attack-move, heroes hit back T-104, #135 | `T-104-attack-move` c2f01fdb | Green, protocol 15, relay-1.45 | Second review |
| 9 | Kite's Turn T-105, #150 | `T-105-kites-turn` 7c117c16 | **Approved** at be1e814b, main joined since, green | Merge after 2. 8 and 9 both change Kite's checksum and seed: the later one makes them anew |
| 10 | Sable T-136, #142 | `T-136-sable-2` 9c400917 (not the branch in the PR) | Green, relay-1.47, protocol 16, replay 12. Never reviewed | Review, and look at ruling R140 |
| 11 | Mira T-138, #136 | `T-138-mira-2` fa8ce9e6 | Green, on top of train-3 | Review |
| 12 | Item passives T-131, #154 | `T-131-passives` 2db1e14b | One red test: Mira at 80 ms is off by 558 mm, limit 550. Stands on 2, 4, 5, 11 | Find the 8 mm. Do not raise the limit |
| 13 | Trees of the new heroes T-149 | `T-149-new-trees` 3765b087 | **Red:** `PingTests.Within_the_bands`, the same test as T-131 | Look for one cause for both, pull request, review |

These do not wait for that order:

| What | Branch, commit | State | Next step |
|---|---|---|---|
| Sounds that warn T-148, #148 | `T-148-sounds-that-warn` fad9381b | Green, all review points built | A short look at what came after 271f9c7e, merge |
| Windows in a match T-134, #141 | `T-134-windows` 2a899d29 | Green, holds T-125. Three review points repaired | Second review, merge. It brings 1 with it |
| Real settings T-150 | `T-150-settings-real` ab5fa81c | Two red tests: the test's mouse lies at (0,0), the edge. Put it in the middle in `OpenGame` | Merge T-134 in. Then: how abilities go off (quick, mark, release), shake, flashes, hide the ping key and the language, team colours in the rooms, a test for each setting |
| Reading makes no garbage T-151, #152 | `T-151-snapshots-no-garbage` 9bd45c02 | Stands on T-144 and is red for the same reason (Kite, 140 ms) | Repair T-144 first |
| The check counts tests, #151 | `check-counts-tests` 7d8f303a | Green | Review, merge |

## Looks

All unfinished, none has a pull request but the pen. The page named holds the judge's points and the open list in order.

| What | Branch, commit | Blind judge | Page |
|---|---|---|---|
| Screen T-129 | `T-129-screen-look` 8bc0900d | Round 3 not judged. 129 parts are cut | `docs/design/SCREEN.md` |
| Pen that draws it in Unity T-147, #153 | `T-147-new-pen` 718e7165 | Red by a hair: a frame of six ultimates took 8.2 ms, the limit is 8. Never seen in Unity. The atlas needs 2048 x 4096 | `docs/design/SCREEN-IN-UNITY.md` |
| Minions, gates, Smith, camps T-135 | `T-135-world-models` cfc0f713 | First 6 of 10, six points built, round 2 not judged | `docs/characters/WORLD.md` |
| Kite T-108 | `T-108-kite` 05f1ae56 | see page | `docs/characters/KITE.md` |
| Sable T-140 | `T-140-sables-body` 8d6441af | 7 at game size, 5 close up | `docs/characters/SABLE.md` |
| Vex T-141 | `T-141-vexs-body` ea8469cd | 7 and 5: a cobra's hood, not a beak | `docs/characters/VEX.md` |
| Mira T-142 | `T-142-miras-body` fac6a772 | 6.5 and 5.5 | `docs/characters/MIRA.md` |

**Before any public picture:** the prism on Sable's cape recalls the cover of Pink Floyd's The Dark Side of the Moon, and she
as a whole recalls Storm. Redraw both. Braum and Jinwoo need new names.

## Traps

- Merging without looking for new lists in `TickData`: the shop breaks on the server and git reports no clash (T-144).
- Branches of T-142 and others follow `origin/main`: push with `git push origin HEAD:refs/heads/<branch>`.
- With T-134's settings and T-104's: keep T-134's, and let `AttackMoveKey` read `GameAction.AttackMove`.
- The choice of trees at 2:00 and 6:00 on screen is not connected yet: `DuelScreen.Open`, `SpecWindow` with `MatchSpecs`,
  between the opener and the settings; `OwnPanel` and `WaitingSkill` must know taunts.
- GitHub's check does not run the tests of Sable, Vex and Mira in `Tools/characters`: `check.yml` names each hero.
- T-112: Kite in boots after a block walks at 134% of the kit, more than `FastestWalkPercent`. The snapshot must say who
  casts: a new ticket. `OwnPanel.cs` 65 and `CastBook.cs` 327 fill the ring by the kit's cooldown, without haste.

## Measured, for the balance later

- Gates at 3 armor a minute (T-131): half of the regular matches are over by 13:44, 70% end by the core. Strong: 12:27, 78%.
- Kite's Hunter wins 57% with strong bots, the limit is 55. Alone against one, Sable loses to everybody (7 to 36%), in a
  team she wins 56%. Jinwoo beats Kite 93 of 100 alone; proposal: 30 instead of 38 health a level.
- The first full item comes at 7:00, League's share would be 6:20. Measure everything again when 2 to 13 are in.

## Waits for Michael, nothing urgent

1. New names for Braum and Jinwoo before anybody outside sees the game.
2. One try with the real Steam on his PC, 5 minutes: `Server\Relay.Steam\try-on-pc.ps1`.
3. A server that friends can reach costs about 20 dollars a month. Only when we want to play with friends.
4. Does he like the new look and the sounds? The pictures and films are on the work machine, see below.

## Only on the work machine

`/home/claude/keep` (pictures, films, finished models, reviewers' probes) is not on GitHub. The machine is kept for up to
30 days, perhaps less. If it is gone: every model, sound and picture can be made again with the scripts in `Tools/`, only
the films, the judges' pictures and the probes are lost. The agents' memory is gone too; the pages above are enough.

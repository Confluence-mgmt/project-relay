# Roadmap

Write the next phase's tickets as soon as the current phase has no free ticket left, and carry straight on. No stop
between phases. Michael approved every phase below on 22 December 2026.
Dates are section 27's forecast counted from 22 December 2026. A missed finish line moves the date, never the scope.

## The user's path

Install from Steam → join a friend's room with a code → pick a hero → load in → lane, jungle, duel, fight the boss,
choose a skill branch → destroy the core → see the result → rematch. Every phase makes more of this real.

| Phase | Finish line in short | Spec features | Forecast |
|---|---|---|---|
| 1 | Two clients move, one attack lands, both agree, the replay matches | `platform`, `sim`, start of `transport` | 5 Jan 2027 |
| 2 | A real Jinwoo duel between two PCs | `jinwoo`, `transport`, `arena`, `visual`, `duel` | 2 Feb 2027 |
| 3 | A full match against bots, start to core | `economy`, start of `trios` | 16 Mar 2027 |
| 4 | Six people play two matches with the first three heroes | `trios`, `smith`, `sessions`, `trees`, `trial` | 27 Apr 2027 |
| 5 | All six heroes, invite rooms, Playtest build ready for review | `catalog`, `fullroster`, `steam` | 25 May 2027 |
| 6 | Six people finish and rematch from Steam | `v1` | 22 Jun 2027 |

## The next big test for Michael

He plays once, when all of this is in one build and our own playtests are happy with it (R111): Jinwoo, Braum and Kite with full kits
and their own bodies, moves and sounds; stats, items and the shop; both skill trees for each, chosen on screen; the Smith; fair brush;
bots at three honest levels; a result screen. The map in its real look. Before that nobody asks him to play.

## When the game looks like the game (R130)

1. **Now: the core at V1 level.** Stats, items and shop, both skill trees for three heroes, the Smith, bots that use all of it, rooms. That is
   the rest of phase 3 and the start of phase 4. Plain shapes are fine here, because only our own agents look at them. Artists work ahead
   beside it: Braum and Kite move, effects, sounds, the new interface.
2. **Then: the real look, as one block.** It starts when a whole match with items, trees and the Smith runs and our own playtests are happy.
   Map (Michael buys Z! MOBA Environment, $65; the repo goes private before the first bought file), heroes with their moves and
   effects, minions, camps, the Smith, gates and core, interface (T-129), sounds.
3. **Then: Michael's first big test**, on the real map with real heroes. Never before.
4. **After it: polish** for as long as it takes, beside heroes four to six and Steam.

## Phase 1: Two players, one hit

**Finish line:** from a fresh copy of the repo, Michael starts a server and two game windows on his PC. Each player
right-clicks to move, one attacks the other, and both windows show the same HP. The saved replay plays back to the
same result. Placeholder shapes, flat ground.

**Before that, checkable from a phone:** a web page that plays back a server match from above (T-013).

**Lanes**

| Lane | Tickets | Parallel or serial | Why |
|---|---|---|---|
| Foundations | T-001, T-002, T-003, T-009 | Parallel, all four can start at once | Each only adds its own new files |
| Contracts | T-004 | Serial | Owns the shapes every other part uses |
| Rules | T-005, T-006, T-007 | Parallel | One stage of the tick each |
| Messages | T-008 | Parallel with Rules | Only adds protocol files |
| Small fixes | T-017, T-018 | Parallel | Files nobody else owns |
| Joining up | T-010, T-011, T-012 | Serial | Each owns the place where parts meet |
| Replay page | T-013 | Parallel with T-012 | One new command and page |
| Unity | T-014, T-015 | Serial, on the PC | Need the Unity editor |
| Proof | T-016 | Serial, on the PC | Runs the finish line and records it |

**Merge order:** T-001, T-002, T-003, T-009, T-004, T-005, T-006, T-007, T-008, T-017, T-018, T-010, T-011, T-013, T-012, T-014, T-015, T-016.
T-014 can merge as soon as Unity is installed.

**Longest chain:** T-001 → T-004 → T-006 → T-010 → T-011 → T-012 → T-015 → T-016.

**What stops it if Michael is busy:** only T-014, T-015 and T-016. The cloud loop can finish the other fifteen alone.

## Phase 2: Jinwoo duel

**Finish line:** two people on two PCs fight a full Jinwoo duel with every button, over a real network. A parry is
readable. Results are recorded at 30, 80 and 140 ms delay (T04 to T10, T19, T23, X03).

**Still ahead:** The map pieces Michael picks, laid over our layout; One finished corner of the map, the art sample he approves; The real Steam connection; A duel between two PCs over the internet.

**Lanes**

| Lane | Tickets | Parallel or serial | Why |
|---|---|---|---|
| Early starts | T-019, T-020, T-021 | Parallel, from day one | New files only, need nothing from late Phase 1 |
| Map | T-022, T-031, then T-028 | Serial | The map needs navigation, walking needs the full loop |
| Contracts | T-023 | Serial | Owns the shapes the ability tickets use |
| Abilities | T-024, T-025, T-026 | Parallel | One part of a cast each |
| Jinwoo | T-027 | Serial | Joins the ability parts into one hero |
| Network | T-032, T-037, T-041, T-029, T-030 | Serial | Server side first, then the client |
| First playable | T-015, T-046 | Serial, on the PC | Two windows or a bot, plain shapes |
| Look and feel | T-047, T-048, then one finished map corner with a real Jinwoo | Side by side with the rules, from now on | Borrow the map and character bases, build every animation ourselves |

**Merge order:** T-019, T-020, T-021, T-022, T-023, T-024, T-025, T-026, T-031, T-027, T-028, T-032, T-037, T-041, T-029 and T-042, T-030, T-045.

- **Look and feel, Michael on 22 December:** borrow the map and character bases, free or bought. Build all animations ourselves in Blender from free starting clips, no paid animation packs. It has to feel like League of Legends: fluid, snappy, readable. Next tickets after T-047 and T-048: his chosen map pieces laid over our layout, Jinwoo's body, all his moves, effects, sound, then the interface.
- First job: prove Steam Networking Sockets works from a plain .NET program on Linux. Decision 0001 depends on it.
- Carried over from Phase 1: Hold must also attack enemies already in range (section 04). In Phase 1 it only stands still.
- **Waits for people:** Michael approves the lane and character sample, then five new viewers (section 17).

## Phase 3: A whole match

**Finish line:** a full match runs against bots with both lanes, six camps, gates, core and overtime, and ends with one
correct winner (T01 to T03, T13, T14).

**Still ahead:** Items alive in the match; Bots that buy items; Minion and camp models and animations; Gate, core and base art; The whole map dressed.

- Order: T-050 first and alone, because it is the contract. Then T-051, T-052, T-053 and T-054 side by side, each with its own folder and stage.
- When T-050 is merged, `MatchMaps.Crossroads.Map.MakeAll()` must run once at server start (T-045).
- Kite (T-064): the own snapshot needs SpeedBuff and NextBasic, everyone needs slot, start and aim of a running Rail for its line. Before a second hero gives speed, make it a status. He clears camps faster than the jungler, and can hold a camp at its leash edge without losing HP: camp rules, T-061.
- The setting for damage against camps (R59) belongs to the first ticket for Braum.
- Whoever brings units to the snapshots must also load them into the client's own small world (T-030), or your own hero walks through minions and is pulled back.
- Watch in the first playtests: a perfect laner has all six ranks at 9:14, so later gold gives him nothing (T-053).
- `GoldEarned` without an other hero is passive gold, six times a second: never send it. A return must snap on screen, not glide (T-053).
- Whoever brings units to the server: `TeamView.cs` must use `TeamSight.Sees`, or gates and minions give no sight in snapshots. `docs/UNITS.md` has the full list.
- Early starts: T-035, the match arithmetic, T-039, the jungle camps, T-040, minions and towers, and T-044, what the test bots decide. New files only, so they run beside Phase 2.
- Whoever connects T-039 must check `IsHere` before `Hit`, which throws while the camp is away, and test the real sidestep of Ember's bolt.
- Whoever adds a body size must add it to `PathTests.Never_longer_than_the_grid_route`: the route search is proven for 350 and 500 mm only.
- Six long route searches on one tick took 20 to 65 ms in a debug build (T-028 review). Measure it in release once minions walk too.
- Whoever connects T-035 must test: no structure damage from tick 27,000 on (R24), the dead hero and his allies are filtered out before gold is paid, and passive gold stops when the match ends.
- A hero that teleports in the middle of a tick (respawn, recall) must not be swept across the map by shots in the air (T-025 review).
- Before minions walk or a gate can fall: T-045. Until then a fallen gate would crash a match on the real map.
- Bots alone (T-044) never break a Smith seal, never attack a gate on purpose and never take the overtime ring. A bot match that must end with a winner needs one more ticket. The wiring ticket must always list standing gates and cores, must test that no unseen unit is listed, and must reset the training target's HP per drill (section 32).
- T-042 gives sight for a following shot to heroes only. Whoever adds minions and structures must add their sight, best as one shared rule.
- Decide first: when two attacks kill on the same tick, the kill goes to the lower seat number today. Once kills pay gold, that would always favour the west team. It needs a fair rule (section 10 asks for the same check).

## Phase 4: First trio

**Finish line:** six people play two matches in a row, with the boss and skill trees, and a clean rematch
(T11, T12, T15 to T18, T20 to T22, T24).

**Gates from `docs/VISION.md` (Michael):** no Smith in a real match and no balance pass before T-061. No skill tree is built before T-062. No hero is finished before his row in T-063 is clean.

**Still ahead:** The Smith's body and moves; Skill trees alive in the match; Two trees each for Jinwoo, Braum and Kite; Accounts and sessions; The server rented in the region; Lobby, party and hero pick; Reconnect after a drop; Rematch; Two matches with six people.

- Early starts: T-038, the Smith's rules, and T-043, the skill choices. New files only.
- Whoever connects T-043 must call `Apply` in `CastingStage.StartCasts` after a finished cast is cleared and before a kept or new one is taken, also for dead heroes.
- Whoever connects T-038 must also: test that one broken seal is not enough to claim, stop a walking hero before `Claim` when he presses F, call the rules on every tick in order, refuse undefined pings at intake, and never report a block for a wave that is used up. A wave must be able to hit both teams.
- **Turn on `docs/STRICT-MODE.md` before the first session ticket.** Real accounts and reports start here.
- The repo should be private by now. It must be private the moment the first bought file goes in: the sellers' licences do not allow giving their files away.

## Phase 5: Full roster and Steam

**Finish line:** six heroes and all 24 final builds work, rooms work by code, and a Playtest build is ready to submit
(X04 to X13).

**Gates from `docs/VISION.md` (Michael):** T-062 settles each hero's trees first. T-063 runs again for every hero and every tree.

**Still ahead:** Sable: all her abilities; Vex: all his abilities; Mira: all her abilities; Sable's body and moves; Vex's body and moves; Mira's body and moves; All 24 final builds work; Rooms by code; First match lesson and training; Colour-blind, captions and other help; Speed on a weak PC; Music and final sound mix; Store page, notices and the Steam build.

## Phase 6: V1

**Finish line:** six people install from Steam, finish two valid matches and rematch, with every test in sections 26
and 41 recorded (X14 to X20, then all).

**Still ahead:** Every test in the spec run and recorded; Test evenings with six people; Balance from real matches; Recovery and cheating checks; Fixes from testers; The build on Steam.

## Things only Michael can do, with lead time

| Needed by | What |
|---|---|
| Phase 1 | Install Unity Hub and editor 6000.3.31f1 with Windows build support |
| Phase 2 | Approve the art sample. Find five new viewers. A second person with a PC for the duel |
| Phase 4 | Six testers. A host for the regional server. Player notice, contact and conduct text |
| Phase 5 | Steam partner account and app. Check the current fee and waiting periods early, well before Phase 5 |

## Later

Public matchmaking, more regions or heroes, ranked, commercial Early Access, monetization, other modes.

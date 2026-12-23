# Units in a match

The contract from T-050 for everyone who builds on minions, structures, camps, gold and the match end.
The exact rules of each call, and who may write which field, are in `Sim/World/Stages.cs`. If the two disagree, the code is right.

## When it applies

A match has units, gold and an end only with a `MatchField`: roads, gates, cores, camp homes, fountains, base radius.

- In a stage it is `tick.Field`. It comes from the map: `MatchMaps.FullCrossroads` ("crossroads-full"). It shares its grids with "crossroads".
- Without a field none of the new stages is ever called, and a match is six heroes as before.
- On tick 0 the loop places structures and camps itself.
- A replay names its map, and that also says whether there are units.

## Ids (`EntityIds`): they only go up and are never used twice

| Ids | What |
|---|---|
| 1 to 6 | Heroes, seat + 1 |
| 11 to 16 | Blue core, upper gate, lower gate, then red in the same order (blue + 3) |
| 21 to 26 | West Fang, Shell, Ember, then east (west + 3) |
| 31 | The Smith, as the source of his strikes. He is no unit: `TryFind` finds nobody |
| 101 and up | Minions. Spawn a wave foremost first, in the same order for both teams |

## State (`WorldState`)

- `Minions`, `Structures` and `Camps` are arrays of structs. Change `world.Minions[i]` in place or through a `ref`, never a copy.
- Minions and camps have Id, Place, StartPlace, MoveRemainder, Facing, CastId, `State` (the rules type) and `Path`. Structures do not walk.
- Look up: `TryFind(id, out UnitInfo)`, `UnitCount` and `UnitAt(i)` (lowest id first), `IndexOfMinion(id)`. Add: `SpawnMinion(...)`.
- A dead minion stays with 0 HP until the close. Fallen structures and camps that are away stay in their lists.
- Heroes have `Rank`, `MaxHp` (with the rank) and `ImmuneEndTick`. Use `hero.MaxHp`, never `hero.Def.MaxHp`.
- `world.Status` is a `MatchStatus`. Once `IsOver`, nothing is played any more. Only the tick goes on.

## Your state goes into your files, never into the shared types

| Ticket | Folder `Sim/Loop/Stages/` | Files |
|---|---|---|
| T-051 | `Lanes` | `LaneStage`, `LanesState` (`world.LanesMemory`), `MinionPath` |
| T-052 | `Camps` | `CampStage`, `CampsState` (`world.CampsMemory`), `CampPath` |
| T-053 | `Economy` | `EconomyStage`, `EconomyState` (`world.EconomyMemory`) |
| T-054 | `Ending` | `EndingStage`, `EndingState` (`world.EndingMemory`) |
| T-069 | `Smith` | `SmithStage`. His state is `SmithState` in `Sim/Smith` (`world.SmithMemory`) |

- Every field also goes into `WriteTo`, arrays into `Clone`. Tests catch a forgotten one.
- `MinionPath` and `CampPath` are structs, so an array in them is null until you set it. Treat null as empty: write length 0.
- Fill your own lists in your own tests and try them with `StateFields`.
- These fields change no pinned checksum. Do not touch `RulesVersion`: it goes up once, when the tickets are merged.
- Working memory that saves an allocation may stay in the stage: a readonly field called `_work...`, emptied before each use.

## One tick (* only with a field)

1. Accept, Expire, `Economy.ReturnHeroes`*, `Lanes.SpawnWaves`*
2. ApplyOrders, StartCasts, `Smith.Halt`* (F), UpdateAttacks, Reveal, MoveDashes, Move, `Lanes.Act`*, `Camps.Act`*, `Smith.Strike`*, ReleaseAttacks,
   ReleaseCasts, reveal
3. FlyShots, `Economy.RunFountains`*, ResolveHits
4. `Lanes.AfterHits`* (help an ally), `Camps.AfterHits`* (HP for a kill), `Smith.Claim`*, `Economy.Settle`* (gold, death times, then ranks),
   `Ending.Judge`*, close (fallen gates open the way, dead minions leave)

## Hurting someone

- `world.TakeCastId()` when the attack starts. Keep it in `CastId`, so that all its events share it.
- On release add a `PendingHit` to `tick.Hits`, or fire a shot:
  - `world.FireFollowingShot(ownerId, ownerTeam, castId, targetId, damage, speedMmPerSec, origin, canBeBlocked: ...)`
  - `world.FireShot(ownerId, castId, targetTeam, shotDef, origin, direction)`. Team null hits heroes of both teams: Ember's bolt.
- Gates, cores and fountains pass `canBeBlocked: false`.
- Never lower HP in any other way. Guards, shields, immunity, events and deaths are all in ResolveHits.
- `Act` must run for every unit on every tick. `Hit` throws on a unit that has not acted.

## What happened

- `tick.Events`: hits, attacks and casts, now also of units.
- `tick.Deaths`: everyone a hit killed, with killer and place. Pay from this and nothing else, but for the pieces of a gate: those follow from its Damage events. With a `RivalId` the two share (R41).
- A camp woke: ResolveHits announces `CampWoke`. The camp stage has nothing to do for it, because the state already is `Fighting` with
  its first attack time set. For a rule of your own, compare the `Mode` after your `Act` with the one in `AfterHits`.
- A camp is hurt only by a hero inside its ring (`CampState.IsInRing`), where he stands when the hit lands. Anything else on it does nothing, and an
  attack order walks an archer into the ring first.
- A perfect block of a camp's attack makes it kneel, after all hits of the tick. The snapshot says so to who sees it: `Mode` (calm, fighting, returning,
  kneeling) and `Attack` (whom its tell is for, and when it lands).
- Who sees a camp die is decided by the sight before the first hit of the tick, so dying on that tick costs a team nothing.
- `tick.Announce(...)`: everything else. The kinds are in `MatchEventKind`. No rule may read them.

## Sight and moving

- `TeamSight.Sees(world, tick.Sight, team, place or unit)` is the only rule. Heroes see 12 m, structures 14 m, minions 7 m.
- `tick.Teleport(hero, place)` for respawn and recall. No shot is swept across the jump (R37).

## Notes for each ticket

- **T-051:** `tick.Field.Road(team, lane)` starts at the team's own core. The Smith's extra rams join in `SpawnWaves`.
- **T-052:** when a camp spawns, set `Place` and `StartPlace`. The HP for a kill is yours, the gold is not.
- **T-053:** the fountains are all yours (`FountainRules`). Their hits have the core of that team as source.
- **T-054:** you write `world.Status` and `EndingMemory`, nothing else.
- **The Smith:** what he does is in `tick.SmithEvents`, what he is in `world.SmithMemory`, and both teams may know all of it. F, letting go of F and
  the ping of a road are `Verb.Claim`, `LetGo` and `PingLane`. Intake refuses them until the wire has them. Then it puts them into `tick.SmithOrders`, not into
  `tick.Commands`, and refuses a ping whose `TargetId` is no `SmithLane`.

## Tests

- `new Simulation(world, new StageSet { Lanes = ... }, map, field)` for any mix of stages.
- `IdleStages` does nothing in all four stages. A test that is not about a stage puts it in, so that your code cannot break it.
- `TestField.Map`: the real map with all of it, for heroes and minions. `TestField.Crossroads`: the places, also for open ground. `StandingUnits`: every unit keeps up and does nothing else, so no
  ticket needs another one first. `UnitBattle`: a ready match with both.

## What the server, client and snapshots will need

- `MatchSettings` has to choose `FullCrossroads`, and `MakeAll()` runs once at server start.
- `MatchHost` ends a match when heroes die. With a field it must read `world.Status` instead.
- Snapshots need the units (id, kind, team, place, HP), rank, gold, and `hero.MaxHp`, all filtered through `TeamSight`.
- The protocol does not know `tick.Announcements` yet.

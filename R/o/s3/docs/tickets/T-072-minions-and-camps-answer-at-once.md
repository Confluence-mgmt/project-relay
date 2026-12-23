## T-072 Minions and camps answer at once

**User:** Hitting a minion, a gate or a camp feels as immediate as hitting a hero, also at 140 ms.

**Lane:** parallel

**Machine:** cloud

**Spec:** 04, 21, `docs/UNITS.md`, RULINGS R62 to R64, R73

**Owns:** `Game/Packages/com.relay.client/Runtime/Client/**`, `Tests/Relay.Client.Tests/**`

**Stays out of:** Sim, Server, Protocol, Unity screens

**Blocked by:** T-059

**Good to know:** `OwnHero` finds targets only among heroes. An attack order on a unit ends in its small world, so the hero may stutter until the server answers. It needs the units the snapshot shows, as bodies and as targets. Units are never moved or killed by a guess.

**Done when:**
1. Walking to a minion and the windup on it start on the next client tick. → `UnitPredictionTests.Starts_at_once`
2. Fights with minions, a gate and a camp at 30, 80 and 140 ms with 2% loss: snaps no more often than in a duel, numbers in the report. → `UnitPredictionTests.No_stutter`
3. HP, gold, death of a unit are never guessed. → `UnitPredictionTests.Never_invents_an_outcome`
4. A unit that dies or leaves sight in the middle of my attack ends it as the server does. → `UnitPredictionTests.Target_gone`

**Must-hold:** 3

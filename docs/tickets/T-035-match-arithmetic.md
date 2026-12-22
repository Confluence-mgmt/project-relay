## T-035 The match clock, gold and ranks as plain rules

**User:** Waves, gold, ranks, respawn times and the final result follow the published numbers exactly, for both teams alike.

**Lane:** parallel

**Machine:** cloud

**Spec:** 07 (waves, closing clock, respawn), 08 (income and ranks), 05 (rounding, half-open times)

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Match/**`, `Tests/Relay.Sim.Tests/Match/**`

**Stays out of:** World, Combat, Loop, map, minion movement and fighting, the skill tree. Nothing calls these rules yet

**Blocked by:** none

**Good to know:** plain functions that take numbers and give numbers, with no `WorldState`. Later Phase 3 tickets connect them. The first passive coin arrives at 00:10 (section 38). Lane waves run until 15:00 (RULINGS R5). Who landed the last hit when two hits kill on one tick is not decided yet: take the killer as an input and do not choose one here.

**Done when:**
1. For any tick, the wave schedule says whether a wave spawns and with which units, with rams from 10:00 in every second wave and the last wave before 15:00. → `WaveScheduleTests.Every_wave_of_a_match`
2. Gold for each source in section 08 is exact. An assist splits 40 between the helpers of the last 8 s, with the remainder to the lowest ID. → `GoldTests.Every_source_pays_its_number`
3. If the environment kills a hero, the enemy who damaged him most recently within 8 s gets the takedown. If there was none, nobody does. → `GoldTests.Environment_kills`
4. Each 400 earned gold gives one rank, up to six, and rank bonuses add to temporary bonuses before multiplying. → `RankTests.Ranks_and_bonuses`
5. Respawn time is right at every elapsed second of a 16-minute match. → `RespawnTests.Every_second`
6. The result is right for: a core at zero, both cores at zero on one tick, 15:00 by core HP, then by gate HP, an exact tie that starts overtime, five unbroken seconds in the ring, a contested ring, and a draw at 16:00. → `ResultTests.Every_ending`
7. Swapping the teams in any input swaps the answer and changes nothing else. → `ResultTests.Teams_are_equal`

**Must-hold:** 2

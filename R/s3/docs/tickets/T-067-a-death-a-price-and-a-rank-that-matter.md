## T-067 A death, a price and a rank that matter

**User:** Dying costs me a wave early and a gate late, a leader is worth hunting, and every quarter of a gate pays.

**Lane:** parallel

**Machine:** cloud

**Spec:** 07, 08, 32, 38, `docs/design/PACE.md` (Gold, Ranks, Death and gates), RULINGS R22 to R25, R41, R53 to R56, R78 to R81

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Match/**`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Economy/**`, `Game/Packages/com.relay.core/Runtime/Sim/Lanes/LaneNumbers.cs`, `Tests/Relay.Sim.Tests/Match/**`, `Tests/Relay.Sim.Tests/Lanes/**`

**Stays out of:** Camps, the Smith, server, protocol, bots

**Blocked by:** T-051, T-053

**Good to know:** the tables in PACE.md are the numbers. The price formula is one rule that does three jobs, so test it at every corner: leaders of a losing team, a team of equals, all gold as it stood when the tick began, two deaths on one tick, both teams swapped.

**Done when:**
1. Wait after death, 8 s and 1 s more for each 45 s, at most 25 s. → `RespawnTests.Longer_waits`
2. The price from 60 to 300 by the formula, paid to whoever gets the takedown. → `GoldTests.The_price_on_a_head`
3. Gate pieces at 75, 50 and 25%, 60 to each when it falls, gates have 2,400 HP. → `EconomyAliveTests.Gates_pay_in_pieces`
4. Half pay for a missed last hit to the nearest hero within 10 m, once for each minion. → `EconomyAliveTests.A_missed_last_hit_pays_half`
5. Ranks cost 250 to 750 and give 40 HP and 3% each. → `RankTests.New_ranks`

**Must-hold:** 2

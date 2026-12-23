## T-098 Our own playtest

**User:** When I play, the obvious things are already found and fixed.

**Lane:** parallel

**Machine:** cloud

**Spec:** 25, 26, RULINGS R94, R96, R108 to R111, `docs/VISION.md`

**Owns:** `Tools/Relay.Tools/Playtest/**`, `Tests/Relay.Tools.Tests/Playtest/**`, `scripts/playtest.sh`, `docs/design/PLAYTEST.md`

**Stays out of:** Rules, bots, Unity, `Tools/Relay.Tools/Matrix/**`

**Blocked by:** none

**Good to know:** in ten minutes of his first match Michael found four things that all our tests had passed: the ultimate casts too slowly, a guard that does not visibly go where he points, bots nobody can beat, and brush that can be abused. All four can be measured. This ticket makes a playtest that asks what a player with ten years of League would ask, and runs without a person.

**Done when:**
1. One command plays a batch of matches and duels and writes one page: what is fine, what is suspicious, with the tick to look at. → `scripts/playtest.sh`
2. It would have found all four, shown on relay-1.29. → `PlaytestTests.Finds_what_Michael_found`
3. Questions for every ability: time from press to effect against known heroes in League and Dota of the same kind, chance to hit a person who reacts in 0.25 s at useful ranges, whether body and effect point where the player pointed, whether a press ever does nothing visible. → `docs/design/PLAYTEST.md`
4. Questions for a match: how long a player has nothing to do, how often he dies without a chance to answer, gold and power gaps by minute, time in brush, whether an average simulated player can win at each bot level.
5. The benchmark values have sources. A new hero or item is judged by adding data, not code.

**Must-hold:** none

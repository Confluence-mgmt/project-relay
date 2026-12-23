## T-066 Bots play a whole match to a winner

**User:** Six bots play a real match with lanes, camps, gates and an end, so that every change to the pace can be measured in minutes, and you have opponents to play against.

**Lane:** parallel

**Machine:** cloud

**Spec:** 05 to 10, 24, 32, RULINGS R29 to R31, `docs/VISION.md` point 1

**Owns:** `Game/Packages/com.relay.core/Runtime/Sim/Bots/**`, `Tests/Relay.Sim.Tests/Bots/**`, `Tools/Relay.Tools/Match/**`, `Tests/Relay.Tools.Tests/Match/**`

**Stays out of:** Rules of the match, server, protocol, Unity, the Smith (T-061 first)

**Blocked by:** T-051

**Good to know:** T-044 decides single moments: whom to hit, when to guard, when to walk away. What is missing: a role for each seat (upper lane, lower lane, jungle), last hits, a route through the camps, pushing with a wave, attacking gates and the core on purpose, going home when low, defending, grouping for a fight, the overtime ring. A bot may use only what its team sees. T-061 needs the numbers.

**Done when:**
1. 200 matches of six bots on the full map all end by the rules, at least 90 in 100 before the draw at 16:00, none is stuck or voided. → `WholeMatchTests.They_all_end`
2. Swapping the teams swaps the result, and neither side wins more than chance allows. → `WholeMatchTests.No_side_has_an_edge`
3. `relay-tools match --count 200` prints length, gold and rank curves, first gate, deaths, camps, last hits, who came back from behind, by hero and role. → `MatchReportTests.Tells_the_curves`
4. A bot never acts on what its team does not see. → `BotSightTests.Knows_only_what_it_sees`
5. Three strengths, from a beginner who reacts slowly to one who gives a good player trouble. → `WholeMatchTests.Stronger_wins`

**Must-hold:** 2

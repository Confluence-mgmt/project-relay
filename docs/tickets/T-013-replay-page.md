## T-013 Watch a match in a web page

**User:** Michael opens one file on any device and watches the match from above.

**Lane:** parallel

**Machine:** cloud

**Spec:** 04 (north up, 34 m wide view), 06 (map size), 23 (inspector)

**Owns:** `Tools/Relay.Tools/ReplayPage/**`, `Tests/Relay.Tools.Tests/ReplayPage/**`

**Stays out of:** Sim, Server, the replay format (T-011)

**Blocked by:** T-011

**Good to know:** load with `ReplayLoader`, run `Verify`, then step a `ReplayPlayer`. HP, attacks and refusals come from its `World` and `TickData`. There are `FinalTick + 1` states to show.

**Done when:**
1. `relay-tools replay-page <replay> <out.html>` writes one self-contained file with no outside links. → `ReplayPageTests.Is_self_contained`
2. It has play, pause, a time slider, single step and speed. It shows heroes with team shape as well as color, HP, attacks and the tick. → `ReplayPageTests.Has_controls_and_cues`
3. Positions in the page equal the simulation's at the first, middle and last tick. → `ReplayPageTests.Positions_match_the_sim`
4. It works at phone width. The pull request includes a screenshot at 390 and 1280 pixels wide.

**Must-hold:** 2

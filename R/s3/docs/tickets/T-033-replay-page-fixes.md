## T-033 Small fixes to the replay page

**User:** The match page never cuts a hero in half, and a broken file gives a message instead of a crash.

**Lane:** parallel

**Machine:** cloud

**Spec:** 23 (inspector)

**Owns:** `Tools/Relay.Tools/ReplayPage/**`, `Tests/Relay.Tools.Tests/ReplayPage/**`

**Stays out of:** Replay format, MapPage, `scripts/check.sh`

**Blocked by:** T-013

**Done when:**
1. A replay with impossible numbers, or an output folder that does not exist, exits 2 with a clear message. → `ReplayPageTests.Bad_input_gives_a_message`
2. Both views leave a margin around the map, so heroes on every edge and in every corner are drawn whole with their HP bar. → `ReplayPageTests.Edges_have_a_margin`
3. The page's own script is run in the check, not only read: with Node, it unpacks a page and gives the same positions and HP as the simulation at every tick. Where Node is missing the test fails with a message that says so. → `ReplayPageTests.The_page_script_agrees_with_the_sim`

**Must-hold:** 2

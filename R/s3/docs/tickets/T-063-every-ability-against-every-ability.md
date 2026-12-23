## T-063 Every ability against every ability

**User:** No two abilities in this game do something strange together that we did not know about.

**Lane:** parallel

**Machine:** cloud

**Spec:** 10 to 15, 36, 38, 41, `docs/VISION.md` point 3

**Owns:** `Tools/Relay.Tools/Matrix/**`, `Tests/Relay.Tools.Tests/Matrix/**`, `docs/design/MATRIX.md`

**Stays out of:** Rules of the match: a finding becomes its own ticket

**Blocked by:** T-060

**Good to know:** our simulation is exact and fast, so every pair can be played at every tick offset, distance and angle that matters, both ways, with teams swapped. Start with Jinwoo and Braum, then each new hero and each tree.

**Done when:**
1. `relay-tools matrix` plays every ability and basic of every hero against every one of every other hero, at every start offset, and writes one table: who wins, damage, what was blocked, interrupted, wasted. → `MatrixTests.Every_pair`
2. It flags what a player would call broken or janky, by written rules: both lose their effect, an effect without a visible cause, a one-tick window that decides everything, a hit after death, a stun that is never felt. → `MatrixTests.Flags_what_is_planted`
3. `docs/design/MATRIX.md`: each flagged pair with a verdict (bug, change, accepted) and what the animation has to show.
4. The check runs it for changed heroes and fails when a pair changes without a word. → `MatrixTests.Nothing_changed_silently`

**Must-hold:** 2

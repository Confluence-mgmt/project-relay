## T-073 See the whole match in Unity

**User:** I play a whole match against bots on my PC: lanes, gates, camps, gold and the clock are all there to see.

**Lane:** serial

**Machine:** pc

**Spec:** 04, 07 to 10, 20, `docs/UNITS.md`, RULINGS R35, R48, R49

**Owns:** `Game/Assets/Relay/**`, `scripts/play-match.*`, `Tests/Relay.Window.Tests/**`

**Stays out of:** Sim, Server, Protocol, prediction

**Blocked by:** T-049, T-059, T-066, T-072

**Good to know:** stand-in shapes, and they are never shown as progress on looks (R49). Units come from `Newest.Match.Units`, HP 0 is a death. Shots are drawn from the landing tick of the attack and the known speed, Ember's bolt along the camp's facing. A slam circle goes when the attack or the camp is gone. A camp on its way home cannot be hit and must look so. Return of a hero is a jump. Announcements come from `ClientState.TryTakeAnnouncement`.

**Done when:**
1. Minions, gates, cores and camps are drawn with HP, windups and shots, and a click attacks them. → `MatchScreenTests.Units_and_attacks`
2. Clock, own gold and rank, camp timers my team knows, return time, announcements in order. → `MatchScreenTests.What_the_match_says`
3. One start file plays a whole match against bots on Michael's PC to a winner. → written in PROGRESS.md
4. 60 pictures a second at least in the worst fight on his PC. → written in PROGRESS.md

**Must-hold:** 1

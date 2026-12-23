## T-143 The host chooses how strong the bots are

**User:** I open a room and choose bots a beginner can beat, or stronger ones.

**Lane:** parallel

**Machine:** cloud

**Spec:** 24, 26, `docs/design/BOTS.md` if it exists, T-097, T-106, T-115

**Owns:** the bot level in the room service, in the room messages and in `RoomClient`, with their tests

**Stays out of:** the bots' own play, the screen (T-125), Steam (T-132)

**Blocked by:** T-106, T-115

**Good to know:** today the service sets one level for everybody when it starts. T-120 adds a level in the middle later, so a new level must cost one line, and an unknown level is refused with a word, never a crash.

**Done when:**
1. The host's choice is kept in the room, everybody in the room sees it, only the host changes it, and only before the match. → `RoomBotLevelTests`
2. The match that starts uses exactly this level, and practice too. → `RoomBotLevelTests.The_match_gets_it`
3. An older client without the field gets the service's own level. → `RoomBotLevelTests`

**Must-hold:** none

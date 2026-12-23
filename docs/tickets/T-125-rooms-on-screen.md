## T-125 From the start to a match and back

**User:** I open the game, give my friends a code, we pick heroes and play, and afterwards we play again.

**Lane:** parallel

**Machine:** cloud

**Spec:** 14, 16, 18, `docs/design/SERVICE.md`

**Owns:** `Game/Assets/Relay/Runtime/Lobby/**`, `Tests/Relay.Game.CloudTests/Lobby/**`

**Stays out of:** service, protocol, rules, the match screen but for the line that opens it

**Blocked by:** T-106, T-111, T-114

**Done when:**
1. Open, join with a code, seats, ready, pick, load, play, result, again, against a made-up service. → `LobbyTests.There_and_back`
2. Every trouble says in plain words what happened and what to do. → `LobbyTests.Every_trouble_has_words`
3. Nothing secret on screen or in a log but the room code, and that can be hidden. → `LobbyTests.Says_no_secret`

**Must-hold:** 3

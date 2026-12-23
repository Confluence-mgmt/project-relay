## T-106 The game client can join a room

**User:** My game talks to the room service and sits down in the match it was given.

**Lane:** serial

**Machine:** cloud

**Spec:** 20 to 22, 39, `docs/design/SERVICE.md`

**Owns:** `Game/Packages/com.relay.client/Runtime/Rooms/**`, `Game/Packages/com.relay.client/Runtime/Client/MatchClient.cs`, `Tests/Relay.Client.Tests/Rooms/**`

**Stays out of:** Service, Unity screens, real accounts

**Blocked by:** T-099, T-100

**Good to know:** `MatchClient` can only name a seat today. It must be given a token. A small room client for the HTTP contract of SERVICE.md goes beside it, without Unity types, so that the screens only show what it says. .NET Standard 2.1, as Unity needs it.

**Done when:**
1. Room client: open, join by code, ready, pick, loading, result, again, with everything the service can say. → `RoomClientTests.Six_friends`
2. Lost line, a restart of the service, an old answer that comes late. → `RoomClientTests.Bad_lines`
3. Joining and coming back with a token. → `MatchClientTests.Token`
4. No token or session in a log or an error text. → `RoomClientTests.Says_no_secret`

**Must-hold:** 2

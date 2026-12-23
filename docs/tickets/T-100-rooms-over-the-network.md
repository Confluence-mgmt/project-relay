## T-100 Rooms over the network

**User:** I open a room, give my friends the code, we pick, and all six of us land in the same match.

**Lane:** serial

**Machine:** cloud

**Spec:** 20 to 22, 24, 39, `docs/design/ROOMS.md`, `docs/STRICT-MODE.md`, RULINGS R107

**Owns:** `Server/Relay.Service/**`, `Tests/Relay.Service.Tests/**`, `docs/design/SERVICE.md`, `docs/decisions/0004-room-service.md`

**Stays out of:** Rules, `Server/Relay.Rooms` beyond a missing hook, Unity, hosting, real accounts, anything that costs money or is public

**Blocked by:** T-094

**Good to know:** one plain .NET process holds the rooms, starts a match server for each room, waits until it is ready, hands every player a one-use seat token that lives 60 s, watches the heartbeat and calls the match void when it dies. Who a player is comes from an adapter: a local stand-in now, Steam later, and a release build must refuse to start with the stand-in. Borrow what .NET already has instead of writing a protocol. Runs on this machine only.

**Done when:**
1. Six test clients open a room, pick, play a short match with bots or people, see results and rematch. → `ServiceTests.Six_friends_twice`
2. A match server that dies, never gets ready or sends its result twice leaves nobody stuck. → `ServiceTests.Broken_match_servers`
3. A token works once, for one seat, for 60 s. Hostile and too many messages never hurt others. → `ServiceTests.Tokens`, `ServiceTests.Hostile_clients`
4. A second reviewer attacks it, as `docs/STRICT-MODE.md` asks.

**Must-hold:** 2

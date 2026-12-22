## T-015 Play the duel in Unity

**User:** Two game windows, right-click to move and attack, same HP on both.

**Lane:** serial

**Machine:** pc

**Spec:** 04 (right click, stop, hold), 16 (world HP), 21 (remote movement 2 snapshots behind), 24

**Owns:** `Game/Assets/Relay/**`, `Game/Packages/**/*.meta`

**Stays out of:** Shared packages. If one needs a change, that is its own ticket

**Blocked by:** T-012, T-014

**Good to know:** the server is `scripts/server.sh`, or on Windows `dotnet Server/Relay.Server/bin/Debug/net10.0/Relay.Server.dll` after a debug build. It listens on 127.0.0.1:47600, match id 1, and plays one match. Seat 0 is blue, seat 3 is red. Call `MatchClient.Update` every frame, clamp clicks to `Crossroads`, and interpolate `Recent` by `Tick`, because lost snapshots are missing. a hero killed mid-windup sends no cancel event. End its windup when a `Lethal` damage event arrives.

**Done when:**
1. Right-click on ground moves, right-click on an enemy attacks, S stops, H holds, and the click is acknowledged on the next frame. → `InputTests.Clicks_become_commands`
2. The other player moves smoothly between snapshots. → `InterpolationTests.Two_snapshots_behind`
3. HP on screen comes only from the server. → `HudTests.Hp_is_server_state`
4. Two windows and a local server play on one PC. A recording shows a hit and the same HP in both.
5. A release build has no local-only network in it. → `BuildTests.No_devnet_in_release`

**Must-hold:** 3, 5

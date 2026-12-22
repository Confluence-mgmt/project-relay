## T-059 A whole match over the network

**User:** The server plays a real match, with minions, towers, camps, gold and an end, and every player gets what his team may see.

**Lane:** serial

**Machine:** cloud

**Spec:** 06, 08, 09, 21, 22, 32, 38, RULINGS R24, R35, R41 to R56

**Owns:** `Game/Packages/com.relay.protocol/Runtime/**`, `Server/Relay.Server/**`, `Game/Packages/com.relay.client/Runtime/Client/ClientState.cs`, `Tests/Relay.Protocol.Tests/**`, `Tests/Relay.Server.Tests/**`.
Outside of its own parts, agreed with the orchestrator:
`Game/Packages/com.relay.client/Runtime/Client/MatchClient.cs`,
`Tests/Relay.Client.Tests/AnnouncementStateTests.cs`,
`Game/Packages/com.relay.core/Runtime/Sim/World/Stages.cs`,
`Tests/Relay.Sim.Tests/World/TestField.cs`,
`Tests/Relay.Sim.Tests/World/TestWorlds.cs`

**Also changed, but owned by others:** For the leak the review found: `Game/Packages/com.relay.core/Runtime/Sim/Camps/CampState.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Camps/CampParts.cs`, `Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Camps/CampStage.cs`, `Tests/Relay.Sim.Tests/Camps/CampTests.cs`, `Tests/Relay.Sim.Tests/Camps/CampRun.cs`. T-068 owns these folders, so it has to start from this one. And `Game/Packages/com.relay.core/Runtime/Sim/Replay/RulesVersion.cs`, which T-064 and T-065 raise too: whoever merges later takes the next number.

**Stays out of:** Rules of the match, prediction (T-030), Unity

**Blocked by:** T-051, T-052, T-053, T-054, T-056, T-030

**Good to know:** `docs/UNITS.md`, last part, is the list. The duel must keep working as it is: a match without a field stays without units. `TeamView.cs` uses its own viewer list today and must use `TeamSight.Sees`, or gates and minions give their team no sight. From the builders: camp timers only per team from `TimerFor(team)`, never spawn or return ticks; every camp announcement goes through the filter or it gives away steals; `Place` of a camp that is away means nothing; passive gold is never an event; own gold and return tick only to the owner, unless you find that good MOBAs show more; a hero's return is a jump, not a glide. An 80 minion fight is the worst case for size.

**Done when:**
1. A match on the full map runs on the server to its real end, by `world.Status`, and a replay of it verifies. → `FullMatchTests.Runs_to_the_end`
2. Units, structures, camps, ranks and HP arrive as deltas, only what the team sees. With the same seen things not one byte differs, whatever hidden units do. → `UnitVisibilityTests.Not_one_byte`
3. Own gold, return time and camp timers arrive as the team knows them. → `UnitVisibilityTests.Timers_are_what_the_team_saw`
4. Announcements a player should hear arrive once, in order, filtered. → `AnnouncementTests.Heard_once`
5. The worst fight stays under the size and time limits you set from what good games use, and you write them down. → `SnapshotSizeTests.The_worst_fight`
6. The map is fully prepared before the first player joins. → `FullMatchTests.Ready_before_the_first_player`

**Must-hold:** 3

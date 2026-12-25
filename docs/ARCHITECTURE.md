# Architecture

Spec sections 05, 20, 21, 23, 24 and 34 are the source. This page says where things go.

```
Game/                        Unity project (client only)
  Packages/com.relay.core/   Runtime/Sim, Runtime/Content   rules and data, no engine
  Packages/com.relay.protocol/  Runtime/Protocol            wire messages, channel interface
  Packages/com.relay.devnet/    Runtime/DevNet              local-only network, never released
  Packages/com.relay.steam/     Runtime/Steam               a channel over Steam, no file of Valve in it
  Packages/com.relay.client/    Runtime/Client              what a client knows, no engine
                                Runtime/Rooms               talks to the room service, no engine
  Assets/Relay/              scenes, input, camera, HUD, presentation (Unity, needs the PC)
Core/<name>/<name>.csproj    compiles the package sources for the server and tests
Server/Relay.Server          match host, .NET 10
Server/Relay.Rooms           rules of rooms, no clock and no network
Server/Relay.Service         rooms over HTTP, starts the match servers (docs/design/SERVICE.md)
Server/Relay.Steam           Steam identity, and the trial for the PC (docs/design/STEAM.md)
Tools/Relay.Tools            developer commands
Tests/                       one test project per part
```

## Who may use whom

```
Sim  <-  Content
Sim  <-  Protocol  <-  DevNet (debug builds only)
Sim, Protocol  <-  Client  <-  Unity, Tools
Protocol  <-  Client.Rooms  <-  Unity
Protocol  <-  Steam  <-  Steam.Server
Sim, Content, Protocol  <-  Server  <-  Tools
Rooms, Server  <-  Service
```

`Tests/Relay.Architecture.Tests` enforces this and bans floats, clocks, IO and Unity inside Sim.

## How a tick works

`Simulation.Step()` runs section 05's four stages in this fixed order. Each stage is its own set of files,
so stages can be built at the same time. Only the tick-loop ticket connects them.

1. **Intake:** order commands by accepted tick, seat, sequence. Drop stale and repeated ones. Expire statuses.
2. **Orders and movement:** apply orders, move, resolve collisions, release casts.
3. **Hits:** sweep, sort by time of impact, then cast id, then target id. Guard, shields, damage.
4. **Close:** deaths, rewards, victory, event log, snapshot.

## Rules that keep replays identical

- Positions are whole millimetres. Middle steps use `long`. Overflow throws.
- Entities live in arrays ordered by id. Never loop over a hash set or dictionary in Sim.
- State is written to the checksum in a fixed, written-down field order.
- Each system has its own random stream made from the match seed.
- Presentation reads events. It never changes state.

## Adding a developer command

Add a class that implements `ICliCommand` in `Tools/Relay.Tools`. It is found by itself, so two tickets never
fight over a command list.

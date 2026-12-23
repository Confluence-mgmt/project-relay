# 0003: Can a plain .NET server use Steam networking?

**Status:** proposed, 22 December 2026 (T-019). One part is not proven: Steam's own library has not run yet

## The question

Decision 0001 holds only if Steam Networking Sockets loads and authenticates in a plain .NET program on Linux.

## What we know

Marks: **T** tested here with `Tools/SteamProbe`, **S** a source says so, **I** our inference.
Run `Tools/SteamProbe/build-native.sh` once, then `dotnet run --project Tools/SteamProbe`. Starting the built file directly fails
unless `DOTNET_ROOT` points at the .NET folder.
Touches must-hold 4 (no Valve file or key is committed) and 5 (the probe is outside `Relay.slnx` and nothing references it).

| Point | Finding |
|---|---|
| Wrapper on .NET 10 | **T** Steamworks.NET 2024.8.0 (NuGet, SDK 1.60) loads on Linux x64 |
| Steam's native library | **T** Blocked. `GameServer.Init` stops with `DllNotFoundException: Unable to load shared library 'steam_api'`, because we do not have `libsteam_api.so`. **S** Downloading the SDK counts as accepting its agreement [1]. **T** The download link redirects to a sign-in. We stopped there. The Steamworks.NET repo holds a copy of the file [2]. **I** The same agreement covers it, so we did not fetch it |
| `steamclient.so` | **S** A server also needs Valve's Dedicated Server Redistributables [3]. The file `steamclient.so` comes with app 1007, which SteamCMD fetches with an anonymous login [4]. Installing SteamCMD accepts Valve's terms [5]. Not run |
| Same calls, open-source library | **T** GameNetworkingSockets 1.6.1, built from Valve's source: two .NET processes used `CreateListenSocketIP` and `ConnectByIPAddress`. 1,000 reliable (in order) and 1,000 unreliable messages went out and came back intact, in 10 of 10 runs on one machine |
| Encryption | **T** On by default in the open-source library. Our marker text was in 0 packets, and in most packets once encryption was switched off. **S** AES-GCM-256 with Curve25519 [6] |
| Authentication, open source | **T** None. The connection reports itself unauthenticated, and listening is refused when authentication is required. **I** Encrypted but open to someone in the middle. It has no Steam identity or tickets |
| Authentication, Steam's library | **S** Required unless `IP_AllowWithoutAuth` is changed. Steam supplies the certificates [7]. **I** The server must log on first (anonymous should do), and the client should compare its identity with the one from our room service. Not tested |
| Without a partner account | **T** The open-source library. **S** The SDK page offers its agreement to a Steam account that has no partner [1], and Valve's guide uses AppID 480 as its example [3]. **I** So a real test on 480 needs no fee |
| Needs a partner account | **S** Our own AppID and Playtest [8, 9], the server files switched on for our app [3], and a Web API key to check player tickets [10]. That page asks for our app's publisher key in one place and allows either kind of key in another, so plan for the publisher key |
| Licences in this public repo | **S** Steamworks.NET is MIT [2] and GameNetworkingSockets is BSD-3-Clause [6]: allowed with their notices. The SDK may be used to develop our game, and only its `redistributable_bin` files may ship, together with the game [1]. **I** No SDK file goes in this repo |

## Options

| | Keep plain .NET, prove Steam next | Change to a Unity server | Ship on the open-source library |
|---|---|---|---|
| What it is | 0001 stands, with one open check | Undo 0001 | No Steam in the match connection |
| What can go wrong | Steam's library could still fail to load or log on | **I** It needs the same Valve files and agreement, so it removes no blocker | We would have to build and guard our own certificates |
| Cost to build and keep | One small ticket after Michael's step | High | High |

## The choice

**Keep 0001.** Nothing found speaks against it, and the wrapper and socket calls work from .NET. The Steam half stays open
and must pass before any internet build. Until then use the open-source library for tests only, never in a release.
Use **Steamworks.NET 2025.165.0** (commit `ea51b029`) with **SDK 1.65**. NuGet stops at 2024.8.0, so build the wrapper
from source. Do that only after Michael's step 1, or from a checkout that leaves out `com.rlabrecque.steamworks.net/Plugins/` and
`CodeGen/steam/`. Both hold Valve files, and neither may be copied into our repo.

## Michael's steps

1. No fee: sign in at [1], read the SDK agreement, and accept it if you agree. Download SDK 1.65. Say whether cloud runs may use
   the files. A follow-up ticket then moves the probe to 2025.165.0 and tests load, logon and authentication on AppID 480.
2. Later, for the Playtest: join Steamworks. **S** This takes identity, bank and tax details, an NDA, a distribution agreement and $100
   for the main app [8, 11]. **Start early:** a third party checks the tax details. That can take up to 30 days and may need more
   documents, and the details cannot be changed meanwhile [11].
   - **Playtest. S** Free, a child app of the main game, with a simplified store page and build review. With Steam keys, the route
     section 40 prefers, the store page need not be public [9]. Valve gives no review time
     for a Playtest. Its general figure for store page and build reviews is 1 to 5 days [11].
   - **Full game release only. S** 21 days after the fee, and two weeks of a public "coming soon" page [11].

## What would change it

With the real files, Steam's library failing to load, log on or authenticate in .NET on Linux while it works in a Unity server.

## Sources

Read 22 December 2026. [1] [SDK agreement](https://partner.steamgames.com/documentation/sdk_access_agreement) ·
[2] [Steamworks.NET](https://github.com/rlabrecque/Steamworks.NET) ·
[3] [Steamworks API overview](https://partner.steamgames.com/doc/sdk/api) ·
[4] [SteamCMD](https://developer.valvesoftware.com/wiki/SteamCMD) ·
[5] [SteamCMD licence, Debian copy](https://tracker.debian.org/media/packages/s/steamcmd/copyright-020180105-4) ·
[6] [GameNetworkingSockets](https://github.com/ValveSoftware/GameNetworkingSockets/tree/v1.6.1) ·
[7] [ISteamNetworkingSockets](https://partner.steamgames.com/doc/api/ISteamNetworkingSockets) and `steamnetworkingtypes.h` in [6] ·
[8] [Fee](https://partner.steamgames.com/doc/gettingstarted/appfee) ·
[9] [Playtest](https://partner.steamgames.com/doc/features/playtest) ·
[10] [Authentication](https://partner.steamgames.com/doc/features/auth) ·
[11] [Onboarding](https://partner.steamgames.com/doc/gettingstarted/onboarding)

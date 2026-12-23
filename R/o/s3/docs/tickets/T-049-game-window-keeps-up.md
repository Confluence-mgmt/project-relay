## T-049 The game window keeps up

**User:** The duel on Michael's PC has walking Q, hidden enemies, cooldown numbers, and starts and stops cleanly.

**Lane:** serial

**Machine:** pc

**Spec:** 06, 16, 21

**Owns:** `Game/Assets/Relay/**`, `scripts/play-duel.ps1`, `scripts/play-duel.cmd`, `Game/Packages/**/*.meta`

**Stays out of:** Shared packages, server

**Blocked by:** T-029, T-046

**Good to know:** the code is written in the cloud and run on the PC. From the T-015 review: closing the script window with X leaves the game windows open, and the next start then finds the seats taken. The bot gives up after 10 s if the server starts slowly. Keeping the old clock, casts or channel after "play again" fails no test. T-029 changes `SnapshotMessage` and `HeroSnapshot`, and the check in the cloud does not compile the Unity code.

**Done when:**
1. It compiles and all tests pass in Unity with the newest snapshots. A hero out of sight disappears and does not glide when he comes back. → `InterpolationTests.Gone_means_gone`
2. The own cooldowns, shields and charges come from the server and are shown. → `HudTests.Cooldowns_are_server_state`
3. Closing any window, or the script window, leaves nothing running, and the next start always works.
4. Playing again starts everything fresh. → `SessionTests.A_new_match_forgets_the_old_one`
5. The cloud check notices when a shared change breaks the Unity code.

**Must-hold:** 3, 5

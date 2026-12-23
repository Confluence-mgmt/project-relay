## T-114 Keys and settings

**User:** I put every action on the key I am used to, and my settings are still there tomorrow.

**Lane:** parallel

**Machine:** cloud

**Spec:** 04, 16, 24, 25

**Owns:** `Game/Assets/Relay/Runtime/Settings/**`, `Tests/Unity/Relay.Game.CloudTests/Settings/**`

**Stays out of:** `Runtime/Duel/**`, `Runtime/Interface/**`, `Runtime/Shop/**` beyond using them. Reading the keys in the match is one line for T-104 later: list it

**Blocked by:** T-099

**Good to know:** people come from League, Dota, Heroes of the Storm: a choice of ready-made sets of keys, then every action by itself. Attack-move, quick cast with or without a sign of the reach, idle hero hits back, camera, language, sound levels, colours for the colour-blind, size of the interface, shake and flashes down. A broken or newer file never stops the game.

**Done when:**
1. One list of all actions with keys, two keys for one action, clashes named and solved, reset. → `KeySettingsTests`
2. Saved so that a crash in the middle never loses it, old and broken files read safely, unknown entries kept. → `SettingsFileTests`
3. The window in the look of T-099, by mouse and by keys alone, three sizes. → `SettingsWindowTests`
4. Colour-blind sets for blue and red checked by numbers for the three common kinds. → `SettingsColourTests`
5. Pictures at 1920x1080 for the orchestrator before the polish.

**Must-hold:** none

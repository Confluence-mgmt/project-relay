## T-133 Sounds in the game

**User:** My punch sounds the moment I press.

**Lane:** parallel

**Machine:** cloud

**Spec:** 18, 19, RULINGS R104, R125

**Owns:** `Game/Assets/Relay/Runtime/Sound/**`, `Game/Assets/Relay/Resources/Sound/**`, `Tests/Unity/Relay.Game.CloudTests/Sound/**`

**Stays out of:** rules

**Blocked by:** T-089, T-114

**Done when:**
1. Every event of Jinwoo has its sound, my own on my own press. → `SoundTests.On_the_press`
2. Nothing new in memory on a frame, nothing twice in a row. → `SoundTests`
3. Gates, waves, the Smith, shop, victory and defeat. → `docs/sound/HOW.md`

**Must-hold:** none

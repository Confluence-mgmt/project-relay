## T-148 Sounds that warn

**User:** I hear danger before it hits me, and I hear a crit, an item, a wave and a ping for what they are.

**Lane:** parallel

**Machine:** cloud

**Spec:** 18, 35, `docs/MUST-HOLD.md`, RULINGS R104, R125, T-133

**Owns:** `Game/Assets/Relay/Runtime/Sound/**`, `Game/Assets/Relay/Resources/Sound/**`, `Tools/sound/**`, `Tests/Unity/Relay.Game.CloudTests/Sound/**`

**Stays out of:** rules, looks, music, voices, steps and the bed of the map (they come with the real map)

**Blocked by:** T-133

**Good to know:** a warning never tells more than the eyes may see: nothing from fog. Reserve the strongest sign for what can kill (spec 18).

**Done when:**
1. Enemy ultimate aimed at me, a gate that turns on me, low health: each its own sign, before the hit, above the rest of the fight. → `WarningSoundTests`
2. A crit has its own bite. An item's passive has a short sign as soon as T-131 is there. → `WarningSoundTests`
3. A soft horn for the first wave and for rams, a sign for overtime, recall (start, broken off, home), one sound for each ping. → `WarningSoundTests`
4. Nothing from fog, nothing new in memory on a frame. → `WarningSoundTests`

**Must-hold:** 3

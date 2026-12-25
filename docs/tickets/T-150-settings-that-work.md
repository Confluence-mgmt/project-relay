## T-150 Every setting does something

**User:** Every line in the settings changes my game at once, or it is not there.

**Lane:** serial

**Machine:** cloud

**Spec:** 16, 33, 35, RULINGS R129, T-114, T-134

**Owns:** `Tests/Unity/Relay.Game.CloudTests/Settings/WorkingSettingsTests.cs`, and what the settings need in the camera, the pen and the controls

**Stays out of:** rules, the look (T-129, T-147)

**Blocked by:** T-134

**Good to know:** found by T-134's builder: how abilities go off, the whole camera page and its keys, pings, team colours, interface size, shake, flashes, trails and pointer size do nothing yet. Language is hidden until there is a second one.

**Done when:**
1. Each setting changes the running match and is there after a restart, or its line is gone. → `WorkingSettingsTests`
2. Every key that can be chosen does what it says. → `WorkingSettingsTests`

**Must-hold:** none

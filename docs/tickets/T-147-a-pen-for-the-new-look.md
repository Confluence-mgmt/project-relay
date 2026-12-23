## T-147 A pen for the new look

**User:** The interface in the game looks like the pictures Michael saw, and costs no frames.

**Lane:** parallel

**Machine:** cloud

**Spec:** 16, 33, 35, RULINGS R129, R134, `docs/design/SCREEN.md` on branch claude/T-129-screen-look

**Owns:** `Game/Assets/Relay/Runtime/Look/**`, `Tests/Unity/Relay.Game.CloudTests/Look/**`. The parts themselves belong to T-129

**Stays out of:** which picture goes where (T-129), rules, the logic of any window

**Blocked by:** none

**Good to know:** T-129 draws the parts: frames, buttons, signs, portraits, items. Today every window is drawn piece by piece with `HudPen` (IMGUI). This ticket decides with numbers whether that is enough, and builds the way in: one atlas, frames that stretch without smearing their corners, masks for cooldowns, letters with an edge, all scales from 1280x720 to 3440x1440, colour-blind sets. Windows keep their logic and only change their painter.

**Done when:**
1. A decision with numbers: draw calls, time and memory on a frame for the fight picture, with IMGUI and with the alternative. → `docs/design/SCREEN-IN-UNITY.md`
2. The pen draws T-129's parts, 0 bytes on a quiet frame. → `NewPenTests`
3. The bottom console is the first piece in the new look, picture for picture beside T-129's. → `docs/design/SCREEN-IN-UNITY.md`

**Must-hold:** none

## T-149 Trees of Sable, Vex and Mira alive

**User:** All six heroes have two ways to be played, and the choice changes how the hero feels.

**Lane:** serial

**Machine:** cloud

**Spec:** 08, 11 to 15, `docs/design/TREES.md` ("Sable, Vex, Mira"), RULINGS R105, R106, R132, R135, R138

**Owns:** the six specs of Sable, Vex and Mira in `Game/Packages/com.relay.core/Runtime/Sim/Specs/**` and in their own hero folders, with `Tests/Relay.Sim.Tests/Specs/NewHeroSpecTests.cs`

**Stays out of:** Jinwoo, Braum and Kite (T-130), fine tuning, looks

**Blocked by:** T-130, T-136, T-137, T-138

**Good to know:** T-118 has all twelve specs as data, T-130 connects the first six to the match and sets the way. In TREES.md these six were only thought through, before the kits existed: where a kit became something else, the spec follows the idea ("In, hit, gone"), not the old number. Kits are reworked later (R132): make them real and clearly different, no more.

**Done when:**
1. Each of the six changes how a fight goes, not only numbers, in copy, checksum, replay and prediction. → `NewHeroSpecTests`
2. Vex as Executioner kills no healthy hero with one button, with and without items. → `OneButtonTests`
3. Bots choose and play them; 3v3 between 40 and 60 of 100 for each. → `docs/design/TREES.md`

**Must-hold:** 1

## T-014 The Unity project

**User:** Michael opens the project in Unity with no errors.

**Lane:** serial

**Machine:** pc

**Spec:** 20, 34 (project shape, exact versions), 04 (camera), 17 (map x,y becomes Unity x,0,y), RULINGS R1 and R2

**Owns:** `Game/ProjectSettings/**`, `Game/Packages/manifest.json`, `Game/Packages/packages-lock.json`, `Game/Packages/**/*.meta`, `Game/Packages/com.relay.core/Runtime/Sim/csc.rsp`, `Game/Packages/com.relay.core/Runtime/Content/csc.rsp`, `Game/Packages/com.relay.protocol/Runtime/Protocol/csc.rsp`, `Game/Packages/com.relay.devnet/Runtime/DevNet/csc.rsp`, `Game/Packages/com.relay.client/Runtime/Client/csc.rsp`, `Game/Assets/**`, `scripts/package-win.ps1`, `scripts/unity-setup.ps1`

**Stays out of:** The C# files inside Game/Packages

**Blocked by:** none (needs Unity 6000.3.31f1 on the PC)

**Done when:**
1. The project opens in the pinned editor with URP and the new Input System, and no console errors.
2. All five shared assemblies compile in Unity with a `csc.rsp` beside each asmdef that sets `-checked+` and `-nullable:enable`, so an overflow throws in the client as it does on the server. → `SharedCodeTests.Overflow_throws_in_unity`. A play-mode test runs the known values from T-001 and T-002 if they are merged. → `SharedCodeTests.Unity_matches_dotnet`
3. A Boot scene loads a flat Crossroads placeholder with the section 04 camera: 34 by 23.35 m of ground at 16:9, within 0.05 m. → `CameraTests.T23_wide_view`
4. `scripts/package-win.ps1` builds a Windows x64 player from the command line, and it starts.
5. All `.meta` files and exact package versions are committed. No Library folder and no licence file is.

**Must-hold:** 4, 5

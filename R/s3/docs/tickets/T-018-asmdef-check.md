## T-018 Catch missing Unity references in the cloud

**User:** A mistake that only Unity would notice is caught on every pull request, not on Michael's PC.

**Lane:** parallel

**Machine:** cloud

**Spec:** 20, 34 (assembly boundaries), docs/ARCHITECTURE.md

**Owns:** `Tests/Relay.Architecture.Tests/AsmdefTests.cs`

**Stays out of:** `Tests/Relay.Architecture.Tests/BoundaryTests.cs`, everything under Game

**Blocked by:** none

**Done when:**
1. For every `.asmdef` under `Game`, each `using Relay.*` in its files belongs to that assembly or to one it lists. A file belongs to the nearest `.asmdef` above it. → `AsmdefTests.Every_used_assembly_is_listed`
2. Fully written-out names such as `Relay.Sim.Vec2` count too. Words in comments and strings do not. → `AsmdefTests.Full_names_count_and_comments_do_not`
3. The shared packages list exactly what their `.csproj` in `Core` lists, and have engine references off. → `AsmdefTests.Packages_match_their_projects`
4. A planted missing reference is caught, and the message names the assembly, the file and what to add. → `AsmdefTests.A_planted_mistake_is_caught`

**Must-hold:** 5

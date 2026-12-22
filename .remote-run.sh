sed -i 's/ ?? SlideOf(hero, way, earlier.Tick, snapshot.Tick)//' Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs
dotnet test Tests/Relay.Client.Tests --nologo 2>&1 | grep -E "\[FAIL\]|shown|^(Passed|Failed)!" | sort -u

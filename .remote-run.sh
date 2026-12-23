dotnet run -c Release --project Tools/Relay.Tools -- matrix accept
echo ==KNOWN; cat Tools/Relay.Tools/Matrix/known.txt; echo ==PAGE; cat docs/design/MATRIX.md; echo ==STOP
sed -i 's/HeroReleaseGraceMm = 2_000/HeroReleaseGraceMm = 250/' Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs
echo ==OLD; dotnet run -c Release --project Tools/Relay.Tools -- matrix | grep "no verdict\|pairs,"
exit 0

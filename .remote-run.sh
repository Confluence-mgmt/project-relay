run() { dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~ReviewPlay" --logger "console;verbosity=detailed" 2>&1 | grep -E "REV|error CS|Failed"; }
run
sed -i 's/bool isBusy = look.Me.Cast.HasValue;/bool isBusy = me.Cast.HasValue;/' Tools/Relay.Tools/Playtest/Person.cs
sed -i 's/&& !look.Me.Cast.HasValue/\&\& !me.Cast.HasValue/' Tools/Relay.Tools/Playtest/Person.cs
echo KNOWS HIS OWN CAST; dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~D_presses" --logger "console;verbosity=detailed" 2>&1 | grep -E "REV|error CS"

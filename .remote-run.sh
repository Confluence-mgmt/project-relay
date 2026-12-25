dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v quiet 2>&1 | grep error | sort -u | cut -c1-250
dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --filter "FullyQualifiedName~DressedConsole|FullyQualifiedName~NewPen" --logger "console;verbosity=normal" > o.txt 2>&1; grep -vE "NUnit.Framework.Internal|at System|^  Passed" o.txt | tail -110 | cut -c1-400

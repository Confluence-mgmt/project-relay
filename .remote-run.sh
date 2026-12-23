dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v quiet -p:Optimize=true 2>&1 | grep error | sort -u
dotnet test Tests/Unity/Relay.Game.CloudTests --no-build > o.txt 2>&1; grep -vE "NUnit.Framework.Internal|at System" o.txt | tail -60

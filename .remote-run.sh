run() { mkdir -p $1/x; cat > $1/x/x.csproj <<X
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><ProjectReference Include="../Tools/Relay.Tools/Relay.Tools.csproj" /></ItemGroup></Project>
X
echo 'foreach (var s in new ulong[]{1,1000,2000}) Relay.Tools.DuelReport.Print(System.Console.Out, Relay.Tools.DuelReport.Play(s==1?10:60, s, true));' > $1/x/p.cs
(cd $1/x && dotnet run 2>&1 | grep -v "^$" | tail -12); }
git fetch -q --depth 1 origin main && git worktree add -q /tmp/main FETCH_HEAD
echo "== main"; run /tmp/main & run "$PWD" > /tmp/mine; wait; echo "== mine"; cat /tmp/mine

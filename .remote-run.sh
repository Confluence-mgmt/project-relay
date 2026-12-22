export PATH=$HOME/.dotnet:/opt/dotnet:$PATH
sed -i 's/new RandomStream(44, "visibility")/new RandomStream(ulong.Parse(Environment.GetEnvironmentVariable("SD") ?? "44"), "visibility")/' Tests/Relay.Server.Tests/VisibilityTests.cs
sed -i 's/Seed = 20, StartPlayers = 4, PracticeKit = true }, 20,/Seed = ulong.Parse(Environment.GetEnvironmentVariable("SD") ?? "20"), StartPlayers = 4, PracticeKit = true }, ulong.Parse(Environment.GetEnvironmentVariable("SD") ?? "20"),/' Tests/Relay.Tools.Tests/ReplayPage/ReplayPageTests.cs
sed -i 's/duels: 30, seed: 1000,/duels: int.Parse(Environment.GetEnvironmentVariable("ND") ?? "30"), seed: ulong.Parse(Environment.GetEnvironmentVariable("SD") ?? "1000"),/' Tests/Relay.Tools.Tests/Duel/DuelReportTests.cs
dotnet build Tests/Relay.Tools.Tests --nologo -v q | tail -3; dotnet build Tests/Relay.Server.Tests --nologo -v q | tail -3
t(){ dotnet test Tests/$1 --no-build --nologo --filter "$2" 2>&1 | grep -E 'Passed!|Failed!|Assert|Expected|Actual|140 ms|Value|Not in|\(pos' | cut -c1-170 | head -${3:-4} | tr '\n' '|'; echo; }
for s in 1 31 61 91 121 500 1000 1030 2000 3000 4000 5000; do echo -n "duel30 $s: "; SD=$s t Relay.Tools.Tests Three_delays 5; done
for s in 1 11 21 31 1000 1010; do echo -n "duel10 $s: "; ND=10 SD=$s t Relay.Tools.Tests Three_delays 5; done
for s in 15 16 17 18 19 20 21 22 23 24 25 26 27 28; do echo -n "page $s: "; SD=$s t Relay.Tools.Tests Shows_abilities; done
for s in 36 37 38 39 40 41 42 43 44 45 46 47 48; do echo -n "vis $s: "; SD=$s t Relay.Server.Tests Hidden_heroes_are_not_sent; done

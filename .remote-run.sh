export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
cat > /tmp/d.py <<'P'
f="Tests/Unity/Relay.Game.CloudTests/Lobby/RealServiceTests.cs"
s=open(f).read()
s=s.replace('watch.Elapsed.TotalSeconds, 60, $"','watch.Elapsed.TotalSeconds, 20, $"PRESSES {string.Join(" ; ", Told)} NOW {rig.Window.Rooms.Status} {rig.Window.Rooms.Room?.Phase} {rig.Window.Rooms.Room?.Revision} {rig.Window.Trouble.What} END ')
s=s.replace('        private sealed class Believer','        public static System.Collections.Generic.List<string> Told = new();\n        private sealed class Believer',1)
open(f,'w').write(s)
f="Game/Assets/Relay/Runtime/Lobby/LobbyWindow.cs"
s=open(f).read()
s=s.replace("            IRoomPress done = press;","            IRoomPress done = press;\n            Told?.Add($\"{pressed} {done.Outcome} {done.Problem} at {Rooms.Room?.Phase} {Rooms.Room?.Revision}\");")
s=s.replace("            armed = LobbyButton.None;\n            Trouble = default;\n","            armed = LobbyButton.None;\n            Trouble = default;\n            Told?.Add($\"press {spot.Button} at {Rooms.Room?.Phase} {Rooms.Room?.Revision}\");\n")
s=s.replace("        private bool isPractice;","        public static List<string> Told;\n        private bool isPractice;",1)
open(f,'w').write(s)
f="Tests/Unity/Relay.Game.CloudTests/Lobby/RealServiceTests.cs"
s=open(f).read()
s=s.replace("            var log = new ConcurrentQueue<string>();","            var log = new ConcurrentQueue<string>(); LobbyWindow.Told = Told;",1)
open(f,'w').write(s)
P
python3 /tmp/d.py
cd Tests/Unity/Relay.Game.CloudTests
dotnet build -v q --nologo 2>&1 | grep -E " error " | sort -u | head -20
timeout -k 5 600 dotnet test --no-build --nologo --filter "FullyQualifiedName~RealService" 2>&1 | grep -E "PRESSES|Failed|Passed" | cut -c1-3000
exit 0

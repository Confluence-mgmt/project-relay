#!/usr/bin/env bash
f=Tests/Unity/Relay.Game.CloudTests/ScreenLookTests.cs
python3 - <<'P'
f='Tests/Unity/Relay.Game.CloudTests/ScreenLookTests.cs'; s=open(f).read()
s=s.replace('''        [Test]
        public void Everything_is_there_once''','''        [Test]
        public void Count_of_draws()
        {
            Join(FakeServer.Units()); server.Show(100, FakeServer.Six(FakeServer.Hero(Me, 0, 0))); Engine.Frame();
            string line = $"COUNT quiet {Engine.Writing.Count} letters {Engine.Writing.Count(w => w.Text != null)}";
            CloseGame(); OpenGame(); Fill(false); line += $" | full {Engine.Writing.Count} letters {Engine.Writing.Count(w => w.Text != null)}";
            System.IO.File.WriteAllText("/tmp/count.txt", line);
        }

        [Test]
        public void Everything_is_there_once''',1); open(f,'w').write(s)
P
dotnet test Tests/Unity/Relay.Game.CloudTests --nologo -v q --filter "FullyQualifiedName~Count_of_draws" 2>&1 | tail -15; cat /tmp/count.txt

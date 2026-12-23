p='Tests/Unity/Relay.Game.CloudTests/ResultScreenTests.cs'
s=open(p).read()
s=s.replace('''            Measure(true);
            long without =''','''            {
                var line = new long[2_400];
                for (int f = 0; f < line.Length; f++)
                {
                    Keyboard.current.tabKey.isPressed = f / 40 % 2 == 0;
                    long b = GC.GetAllocatedBytesForCurrentThread();
                    Engine.Frame();
                    line[f] = GC.GetAllocatedBytesForCurrentThread() - b;
                }
                var text = new System.Text.StringBuilder();
                for (int f = 0; f < line.Length; f++) if (f == 0 || line[f] != line[f - 1]) text.Append($" {f}{(f / 40 % 2 == 0 ? "T" : "-")}:{line[f]}");
                TestContext.Progress.WriteLine("PROBE" + text);
            }
            Measure(true);
            long without =''',1)
open(p,'w').write(s)

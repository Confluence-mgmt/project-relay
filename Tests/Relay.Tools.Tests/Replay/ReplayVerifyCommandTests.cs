using Relay.Sim;

namespace Relay.Tools.Tests
{
    public sealed class ReplayVerifyCommandTests : IDisposable
    {
        private readonly string _folder = Directory.CreateTempSubdirectory("relay-replay-").FullName;

        public void Dispose() => Directory.Delete(_folder, recursive: true);

        private static MatchReplay Record(int aim, string? rules = null)
        {
            var recorder = new ReplayRecorder(new Simulation(5, Enumerable.Repeat(HeroDef.Jinwoo, 6).ToArray()), rules ?? RulesVersion.Current);
            for (int tick = 0; tick < 100; tick++)
            {
                recorder.Step(tick == 40
                    ? new[] { new StampedCommand(40, new Command(0, 1, 0, Verb.Move, 0, aim, 0)) }
                    : Array.Empty<StampedCommand>());
            }
            return recorder.ToReplay();
        }

        private string Save(string name, byte[] file)
        {
            var path = Path.Combine(_folder, name);
            File.WriteAllBytes(path, file);
            return path;
        }

        private static (int Code, string Text) Run(params string[] args)
        {
            var text = new StringWriter();
            return (new ReplayVerifyCommand(text).Run(args), text.ToString());
        }

        [Fact]
        public void Exit_codes()
        {
            var good = Record(100);
            var tampered = new MatchReplay(good.RulesVersion, good.Seed, good.HeroDefs, good.FinalTick, Record(200).Commands, good.Checksums);
            var a = Save("good", good.ToBytes());
            var b = Save("tampered", tampered.ToBytes());
            var old = Save("old", Record(100, "relay-0.1").ToBytes());
            var future = good.ToBytes();
            future[4]++;

            Assert.Equal(0, Run(a).Code);
            var bad = Run(b);
            Assert.Equal(1, bad.Code);
            Assert.Contains("tick 60", bad.Text);
            var incompatible = Run(old);
            Assert.Equal(2, incompatible.Code);
            Assert.Contains("incompatible", incompatible.Text, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(2, Run(Save("future", future)).Code);
            Assert.Equal(2, Run(Save("noise", new byte[] { 1, 2, 3 })).Code);
            Assert.Equal(2, Run(Save("empty", Array.Empty<byte>())).Code);
            Assert.Equal(2, Run(Path.Combine(_folder, "missing")).Code);
            Assert.Equal(2, Run(_folder).Code);
            Assert.Equal(2, Run("").Code);
            Assert.Equal(2, Run().Code);
            Assert.Equal(2, Run(a, b, old).Code);

            // The same through the front door.
            Assert.Equal(0, Relay.Tools.Program.Main(new[] { "replay-verify", a }));
        }

        [Fact]
        public void A_second_file_gives_the_tick_and_the_field()
        {
            var a = Save("a", Record(100).ToBytes());
            var b = Save("b", Record(200).ToBytes());

            // Both are fine on their own, but they are not the same match.
            var (code, text) = Run(a, b);
            Assert.Equal(1, code);
            Assert.Contains("tick 40", text);
            Assert.Contains("Heroes[0].MoveGoal.X", text);

            Assert.Equal(0, Run(a, a).Code);
            Assert.Equal(2, Run(a, Save("old", Record(100, "relay-0.1").ToBytes())).Code);
        }

        [Fact]
        public void An_unknown_map_is_refused()
        {
            var good = Record(100);
            MatchReplay On(string map) => new(good.RulesVersion, good.Seed, good.HeroDefs, good.FinalTick, good.Commands, good.Checksums, map);
            var (code, text) = Run(Save("atlantis", On("atlantis").ToBytes()));
            Assert.Equal(2, code);
            Assert.Contains("Incompatible", text);
            Assert.Contains("atlantis", text);

            // The name decides what it is played on: this one was recorded without walls, and with them its hero walks another way.
            Assert.Equal(1, Run(Save("crossroads", On("crossroads").ToBytes())).Code);
        }

        [Fact]
        public void A_file_over_the_limit_is_not_loaded()
        {
            var path = Path.Combine(_folder, "huge");
            using (var file = File.Create(path)) file.SetLength(MatchReplay.MaxFileBytes + 1L);
            Assert.Equal(2, Run(path).Code);
        }
    }
}

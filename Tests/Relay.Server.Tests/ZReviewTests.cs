using Relay.Protocol;
using Relay.Sim;
namespace Relay.Server.Tests
{
    public class ZReviewTests
    {
        static string Line(ScoreEntry e) => $"{e.Takedowns}/{e.Deaths}/{e.Assists} {(e.LastHits is int h ? $"{h}" : "-")}{(e.Final is FinalScore f ? $" {f.Damage}" : "")}";
        static string All(ScoresMessage t) => string.Join(" | ", t.Seats.Select(Line));
        static ScoresMessage[] Tables(RawClient c) => c.Received.OfType<ScoresMessage>().ToArray();

        [Fact]
        public void Shared_camp()
        {
            var units = new ScriptedUnits { EachTick = (w, t) => {
                if (w.Tick < 50 || w.Tick > 60) return;
                int c = 0; Vec2 p = w.Camps[c].Place;
                if (!w.Camps[c].State.IsHere) return;
                w.Heroes[0].Position = p + new Vec2(1500, 0); w.Heroes[3].Position = p + new Vec2(-1500, 0);
                if (w.Tick == 55) { ScriptedUnits.Hit(w, t, 1, w.Camps[c].Id, 50_000); ScriptedUnits.Hit(w, t, 4, w.Camps[c].Id, 50_000); }
            } };
            var rig = ScriptedUnits.Rig(units, players: 2, economy: new EconomyStage());
            var a = rig.Seated(0, true); var b = rig.Seated(3, true);
            while (rig.Host.World.Tick < 80) rig.Run(5);
            string gold = string.Join(",", Enumerable.Range(0, 6).Select(rig.Host.World.EconomyMemory.GoldOf));
            Assert.Fail($"INFO camp here {rig.Host.World.Camps[0].State.IsHere} gold {gold}\nblue {All(Tables(a)[^1])}\nred {All(Tables(b)[^1])}");
        }

        [Fact]
        public void Two_on_one_tick_and_back_again()
        {
            var units = new ScriptedUnits { EachTick = (w, t) => {
                if (w.Tick == 60) { ScriptedUnits.Hit(w, t, 2, 4, 10); ScriptedUnits.Hit(w, t, 2, 5, 10); ScriptedUnits.Hit(w, t, 5, 1, 10); }
                if (w.Tick == 80) { ScriptedUnits.Hit(w, t, 1, 4, 5000); ScriptedUnits.Hit(w, t, 1, 5, 5000); ScriptedUnits.Hit(w, t, 4, 1, 5000); }
                if (w.Tick == 200) { ScriptedUnits.Hit(w, t, 2, 6, 5000); }
            }, AtTheEnd = (w, t) => { if (w.Tick == 300) { w.Status = MatchStatus.Draw; } } };
            var rig = ScriptedUnits.Rig(units, players: 2, economy: new EconomyStage());
            var a = rig.Seated(0, true); var b = rig.Seated(3, true);
            while (rig.Host.World.Tick < 150) rig.Run(5);
            Assert.Equal("2/1/0 0 | 0/0/2 0 | 0/0/0 0 | 1/1/0 - | 0/1/1 - | 0/0/0 -", All(Tables(a)[^1]));
            Assert.Equal((2, 2), (Tables(a).Length, Tables(b).Length));
            a.Channel.Close();
            while (rig.Host.World.Tick < 250) rig.Run(5);
            var back = rig.Seated(0, true);
            rig.Run(100);
            Assert.Equal("2/1/0 0 | 1/0/2 0 | 0/0/0 0 | 1/1/0 - | 0/1/1 - | 0/1/0 -", All(Tables(back).Single()));
            int seat = back.Received.FindIndex(m => m is SeatMessage), table = back.Received.FindIndex(m => m is ScoresMessage);
            Assert.True(seat >= 0 && seat < table);
            while (rig.Host.State != HostState.Done) rig.Run(5);
            Assert.True(Tables(back)[^1].IsFinal);
            Assert.Equal(MatchOutcome.Draw, back.Finish!.Outcome);
        }

        [Fact]
        public void Noise_never_throws()
        {
            var random = new Random(5); var buffer = new byte[MessageCodec.MaxMessageBytes];
            var full = new ScoresMessage(Enumerable.Repeat(new ScoreEntry(65535, 65535, 65535, 65535, new FinalScore(1, int.MaxValue, int.MaxValue)), 6).ToArray(), true);
            Assert.Equal(MessageRefusal.None, MessageCodec.Encode(full, buffer, out int n));
            int ok = 0;
            for (int i = 0; i < 300_000; i++)
            {
                var b = buffer.AsSpan(0, n).ToArray();
                for (int k = random.Next(1, 5); k > 0; k--) b[random.Next(4, n)] = (byte)random.Next(256);
                if (random.Next(4) == 0) b = b[..random.Next(0, n)];
                if (MessageCodec.Decode(b, MessageSender.Server, out var m) == MessageRefusal.None) { ok++; Assert.IsType<ScoresMessage>(m); }
            }
            Assert.True(ok > 0 && n < 200, $"{ok} {n}");
        }
    }
}

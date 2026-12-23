using System.Text;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
using Xunit.Abstractions;
namespace Relay.Client.Tests
{
    public class ReviewLine
    {
        private readonly ITestOutputHelper _o; public ReviewLine(ITestOutputHelper o) => _o = o;
        private static byte[] Enc(Message m) { var b = new byte[MessageCodec.MaxMessageBytes]; Assert.Equal(MessageRefusal.None, MessageCodec.Encode(m, b, out int n)); return b.AsSpan(0, n).ToArray(); }

        [Fact]
        public void Fuzz()
        {
            var r = new Random(5); int ok = 0, no = 0, odd = 0; var buffer = new byte[MessageCodec.MaxMessageBytes];
            LineUp L(Random q) => new(Enumerable.Range(0, 6).Select(i => q.Next(2) == 0 ? new SeatEntry((HeroKind)q.Next(5), SeatHolder.Player, new[] { "Jo", "진우 Jo", new string('진', 16), "x" }[q.Next(4)]) : new SeatEntry((HeroKind)q.Next(256), (SeatHolder)(q.Next(2) * 2))).ToArray(), q.Next(2) == 0);
            for (int i = 0; i < 1_500_000; i++)
            {
                Message m = r.Next(3) switch { 0 => new JoinMessage(1, 2, 7, new byte[r.Next(20)], new[] { "Jo", "진우 Jo", "", new string('진', 16) }[r.Next(4)]), 1 => new SeatMessage(r.Next(6), L(r)), _ => new LineUpMessage(L(r)) };
                var p = Enc(m); var sender = m is JoinMessage ? MessageSender.Client : MessageSender.Server;
                if (r.Next(10) == 0) { Array.Resize(ref p, Math.Max(4, p.Length + r.Next(20) - 10)); int body = p.Length - 4; p[2] = (byte)(body & 0xFF); p[3] = (byte)(body >> 8); }
                for (int k = r.Next(4); k > 0; k--) p[4 + r.Next(Math.Max(1, p.Length - 4)) is int at && at < p.Length ? at : p.Length - 1] = r.Next(3) == 0 ? (byte)(0xC0 + r.Next(64)) : (byte)r.Next(256);
                if (MessageCodec.Decode(p, sender, out var got) != MessageRefusal.None) { no++; continue; }
                ok++; Assert.Equal(MessageRefusal.None, MessageCodec.Encode(got!, buffer, out int n)); Assert.True(buffer.AsSpan(0, n).SequenceEqual(p), Convert.ToHexString(p));
                foreach (string name in got switch { JoinMessage j => new[] { j.Name }, SeatMessage s => s.LineUp.Seats.Select(e => e.Name).ToArray(), LineUpMessage l => l.LineUp.Seats.Select(e => e.Name).ToArray(), _ => Array.Empty<string>() })
                    if (name.Length > 16 || name.Any(c => c is '<' or '>' or '\n' or '\r' or '\u202E' || char.IsControl(c) || char.IsSurrogate(c))) odd++;
            }
            _o.WriteLine($"REPORT fuzz ok {ok} refused {no} odd {odd}"); Assert.Equal(0, odd);
        }

        [Fact]
        public void Letters_that_do_not_show_or_pile_up()
        {
            var kinds = new Dictionary<string, List<string>>();
            for (int c = 0x21; c < 0xFFFF; c++)
            {
                if (PlayerName.Clean($"a{(char)c}b").Length != 3) continue;
                var cat = char.GetUnicodeCategory((char)c); 
                string? why = cat is System.Globalization.UnicodeCategory.NonSpacingMark or System.Globalization.UnicodeCategory.EnclosingMark ? "piles up" : cat == System.Globalization.UnicodeCategory.Format ? "format" : c is 0x115F or 0x1160 or 0x3164 or 0xFFA0 or 0x2800 ? "blank letter" : cat is System.Globalization.UnicodeCategory.SpaceSeparator or System.Globalization.UnicodeCategory.LineSeparator or System.Globalization.UnicodeCategory.OtherNotAssigned ? cat.ToString() : null;
                if (why == null) continue; if (!kinds.TryGetValue(why, out var l)) kinds[why] = l = new(); l.Add($"{c:X4}");
            }
            foreach (var k in kinds) _o.WriteLine($"REPORT allowed {k.Key}: {k.Value.Count}, such as {string.Join(' ', k.Value.Take(14))}");
            _o.WriteLine($"REPORT blank name fine: {PlayerName.IsFine("\u3164")} {PlayerName.IsFine("\u2800\u2800")} arabic mark {PlayerName.IsFine("a\u061Cb")} pile {PlayerName.IsFine("a" + new string('\u20DD', 15))} thai {PlayerName.IsFine("ก" + new string('\u0E49', 15))}");
        }

        [Fact]
        public void Names_stay_out_and_the_leavers_bot_is_predicted()
        {
            const string secret = "Zebrafink", other = "Quokkamaus";
            var log = new List<string>(); var rand = new Random(3);
            var host = new MatchHost(new MatchSettings { MatchId = 7, StartPlayers = 2, Map = MatchMaps.FullCrossroads, Heroes = HeroPicks.Of("kite,braum,jinwoo,braum,kite,braum"), Bots = BotSkill.Regular }, log.Add);
            var clients = new List<MatchClient>(); long now = 0;
            MatchClient Join(int seat, string name) { var (n, f) = MemoryChannel.CreatePair(new LinkConditions(30, 10, 50, 50), (ulong)clients.Count + 9); host.Add(f); var c = new MatchClient(n, 7, seat, new OwnHeroRules(Enumerable.Repeat(JinwooKit.Hero, 6).ToArray(), host.Map!.Map, true), name); clients.Add(c); return c; }
            void Run(int ms) { for (long e = now + ms; now < e;) { now += 5; foreach (var c in clients) c.Update(now); host.Advance(now); } }
            var a = Join(0, secret); var b = Join(4, other); Run(3_000);
            Assert.Equal((ClientStatus.Playing, ClientStatus.Playing), (a.Status, b.Status));
            for (int k = 0; k < 6; k++)
            {
                a.Move(a.Own!.Position + new Vec2(rand.Next(20_000), rand.Next(8_000) - 4_000)); Run(1_500);
                b.Close(); Run(k % 2 == 0 ? 7_000 : 1_000); b = Join(4, other + k); Run(1_500);
                Assert.Equal(ClientStatus.Playing, b.Status); Assert.Equal(host.World.Heroes.Select(h => h.Def), b.Heroes); Assert.Equal((0, 0), (b.Own!.Faults, a.Own!.Faults));
                Assert.Equal(other + k, a.State.LineUp!.Seats[4].Name); Assert.True(a.State.LineUp.IsSame(b.State.LineUp!));
            }
            var bad = Join(4, secret); Run(1_000); Assert.Equal(JoinRefusal.SeatTaken, bad.State.JoinRefusal); Assert.Null(bad.State.LineUp);
            byte[] replay = host.ToReplay().ToBytes(); string all = string.Join("\n", log);
            foreach (string s in new[] { secret, other }) { Assert.DoesNotContain(s, all); foreach (var enc in new[] { Encoding.UTF8, Encoding.Unicode }) Assert.Equal(-1, replay.AsSpan().IndexOf(enc.GetBytes(s))); }
            var verdict = ReplayVerifier.Verify(host.ToReplay(), RulesVersion.Current, MatchMaps.FullCrossroads); Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
            _o.WriteLine($"REPORT names: tick {host.World.Tick}, snaps {a.Own!.Snaps}, corrections {a.Own.Corrections}; log\n{string.Join("\n", log.Take(12))}");
        }
    }
}

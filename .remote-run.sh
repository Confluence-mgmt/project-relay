cat > Tests/Relay.Client.Tests/ZzLine.cs <<'XEND'
using System.Reflection;
using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;
namespace Relay.Client.Tests
{
    public class ZzLine
    {
        private readonly ITestOutputHelper _o;
        public ZzLine(ITestOutputHelper o) => _o = o;
        private sealed class NoField : ILaneStage, ICampStage, IEconomyStage, IEndingStage
        {
            public void SpawnWaves(WorldState world, TickData tick) { }
            public void Act(WorldState world, TickData tick) { }
            public void AfterHits(WorldState world, TickData tick) { }
            public void ReturnHeroes(WorldState world, TickData tick) { }
            public void RunFountains(WorldState world, TickData tick) { }
            public void Settle(WorldState world, TickData tick) { }
            public void Judge(WorldState world, TickData tick) { }
        }
        private record Row(int Rtt, int Jit, int Loss, int Frame, string How, int SpikeMs = 0);
        private static (double on, double early, double late, double hand, double there, double serverWait, double worstRun) Play(Row r, int seed, int warm, int orders, int pauseMin, int pauseSpan, List<int[]> all)
        {
            var rnd = new Random(seed);
            var heroes = Enumerable.Repeat(JinwooKit.Practice, 6).ToArray();
            var world = new WorldState(1, heroes);
            var idle = new NoField();
            var sim = new Simulation(world, StageSetOf(idle), null);
            var ch = new FakeChannel();
            var c = new MatchClient(ch, 7, 0, new OwnHeroRules(heroes, null));
            var smallF = typeof(OwnHero).GetField("_world", BindingFlags.NonPublic | BindingFlags.Instance)!;
            int rtt = r.Rtt;
            int Jit() => (r.Jit == 0 ? 0 : rnd.Next(r.Jit + 1)) + (r.SpikeMs > 0 && rnd.Next(100) < 3 ? r.SpikeMs : 0);
            var down = new List<(long At, Message M)>(); var up = new List<(long At, CommandMessage M)>();
            long phase = rnd.Next(1000), now = 0; int ticks = 0, read = 0, seq = 0, frame = r.Frame; long nextFrame = 0, nextClick = 1000 + rnd.Next(100);
            bool joined = false;
            var byseq = new Dictionary<int, int[]>(); // tick here, click ms, shown ms, tick there, ms there
            long hangUntil = 0; int given = 0;
            long tick0 = rnd.Next(34) - 40;
            while (given < warm + orders || now < nextClick)
            {
                now++;
                while ((now - tick0) * 30 / 1000 > ticks && now > tick0)
                {
                    ticks++;
                    var arr = new List<StampedCommand>();
                    foreach (var (at, m) in up.Where(u => u.At <= now).OrderBy(u => u.At).ToList())
                        foreach (var k in m.Commands)
                        {
                            arr.Add(new StampedCommand(world.Tick, new Command(0, k.Sequence, k.ClientTick, k.Verb, k.TargetId, k.AimXMm, k.AimYMm)));
                            if (byseq.TryGetValue(k.Sequence, out var e) && e[3] == 0) { e[3] = world.Tick; e[4] = (int)now; }
                        }
                    up.RemoveAll(u => u.At <= now);
                    arr = arr.GroupBy(a => a.Command.Sequence).Select(g => g.First()).OrderBy(a => a.Command.Sequence).ToList();
                    sim.Step(arr);
                    if (world.Tick % 2 == 0 && rnd.Next(100) >= r.Loss)
                        down.Add((now + rtt / 2 + Jit(), new SnapshotMessage(world.Tick, world.Seats[0].LastSequence, world.Heroes.Select(h => HeroSnapshot.From(h, 0, 0)).ToArray(), OwnSnapshot.From(world.Heroes[0], 0, 0))));
                }
                if (r.How == "better" && now == 20000) rtt = r.Rtt / 3;
                if (r.How == "worse" && now == 20000) rtt = r.Rtt * 3;
                if (r.How == "drift" && now % 1000 == 0) rtt = r.Rtt + (int)(r.Rtt * 0.5 * Math.Sin(now / 15000.0));
                if (r.How == "hitch" && now % 3000 == 0) hangUntil = now + 250;
                if (now < hangUntil || now < nextFrame) continue;
                nextFrame = now + frame + (r.How == "wobble" ? rnd.Next(-frame / 2, frame / 2 + 1) : 0);
                foreach (var d in down.Where(d => d.At <= now).OrderBy(d => d.At).ToList()) ch.FromServer(d.M);
                down.RemoveAll(d => d.At <= now);
                if (c.Status == ClientStatus.Playing && now >= nextClick)
                {
                    int t = ((WorldState)smallF.GetValue(c.Own)!).Tick;
                    // as Unity: Update first, the click is read in the frame. The click itself is somewhere in the frame.
                    if (c.Stop()) { byseq[++seq] = new[] { t, (int)nextClick, 0, 0, 0, given >= warm ? 1 : 0, (int)now }; given++; }
                    nextClick = now + pauseMin + rnd.Next(pauseSpan);
                }
                c.Update(phase + now);
                int st = ((WorldState)smallF.GetValue(c.Own)!).Tick;
                foreach (var e in byseq.Values) if (e[2] == 0 && st > e[0]) e[2] = (int)now;
                for (; read < ch.Sent.Count; read++)
                {
                    var m = FakeChannel.Read(ch.Sent[read].Bytes);
                    if (m is CommandMessage cm && rnd.Next(100) >= r.Loss) up.Add((now + rtt / 2 + Jit(), cm));
                    if (m is JoinMessage && !joined)
                    {
                        joined = true; long arrive = now + rtt / 2 + Jit(); long tk = arrive; while ((tk - tick0) * 30 / 1000 == (tk - 1 - tick0) * 30 / 1000) tk++;
                        down.Add((tk + rtt / 2 + Jit(), new SeatMessage(0)));
                    }
                }
            }
            foreach (var e in byseq.Values.Where(e => e[5] == 1 && e[3] > 0 && e[2] > 0)) all.Add(e);
            return default;
        }
        private static StageSet StageSetOf(NoField i) => new StageSet { Lanes = i, Camps = i, Economy = i, Ending = i };
        private void Table(string title, Row[] rows, int games, int warm, int orders, int pmin, int pspan)
        {
            foreach (var r in rows)
            {
                var all = new List<int[]>();
                for (int s = 0; s < games; s++) Play(r, s * 7919 + 13, warm, orders, pmin, pspan, all);
                double P(Func<int[], bool> f) => 100.0 * all.Count(f) / all.Count;
                System.IO.File.AppendAllText(Environment.GetEnvironmentVariable("ZZOUT")!, $"{title,-8} rtt {r.Rtt,3} jit {r.Jit,2} loss {r.Loss} spike {r.SpikeMs,3} frame {r.Frame,2} {r.How,-7} n {all.Count,5} on {P(e => e[0] == e[3]),5:0.0} srvEarly {P(e => e[3] < e[0]),5:0.0} srvLate {P(e => e[3] > e[0]),5:0.0} by2+ {P(e => Math.Abs(e[3] - e[0]) > 1),5:0.0} | click->shown {all.Average(e => e[2] - e[1]),5:0.0} click->server {all.Average(e => e[4] - e[1]),6:0.0} ms\n");
            }
        }
        [Fact]
        public void Tables()
        {
            Table("first", (from f in new[] { 5, 16, 33 } from r in new[] { 30, 80, 140 } select new Row(r, 0, 0, f, "steady")).ToArray(), 300, 0, 1, 300, 200);
            Table("steady", (from f in new[] { 5, 16, 33 } select new Row(60, 0, 0, f, "steady")).ToArray(), 20, 10, 60, 100, 400);
            Table("jitter", (from r in new[] { 30, 80 } from j in new[] { 5, 10, 20, 25, 30, 40, 60 } select new Row(r, j, 1, 16, "jitter")).ToArray(), 40, 10, 60, 100, 400);
            Table("spikes", new[] { new Row(60, 4, 0, 16, "spikes", 80), new Row(60, 4, 5, 16, "spikes", 80) }, 20, 10, 60, 100, 400);
            Table("other", (from h in new[] { "hitch", "drift", "better", "worse" } select new Row(60, 3, 0, 16, h)).ToArray(), 20, 10, 300, 100, 400);
            Table("fewclick", (from h in new[] { "better", "worse", "steady" } select new Row(60, 3, 0, 7, h)).ToArray(), 20, 10, 30, 800, 1600);
        }
    }
}

XEND
K=Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs

cat > /tmp/v.py <<'Q'
import sys
v,h=sys.argv[1:]; f=sys.argv[0] and 'Game/Packages/com.relay.client/Runtime/Client/LeadClock.cs'; s=open(f).read()
s=s.replace('UnevenTicks = 0.75','UnevenTicks = '+v)
a="            while (Answered() is var (least, most) && least > most + UnevenTicks) _orders.Dequeue();\n"
assert a in s
if h=='h': s=s.replace(a,"            if (!(Answered() is var (least, most) && least > most + UnevenTicks)) return;\n            while (Answered() is var (from1, to1) && from1 > to1) _orders.Dequeue();\n")
open(f,'w').write(s)
Q
for c in "0.5 s" "0.5 h" "0.75 h" "1.0 h"; do git checkout -q $K; python3 /tmp/v.py $c
export ZZOUT=/tmp/zz; rm -f $ZZOUT; echo "== $c"; dotnet test Tests/Relay.Client.Tests --filter "FullyQualifiedName~ZzLine|FullyQualifiedName~On_time_" 2>&1 | grep -E "error|Failed!|FAIL|of [0-9]+$" | sort -u | head -12; grep -v "first\|steady" $ZZOUT | cut -c1-175 | sed 's/spike *[0-9]* //;s/click->shown.*//'; done

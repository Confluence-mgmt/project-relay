#define NEWGLIDE
using System.Reflection;
using Relay.Content;
using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;
namespace Relay.Client.Tests
{
    public class ReviewGlide
    {
        private readonly ITestOutputHelper _o; public ReviewGlide(ITestOutputHelper o) => _o = o;
        // Everything a server can do to a player, with frames of 5 to 260 ms. The same on both versions of the client.
        private static (string Log, SmallServer Server) Play(ulong seed, int ping, Action<SmallServer>? look, bool hang)
        {
            var r = new RandomStream(seed, "review"); var log = new System.Text.StringBuilder();
            var s = new SmallServer(ping, map: MatchMaps.FullCrossroads.Map, setUp: w => { w.Heroes[0].Position = new Vec2(-30_000, 0); w.Heroes[3].Position = new Vec2(-26_000, 0); });
            s.Run(1_000);
            for (int i = 0; i < 260; i++)
            {
                switch (r.Next(12))
                {
                    case 0: case 1: s.Client.Move(s.Me.Position + new Vec2(r.Next(12_000) - 6_000, r.Next(8_000) - 4_000)); break;
                    case 2: s.Client.Cast(AbilitySlot.Q + r.Next(4), new Vec2(r.Next(2_000) - 1_000, r.Next(2_000) - 1_000)); break;
                    case 3: s.Client.Cast(AbilitySlot.E, new Vec2(r.Next(2_000) - 1_000, r.Next(2_000) - 1_000)); break;
                    case 4: s.Client.Attack(4); break;
                    case 5: s.Me.Position += Direction.From(new Vec2(r.Next(2_001) - 1_000, r.Next(2_001) - 1_001)).Offset(r.Next(3) == 0 ? 500 + r.Next(2_500) : r.Next(1_350)); break;
                    case 6: s.Me.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, s.World.Tick + 5 + r.Next(20)) }; break;
                    case 7: if (r.Next(3) == 0) { s.Me.Hp = 0; s.Me.Position += new Vec2(r.Next(1_200), 0); } break;
                    case 8: if (r.Next(2) == 0) { s.Client.Recall(); s.Run(300); if (s.Me.RecallStartTick.HasValue) s.Me.RecallStartTick = Math.Max(0, s.World.Tick - RecallStage.ChannelTicks + 1 + r.Next(8)); if (r.Next(2) == 0) s.Client.Recall(); } break;
                    case 9: s.IsSilent = true; s.Run(100 + r.Next(900)); s.IsSilent = false; break;
                    default: break;
                }
                if (!Crossroads.Contains(s.Me.Position) || !MatchMaps.FullCrossroads.Map.GridOf(500, 0).Fits(s.Me.Position)) s.Me.Position = new Vec2(-30_000, 0);
                if (s.Me.Hp == 0 && r.Next(2) == 0) { s.Me.Hp = s.Me.MaxHp; s.Me.Position = new Vec2(-68_000, 2_000); }
                for (int f = r.Next(6); f >= 0; f--) { if (hang && r.Next(4) == 0) s.Hang(20 + r.Next(240)); s.Run(5, () => look?.Invoke(s)); }
            }
            foreach (var c in s.Corrections) log.Append($"{c.Tick} {c.SizeMm} {c.IsSnap};"); log.Append($"| {s.Own.Corrections} {s.Own.Snaps} {s.Own.Faults}");
            return (log.ToString(), s);
        }

        [Fact]
        public void Counted_the_same()
        {
            var hash = new System.Text.StringBuilder(); int c = 0, n = 0;
            foreach (int ping in new[] { 0, 30, 80, 140, 200 }) for (ulong seed = 1; seed <= 60; seed++) { var (log, s) = Play(seed, ping, null, seed % 2 == 0); hash.Append(log); c += s.Own.Corrections; n += s.Own.Snaps; }
            _o.WriteLine($"REPORT count: {c} corrections, {n} snaps, {Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(hash.ToString())))}");
        }
#if NEWGLIDE
        private static readonly PropertyInfo True = typeof(OwnHero).GetProperty("TruePlace", BindingFlags.NonPublic | BindingFlags.Instance)!;
        [Fact]
        public void Off_and_jumps()
        {
            long most = 0; int over = 0, frames = 0, across = 0, stray = 0; string where = "";
            foreach (int ping in new[] { 0, 30, 80, 140, 200 }) for (ulong seed = 1000; seed <= 1060; seed++)
            {
                Vec2 lastTrue = default; Vec2 lastDrawn = default; bool has = false; int hops = 0;
                Play(seed, ping, s =>
                {
                    Vec2 at = (Vec2)True.GetValue(s.Own)!, drawn = s.Own.Position; long off = (drawn - at).Length; frames++;
                    if (off > most) { most = off; where = $"seed {seed} ping {ping} tick {s.World.Tick}"; } if (off > 1_302) over++;
                    // The true place jumped home (or anywhere far): he must be there, or within the limit, at once.
                    if (has && (at - lastTrue).Length > 5_000) { across++; if (off > 0) stray++; }
                    (lastTrue, lastDrawn, has, hops) = (at, drawn, true, s.Own.Hops);
                }, seed % 2 == 0);
            }
            _o.WriteLine($"REPORT off: {frames} frames, most {most} at {where}, {over} frames over 1302, {across} long jumps, {stray} of them with a glide left");
        }

        [Fact]
        public void Many_in_a_row()
        {
            // The hero stands, the server errs with every snapshot: the drawn place against the server's.
            long most = 0; string trail = ""; int over = 0;
            for (ulong seed = 1; seed <= 400; seed++)
            {
                var s = new SmallServer(0, setUp: w => w.Heroes[0].Position = default); s.Run(1_000); var r = new RandomStream(seed, "row"); var sizes = new List<string>();
                for (int i = 0; i < 60; i++)
                {
                    int size = r.Next(2) == 0 ? 400 + r.Next(99) : 500 + r.Next(2_000); if (r.Next(2) == 0) size = -size;
                    s.Me.Position += new Vec2(size, 0); sizes.Add($"{size}");
                    s.Run(65 + r.Next(2) * 5, () => { long off = (s.Own.Position - (Vec2)True.GetValue(s.Own)!).Length; if (off > 1_302) over++; if (off > most) { most = off; trail = $"seed {seed}: {string.Join(' ', sizes.TakeLast(4))}"; } });
                }
            }
            _o.WriteLine($"REPORT row: most {most}, {over} frames over, {trail}"); 
        }

        [Fact]
        public void Memory()
        {
            var s = new SmallServer(0, setUp: w => w.Heroes[0].Position = default); s.Run(1_000);
            for (int i = 0; i < 3; i++) { s.Me.Position += new Vec2(300, 0); s.Run(35); }
            long sum = 0; for (int i = 0; i < 1000; i++) sum += s.Own.Position.X; long before = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1_000_000; i++) sum += s.Own.Position.X; long after = GC.GetAllocatedBytesForCurrentThread();
            _o.WriteLine($"REPORT memory: {after - before} bytes for a million, off {(s.Own.Position - s.Me.Position).Length} {sum % 7}"); Assert.Equal(0, after - before);
        }
#endif
    }
}

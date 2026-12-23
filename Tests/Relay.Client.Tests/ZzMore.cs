using System.Reflection;
using Relay.Content;
using Relay.Protocol;
using Relay.Sim;
namespace Relay.Client.Tests
{
    public class ZzMore
    {
        static void W(string s) => System.IO.File.AppendAllText(Environment.GetEnvironmentVariable("ZZOUT")!, s + "\n");
        [Fact]
        public void Recall_refused()
        {
            foreach (bool recall in new[] { false, true })
            foreach (int rtt in new[] { 30, 80, 140 })
            {
                var s = new SmallServer(rtt, map: MatchMaps.FullCrossroads.Map, setUp: w => w.Heroes[0].Position = new Vec2(-50_000, 0));
                s.Run(1_000);
                for (int i = 0; i < 8; i++) { s.Client.Stop(); s.Run(155 + 5 * (i * 7 % 13)); }
                s.Client.Cast(AbilitySlot.Q, new Vec2(1, 0));
                Assert.True(s.RunUntil(() => s.Me.Cast.HasValue, 400));
                s.Run(300);
                s.Client.Cast(AbilitySlot.E, new Vec2(0, 1));
                s.Run(200);
                if (recall) s.Client.Recall();
                s.Run(2_500);
                W($"recall {recall} rtt {rtt}: server casts {string.Join(",", s.Events.Where(e => e.Kind == SimEventKind.CastStarted).Select(e => e.Amount + "@" + e.Tick))} recall running {s.Me.RecallStartTick} corrections {string.Join(",", s.Corrections.Select(c => c.SizeMm))} hops {s.Own.Hops}");
            }
        }
        [Fact]
        public void Windup_edge()
        {
            foreach (int mm in new[] { 950, 1000, 1025, 1050, 1075, 1100, 1125, 1150, 1200 })
            foreach (int rtt in new[] { 30, 80 })
            {
                var o = "";
                for (int later = 0; later < 35; later += 5)
                {
                    var s = new SmallServer(rtt, setUp: w => { w.Heroes[0].Position = new Vec2(0, 0); w.Heroes[3].Position = new Vec2(mm, 0); });
                    s.Run(1_000 + later);
                    s.World.Heroes[3].Order = OrderKind.Move; s.World.Heroes[3].MoveGoal = new Vec2(20_000, 0);
                    s.Run(100);
                    s.Client.Attack(4);
                    bool w1 = s.RunUntil(() => s.Own.Windup.HasValue, 200);
                    int? here = s.Own.Windup?.StartTick;
                    int? there = null;
                    s.Run(1000, () => there ??= s.Me.Windup?.StartTick);
                    o += $" [{(w1 ? "" : "none ")}{here}/{there} corr {(s.Corrections.Count == 0 ? 0 : s.Corrections.Max(c => c.SizeMm))}]";
                }
                W($"edge {mm} rtt {rtt}:{o}");
            }
        }
        [Fact]
        public void Mash()
        {
            var f = typeof(OwnHero).GetField("_world", BindingFlags.NonPublic | BindingFlags.Instance)!;
            for (int later = 0; later < 35; later += 5)
            foreach (int rtt in new[] { 30, 60, 90 })
            foreach (bool mash in new[] { false, true })
            {
                var s = new SmallServer(rtt, setUp: w => w.Heroes[0].Position = new Vec2(0, 0));
                s.Run(1_000 + later);
                for (int i = 0; i < 12; i++) { s.Client.Stop(); s.Run(155 + 5 * (i * 7 % 13)); }
                double lead0 = s.Own.Tick - s.Now * .03;
                if (mash) for (int i = 0; i < 8; i++) { s.Client.Cast((AbilitySlot)(i % 2 == 0 ? 2 : 3), new Vec2(1, 0)); s.Run(15); }
                else s.Run(120);
                double most = 0;
                for (int i = 0; i < 40; i++) { s.Run(25); most = Math.Abs(s.Own.Tick - s.Now * .03 - lead0) > Math.Abs(most) ? s.Own.Tick - s.Now * .03 - lead0 : most; }
                W($"mash {mash} rtt {rtt} later {later}: clock moved at most {most:0.00} ticks, snaps {s.Own.Snaps} corr {s.Own.Corrections}");
            }
        }
    }
}

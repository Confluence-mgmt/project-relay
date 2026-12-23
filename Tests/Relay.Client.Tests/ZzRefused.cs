using System.Reflection;
using Relay.Content;
using Relay.Protocol;
using Relay.Sim;
namespace Relay.Client.Tests
{
    public class ZzRefused
    {
        private static T Get<T>(object o, string f) => (T)typeof(OwnHero).GetField(f, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(o)!;

        // Every button of every hero, pressed around the tick on which it is back; the refusal on time, late, twice or never; and pressed again or not.
        [Fact]
        public void Sweep()
        {
            var said = new List<string>();
            foreach (var (name, def) in new[] { ("jinwoo", JinwooKit.Practice), ("braum", BraumKit.Practice), ("kite", KiteKit.Practice) })
                foreach (string mode in new[] { "ontime", "late", "twice", "never" })
                    foreach (int again in new[] { -1, 5, 40 }) // ms after the refusal is heard
                        for (int s = 0; s < 4; s++)
                        {
                            int cases = 0, refused = 0, ghost = 0, missing = 0, big = 0, most = 0, hang = 0, apart = 0, longest = 0;
                            foreach (int rtt in new[] { 30, 80, 140 })
                                for (int later = 0; later < 2; later++)
                                    for (int press = 500; press < 760; press += 10)
                                    {
                                        var slot = (AbilitySlot)s;
                                        var server = new SmallServer(rtt, def) { Refusals = mode };
                                        server.Run(1_000);
                                        int back = server.World.Tick + 20 + later;
                                        server.Me.Abilities[s] = new AbilityState(0, back, 0);
                                        server.Run(press);
                                        server.Client.Cast(slot, new Vec2(2_000, 300));
                                        bool isPressedAgain = again < 0; long heardAt = -1; int began = 0, shown = 0; int? last = null; bool wasRefused = false;
                                        server.Run(2_600, () =>
                                        {
                                            while (server.Client.State.TryTakeRefusal(out _)) { wasRefused = true; if (heardAt < 0) heardAt = server.Now; }
                                            if (!isPressedAgain && heardAt >= 0 && server.Now >= heardAt + again) { isPressedAgain = true; server.Client.Cast(slot, new Vec2(2_000, 300)); }
                                            if (server.Own.Cast is OwnCast c) { shown++; if (last == null || Math.Abs(c.StartTick - last.Value) > 6) began++; last = c.StartTick; }
                                        });
                                        int came = server.Events.Count(e => e.Kind == SimEventKind.CastStarted);
                                        bool instant = def.Ability(slot)!.ControlTick == 0;
                                        cases++; if (wasRefused) refused++;
                                        if (!instant && began > came) { ghost++; longest = Math.Max(longest, shown * 5); }
                                        if (!instant && began < came) missing++;
                                        int size = server.Corrections.Select(c => c.SizeMm).DefaultIfEmpty().Max();
                                        most = Math.Max(most, size); if (size >= OwnHero.SnapMm) big++;
                                        if (server.Small.Heroes[0].BufferedCast.HasValue || Get<object?>(server.Own, "_kept") != null || ((System.Collections.ICollection)Get<object>(server.Own, "_orders")).Count > 0) hang++;
                                        if ((server.Own.Position - server.Me.Position).Length > 20 || server.Small.Heroes[0].Abilities[s].Charges != server.Me.Abilities[s].Charges) apart++;
                                    }
                            said.Add($"ZZ {mode,-6} again {again,3} {name,-6} {(AbilitySlot)s}: {cases} cases, {refused} refused, ghosts {ghost} (longest {longest} ms), missing {missing}, snaps {big}, most {most} mm, hanging {hang}, apart {apart}");
                        }
            File.AppendAllLines("/tmp/zz.txt", said);
        }
    }
}

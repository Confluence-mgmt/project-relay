#pragma warning disable
using System.Diagnostics;
using System.Reflection;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
namespace Relay.Client.Tests
{
    public class ZzEq
    {
        static void W(string s) => System.IO.File.AppendAllText(Environment.GetEnvironmentVariable("ZZOUT")!, s + "\n");
        static ulong Mix(ulong h, long v) { unchecked { h ^= (ulong)v; h *= 1099511628211UL; h ^= h >> 29; return h; } }
        static ulong Sum(WorldState w) { var h = new StateHasher(); w.WriteTo(h); return h.Checksum; }
        static readonly PropertyInfo? Reused = typeof(Simulation).GetProperty("IsTickReused");

        [Fact]
        public void Matches()
        {
            var kinds = new[] { HeroKind.Jinwoo, HeroKind.Braum, HeroKind.Kite };
            var map = MatchMaps.FullCrossroads;
            ulong all = 17, allClient = 17; int corrections = 0, faults = 0; var watch = new Stopwatch(); long ticks = 0;
            for (int seed = 0; seed < int.Parse(Environment.GetEnvironmentVariable("SEEDS") ?? "9"); seed++)
            {
                var three = new[] { kinds[seed % 3], kinds[(seed + 1) % 3], kinds[(seed + 2) % 3] };
                var heroes = HeroPicks.Of(string.Join(",", three.Concat(seed % 2 == 0 ? new[] { kinds[1], kinds[1], kinds[1] } : three)), true).ToArray();
                var world = new WorldState((ulong)seed + 1, heroes);
                var host = new MatchHost(new MatchSettings { MatchId = 7, StartPlayers = 1, Map = map, Heroes = heroes, Bots = BotSkill.Regular }, _ => { }, new Simulation(world, new StageSet(), map.Map));
                int rtt = new[] { 0, 60, 140 }[seed / 3 % 3];
                var (near, far) = MemoryChannel.CreatePair(new LinkConditions(rtt / 2, rtt / 10), (ulong)seed + 5);
                host.Add(far);
                var client = new MatchClient(near, 7, 0, new OwnHeroRules(heroes, map.Map));
                var random = new RandomStream((ulong)seed + 1, "zz");
                ulong h = 17, c = 17; int last = 0;
                bool gathers = seed % 3 != 0;
                for (long now = 16; now <= 100_000; now += 16)
                {
                    if (gathers && now % 8_000 < 16)
                        foreach (var x in world.Heroes) if (x.IsAlive) x.Position = new Vec2((x.Team == Team.Blue ? -1 : 1) * 4_000, (x.Seat % 3 - 1) * 3_000);
                    if (now % 192 < 16 && client.State.Newest is { Tick: > 0 } view && view.Find(1) is HeroSnapshot me)
                    {
                        var foe = view.Heroes.Where(e => e.Team == Team.Red && e.Hp > 0).OrderBy(e => (e.Position - me.Position).LengthSquared).ThenBy(e => e.EntityId).Cast<HeroSnapshot?>().FirstOrDefault();
                        var unit = view.Match?.Units.Where(u => u.Team == Team.Red && u.Hp > 0).OrderBy(u => (u.Position - me.Position).LengthSquared).ThenBy(u => u.Id).Cast<UnitSnapshot?>().FirstOrDefault();
                        Vec2 aim = foe is HeroSnapshot f ? f.Position - me.Position : new Vec2(1_000, 0);
                        int what = random.Next(12);
                        if (what < 2 && foe != null) client.Attack(foe.Value.EntityId);
                        else if (what < 4 && unit != null) client.Attack(unit.Value.Id);
                        else if (what < 7) client.Move(new Vec2(random.Next(100_001) - 50_000, random.Next(40_001) - 20_000));
                        else if (what < 8) client.Move(me.Position + new Vec2(random.Next(6_001) - 3_000, random.Next(6_001) - 3_000));
                        else client.Cast((AbilitySlot)(what - 8), aim);
                    }
                    client.Update(now);
                    if (client.Own is { IsKnown: true } own)
                    {
                        c = Mix(Mix(Mix(Mix(c, own.Position.X), own.Position.Y), own.Facing.X), own.Facing.Y);
                        c = Mix(Mix(Mix(c, own.Windup?.StartTick ?? -1), own.Cast is OwnCast k ? (int)k.Slot * 100_000 + k.StartTick : -1), own.Corrections);
                    }
                    watch.Start(); host.Advance(now); watch.Stop();
                    if (world.Tick != last) { last = world.Tick; ticks++; if (last % 5 == 0) h = Mix(h, unchecked((long)Sum(world))); }
                }
                ulong replay = 17; foreach (byte b in host.ToReplay().ToBytes()) replay = Mix(replay, b);
                W($"seed {seed} rtt {rtt} tick {world.Tick} server {h:x} replay {replay:x} client {c:x} corr {client.Own!.Corrections} faults {client.Own.Faults} state {host.State}");
                all = Mix(all, unchecked((long)h)); allClient = Mix(allClient, unchecked((long)c)); corrections += client.Own.Corrections; faults += client.Own.Faults;
            }
            W($"ALL server {all:x} client {allClient:x} corrections {corrections} faults {faults}; host {watch.Elapsed.TotalMilliseconds * 1000 / ticks:0.0} us a tick");
        }
    }
}

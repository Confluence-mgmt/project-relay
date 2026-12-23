using Relay.Content;
using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;
namespace Relay.Server.Tests
{
    public class Probe104s(ITestOutputHelper o)
    {
        [Fact] public void S1_HostileAndReplay()
        {
            var rig = new HostRig(new MatchSettings { MatchId = 7, StartPlayers = 6, Map = MatchMaps.FullCrossroads }); var p = Enumerable.Range(0, 6).Select(i => rig.Seat(i)).ToArray(); var r = new Random(11); var seq = new int[6]; int max = CommandIntent.MaxAimXMm;
            foreach (int i in Enumerable.Range(0, 6)) p[i].Order(++seq[i], Verb.HitBack, 1);
            for (int t = 0; t < 2_700; t++)
            {
                if (t % 60 == 1) foreach (var h in rig.Host.World.Heroes) if (h.IsAlive && r.Next(3) == 0) { }
                for (int i = 0; i < 6; i++) if (r.Next(3) == 0) { int k = r.Next(12); int x = r.Next(-9_000, 9_000), y = r.Next(-9_000, 9_000); var (v, target) = k switch { < 6 => (Verb.AttackMove, 0), 6 => (Verb.HitBack, r.Next(2)), 7 => (Verb.Stop, 0), 8 => (Verb.Hold, 0), 9 => (Verb.CastQ + r.Next(4), 0), 10 => (Verb.AttackMove, r.Next(1, 7)), _ => (Verb.AttackTarget, r.Next(1, 7)) }; if (k == 5 && r.Next(4) == 0) (x, y) = r.Next(3) switch { 0 => (max, CommandIntent.MaxAimYMm), 1 => (-max, 0), _ => (0, -CommandIntent.MaxAimYMm) }; p[i].Order(++seq[i], v, target, x, y); }
                rig.Run(33);
            }
            var replay = rig.Host.ToReplay(); var verdict = ReplayVerifier.Verify(replay, RulesVersion.Current, MatchMaps.FullCrossroads); o.WriteLine($"state {rig.Host.State}, tick {rig.Host.World.Tick}, commands {replay.Commands.Count} ({replay.Commands.Count(c => c.Stamped.Command.Verb == Verb.AttackMove)} attack-moves, {replay.Commands.Count(c => c.Stamped.Command.Verb == Verb.HitBack)} settings), {verdict.Outcome} {verdict.Message}, closed {p.Count(x => x.IsClosed)}, damage events {p[0].Received.OfType<CombatEventMessage>().Count()}");
            Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(replay.ToBytes(), out var read, out var problem)); o.WriteLine($"from the file: {ReplayVerifier.Verify(read!, RulesVersion.Current, MatchMaps.FullCrossroads).Outcome}");
        }
        [Fact] public void S2_Odd()
        {
            foreach (var (name, v, target) in new[] { ("verb 13", (Verb)13, 0), ("verb 16", (Verb)16, 0), ("verb 19", (Verb)19, 0), ("setting 2", Verb.HitBack, 2), ("setting -1", Verb.HitBack, -1), ("attack-move with a target", Verb.AttackMove, 4) })
            { var rig = new HostRig(new MatchSettings { MatchId = 7, StartPlayers = 1 }); var a = rig.Seat(0); rig.Run(200); string how = "sent"; try { a.Order(1, v, target, 5, 5); } catch (Exception e) { how = "the sender itself refuses: " + e.Message; } rig.Run(200); o.WriteLine($"{name}: {how}; host {rig.Host.State}, closed {a.IsClosed}, order {rig.Host.World.Heroes[0].Order}"); }
        }
        [Fact] public void S3_SettingAndBot()
        {
            var rig = new HostRig(new MatchSettings { MatchId = 7, StartPlayers = 1, Map = MatchMaps.FullCrossroads, Bots = BotSkill.Regular }); var a = rig.Seat(0); rig.Run(200); a.Order(1, Verb.HitBack, 1); rig.Run(200); bool before = rig.Host.World.Seats[0].HitsBack; a.Channel.Close(); rig.Run(7_000); o.WriteLine($"setting {before}; a bot in the seat {rig.Host.BotSeats[0]}: setting {rig.Host.World.Seats[0].HitsBack}");
        }
    }
}

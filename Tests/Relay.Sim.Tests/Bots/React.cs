using Relay.Sim.Tests.Smith;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Bots
{
    public class RevReact
    {
        readonly ITestOutputHelper _o; public RevReact(ITestOutputHelper o) => _o = o;
        [Fact] public void Claim_reaction()
        {
            foreach (var skill in new[] { BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong, BotSkill.Exact })
            {
                var waits = new List<int>(); int early = 0;
                for (int off = 0; off < 24; off++) for (ulong seed = 1; seed <= 6; seed++)
                {
                    var kn = SmithMatch.Kneeling(); int t0 = kn.World.Tick / 24 * 24 + 48 + off;
                    var w = new WorldState(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray()); w.Place(TestField.Crossroads);
                    w.Heroes[0].Position = new Vec2(-9_000, 0); w.Heroes[3].Position = new Vec2(0, 2_000); 
                    var bot = new BotPlayer(0, BotRole.UpperLane, skill, seed, "a");
                    for (w.Tick = t0 - 60; w.Tick < t0 + 60; w.Tick++)
                    {
                        w.SmithMemory = kn.Smith;
                        if (w.Tick >= t0) w.SmithMemory = kn.Smith.Claim(t0, w.Heroes.Select(h => new SmithHero(h.EntityId, h.Team, h.Position, true, h.Seat == 3)).ToList(), default, default).Next;
                        if (w.Tick == t0) { } var wish = bot.Think(w.Tick, TeamView.Of(w, TestField.Map, Team.Blue));
                        if (wish is BotWish y && w.Tick < t0 && (y.TargetId == 4 || y.Kind == BotWishKind.Cast)) early++;
                        if (w.Tick >= t0 && wish is BotWish x && (x.TargetId == 4 || x.Kind == BotWishKind.Cast)) { waits.Add(w.Tick - t0); break; }
                    }
                }
                waits.Sort(); if (waits.Count > 0) _o.WriteLine($"{skill}: reaction {skill.ReactionTicks}, claim to order on the claimant: n {waits.Count} min {waits[0]} median {waits[waits.Count / 2]} at him before the claim {early}, faster than reaction {waits.Count(x => x < skill.ReactionTicks)}");
                else _o.WriteLine($"{skill}: none, early {early}");
            }
        }
    }
}

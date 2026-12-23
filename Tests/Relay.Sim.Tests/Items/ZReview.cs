using Relay.Sim.Tests.Match;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;
namespace Relay.Sim.Tests.Items
{
    public class ZReview
    {
        private readonly ITestOutputHelper _o;
        public ZReview(ITestOutputHelper o) => _o = o;
        // Whatever he does: if he could take back what he bought on tick k on tick j, nobody was hurt more by it, nor healed or shielded.
        [Fact]
        public void Nothing_for_nothing()
        {
            Vec2 home = TestField.Crossroads.Fountain(Team.Blue); int bad = 0, undone = 0, refused = 0, all = 0;
            foreach (var (name, kit) in new[] { ("jinwoo", JinwooKit.Hero), ("braum", BraumKit.Hero), ("kite", KiteKit.Hero) })
            foreach (var verb in new[] { Verb.AttackTarget, Verb.CastQ, Verb.CastW, Verb.CastE, Verb.CastR })
            foreach (var item in new[] { ItemId.IronSpike, ItemId.GlowShard, ItemId.HeartStone })
            {
                int badHere = 0, first = -1, second = -1;
                string Play(int buy, int undo, out bool took)
                {
                    var m = new EconomyMatch(hero: kit).Give(30_000, 30_000, 30_000, 30_000, 30_000, 30_000);
                    for (int s = 0; s < 6; s++) typeof(HeroState).GetMethod("RaiseTo")!.Invoke(m.Hero(s), new object[] { 9 });
                    m.Until(5);
                    m.Place(0, home.X, home.Y).Place(4, home.X + 1_800, home.Y).Place(5, home.X + 2_600, home.Y);
                    var c = new System.Text.StringBuilder();
                    m.Send(0, verb, verb == Verb.AttackTarget ? 5 : 0, 1_000, 0);
                    int n0 = m.Ticks.Count; took = false;
                    for (int t = 0; t < 45; t++)
                    {
                        if (t == buy) m.Send(0, Verb.Buy, (int)item);
                        if (t == undo) { m.Send(0, Verb.UndoTrade); }
                        m.Step();
                        if (t == undo) took = m.Last.ShopRefusals.Count == 0;
                        if (t == 0 && !m.Last.Events.Any(e => e.SourceId == 1)) c.Append("nothing started ");
                        c.Append(string.Join("", m.Last.Events.Where(e => e.SourceId == 1).Select(e => $"{t}:{e.Kind}>{e.TargetId}={e.Amount} ")));
                    }
                    c.Append($"| {m.Hero(4).Hp} {m.Hero(5).Hp} {string.Join(",", m.Hero(0).Shields.Select(x => x.Amount))} {m.Hero(0).MaxHp} {m.World.Projectiles.Length}");
                    return c.ToString();
                }
                string plain = Play(-1, -1, out _);
                for (int buy = 1; buy < 26; buy++) for (int undo = buy + 1; undo < 44; undo += 1 + undo / 12)
                {
                    all++;
                    string with = Play(buy, undo, out bool took);
                    if (!took) { refused++; continue; }
                    undone++;
                    if (with != plain) { bad++; badHere++; if (first < 0) { (first, second) = (buy, undo); _o.WriteLine($"{name} {verb} {item} buy {buy} undo {undo}\n  {plain}\n  {with}"); } }
                }
                _o.WriteLine($"{name} {verb} {item}: {badHere} bad   ({plain[..Math.Min(150, plain.Length)]})");
            }
            _o.WriteLine($"tried {all}, taken back {undone}, refused {refused}, something for nothing {bad}");
            Assert.True(undone > 500);
            Assert.Equal(0, bad);
        }
    }
}

using Relay.Sim;
using Relay.Sim.Tests.Camps;
using Relay.Sim.Tests.Heroes.Jinwoo;
namespace Relay.Sim.Tests.Heroes.Braum
{
    public class TempMeasure
    {
        static StrikeDef With(StrikeDef s, int bp) => new StrikeDef(s.FirstTick, s.Count, s.EveryTicks, s.Damage, s.RangeMm, s.HalfAngleDegrees, s.Status, bp);

        [Theory]
        [InlineData(10000)] [InlineData(8000)] [InlineData(7000)] [InlineData(6500)] [InlineData(6000)] [InlineData(5500)] [InlineData(5000)] [InlineData(4500)] [InlineData(4000)] [InlineData(3000)] [InlineData(-1)] [InlineData(0)]
        public void Expected_route(int bp)
        {
            var j = bp <= 0 ? BraumKit.Hero : JinwooKit.Hero;
            if (bp > 0) j = new HeroDef(j.MaxHp, j.SpeedMmPerSec, j.RadiusMm, j.Basic, new AbilityDef(210, 57, strikes: With(j.Q!.Strikes!.Value, bp), finisher: With(j.Q.Finisher!.Value, bp), walkingBp: 10_000), j.W, j.E, j.R);
            var match = new CampMatch(j);
            match.Place(0, -68_000, 2_000).Place(1, -68_000, 0).Place(2, -68_000, -2_000);
            var hero = match[1];
            string text = $"Expected share {bp}:";
            foreach (int camp in new[] { CampMatch.Fang, CampMatch.Shell, CampMatch.Ember })
            {
                Vec2 home = match.Of(camp).State.Home;
                match.Walk(1, home.X - 1_500, home.Y);
                while (match.Deaths.All(d => d.VictimId != camp) && match.Tick < 4000)
                {
                    if (match.Of(camp).IsAlive)
                    {
                        if (hero.OrderTargetId != camp) match.Attack(1, camp);
                        Vec2 aim = match.Of(camp).Place - hero.Position;
                        var q = hero.Abilities[0];
                        if (bp != 0 && (q.Charges > 0 || q.NextChargeTick <= match.Tick) && !hero.Windup.HasValue && !hero.Cast.HasValue && aim.Length <= 2_800) match.Order(1, Verb.CastQ, x: aim.X, y: aim.Y);
                    }
                    match.Step();
                }
                var hits = match.Events.Where(e => e.TargetId == camp && e.Kind == SimEventKind.Damage).ToArray();
                text += $" {hits[0].Tick / 30.0:0.0}-{hits[^1].Tick / 30.0:0.0} ({(hits[^1].Tick - hits[0].Tick) / 30.0:0.0}, {hero.Hp} hp)";
            }
            Assert.Fail(text);
        }

        [Theory]
        [InlineData("B", "")] [InlineData("Q", "Q")] [InlineData("QE", "QE")] [InlineData("QEW", "QEW")] [InlineData("QEW", "QE")] [InlineData("QE", "QEW")] [InlineData("Q", "QW")] [InlineData("QW", "Q")]
        public void Expected_duel(string braum, string jinwoo)
        {
            var m = new PracticeMatch(BraumKit.Hero, JinwooKit.Hero, new Vec2(8_000, 0));
            string text = "";
            int limit = 30 * 60;
            while (m.Hero.IsAlive && m.Enemy.IsAlive && m.World.Tick < limit)
            {
                Play(m.Hero, m.Enemy, braum); Play(m.Enemy, m.Hero, jinwoo);
                m.Until(m.World.Tick + 1);
            }
            var by = m.Events.Where(e => e.Kind == SimEventKind.Blocked).GroupBy(e => e.TargetId).Select(g => $"{g.Key} blocked {g.Count()}x{g.Sum(e => e.Amount)}");
            Assert.Fail($"Expected duel Braum[{braum}] {m.Hero.Hp} v Jinwoo[{jinwoo}] {m.Enemy.Hp} after {m.World.Tick / 30.0:0.0} s; {string.Join(", ", by)}");

            void Play(HeroState me, HeroState him, string keys)
            {
                int now = m.World.Tick;
                if (me.Order != OrderKind.Attack) m.At(now, Verb.AttackTarget, target: him.EntityId, seat: me.Seat);
                Vec2 aim = him.Position - me.Position;
                bool Ready(AbilitySlot s) => keys.Contains(s.ToString()) && (me.Abilities[(int)s].Charges > 0 || me.Abilities[(int)s].NextChargeTick <= now) && me.Abilities[(int)s].NextCastTick <= now;
                bool free = !me.Cast.HasValue || me.Def.Ability(me.Cast.Value.Slot)!.ControlTick <= now - me.Cast.Value.StartTick;
                if (!free || me.Statuses.Any(s => s.Kind == StatusKind.Stun)) return;
                // a big or a coming hit within 2..4 ticks
                bool coming = him.Windup is AttackWindup w && w.StartTick + him.Def.Basic.WindupTicks - now is >= 1 and <= 4
                    || him.Cast is ActiveCast c && him.Def.Ability(c.Slot) is AbilityDef a && Enumerable.Range(1, 4).Any(t => (a.Strikes?.LandsOn(now - c.StartTick + t) ?? false) || (a.Finisher?.LandsOn(now - c.StartTick + t) ?? false));
                if (Ready(AbilitySlot.W) && coming && aim.Length < 3_300) { m.At(now, Verb.CastW, aim.X, aim.Y, seat: me.Seat); return; }
                if (me.Windup.HasValue) return;
                if (Ready(AbilitySlot.Q) && aim.Length <= 2_700) { m.At(now, Verb.CastQ, aim.X, aim.Y, seat: me.Seat); return; }
                if (Ready(AbilitySlot.E) && aim.Length >= (me.Seat == 0 ? 1_500 : 3_500) && aim.Length < 6_000) m.At(now, Verb.CastE, aim.X, aim.Y, seat: me.Seat);
            }
        }
    }
}

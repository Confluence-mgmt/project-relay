using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Match
{
    public class GoldTests
    {
        private const int Death = 9000;

        private static HeroContact Damage(int hero, int tick) => new HeroContact(hero, tick, true);
        private static HeroContact Control(int hero, int tick) => new HeroContact(hero, tick, false);

        private static (int, int)[] Assists(int taker, params HeroContact[] contacts) =>
            TakedownRules.Assists(Death, taker, contacts).Select(s => (s.HeroId, s.Gold)).ToArray();

        [Fact]
        public void Every_source_pays_its_number()
        {
            Assert.Equal(16, GoldRules.LastHit(UnitKind.MeleeMinion));
            Assert.Equal(20, GoldRules.LastHit(UnitKind.RangedMinion));
            Assert.Equal(32, GoldRules.LastHit(UnitKind.SiegeRam));
            Assert.Equal(80, GoldRules.LastHit(UnitKind.Camp));
            Assert.Throws<ArgumentOutOfRangeException>(() => GoldRules.LastHit(UnitKind.Hero)); // see The_price_on_a_head
            Assert.Equal(0, GoldRules.LastHit(UnitKind.Gate));
            Assert.Equal(0, GoldRules.LastHit(UnitKind.Boss));
            Assert.Equal(0, GoldRules.LastHit(UnitKind.Core));
            Assert.Equal(8, Enum.GetValues<UnitKind>().Length); // a new kind needs a price above

            // Half when nobody hit it last. Only minions can die like that and pay.
            Assert.Equal(new[] { 0, 8, 10, 16, 0, 0, 0, 0 }, Enum.GetValues<UnitKind>().Order().Select(GoldRules.MissedLastHit));

            // Nobody else helped, one did, two did, and more than a team has: 40 / 3 is 13, and 1 is left.
            Assert.Empty(Assists(1, Damage(1, Death)));
            Assert.Equal(new[] { (2, 40) }, Assists(1, Damage(2, 8990), Damage(1, Death)));
            Assert.Equal(new[] { (4, 20), (6, 20) }, Assists(5, Damage(6, 8990), Control(4, 8995), Damage(5, Death)));
            Assert.Equal(new[] { (2, 14), (3, 13), (4, 13) },
                Assists(1, Damage(4, 8990), Damage(2, 8991), Damage(3, 8992), Damage(1, Death)));

            // Many hits are still one helper.
            Assert.Equal(new[] { (2, 40) }, Assists(1, Damage(2, 8980), Control(2, 8985), Damage(2, 8990)));

            // 8 s are 240 ticks, half-open: a hit on 8761 still counts on 9000, one on 8760 does not.
            Assert.Equal(new[] { (2, 40) }, Assists(1, Damage(2, 8761), Damage(3, 8760)));
            Assert.Equal(new[] { (2, 40) }, Assists(1, Damage(2, Death)));
        }

        [Fact]
        public void The_price_on_a_head()
        {
            // Everyone the same, or just average.
            Assert.Equal(120, GoldRules.PriceOf(0, 0, 0));
            Assert.Equal(120, GoldRules.PriceOf(500, 1500, 1500));
            Assert.Equal(120, GoldRules.PriceOf(600, 2700, 1800));

            // The leader of a team that leads: a quarter of the smaller lead, his own (400) or the one of his team (300).
            Assert.Equal(220, GoldRules.PriceOf(1000, 2400, 1800));
            Assert.Equal(195, GoldRules.PriceOf(1500, 2100, 1800));
            // His team is level or behind: he is no shutdown, and no bargain either.
            Assert.Equal(120, GoldRules.PriceOf(1500, 1800, 1800));
            Assert.Equal(120, GoldRules.PriceOf(1500, 1700, 1800));
            Assert.Equal(120, GoldRules.PriceOf(3000, 3000, 6000));
            // Who is behind the average of the others is worth less, however his team does.
            Assert.Equal(70, GoldRules.PriceOf(400, 1000, 1800));
            Assert.Equal(70, GoldRules.PriceOf(400, 4000, 1800));

            // Both limits: 720 ahead and 240 behind.
            Assert.Equal((299, 299, 300, 300, 300), (Ahead(716), Ahead(719), Ahead(720), Ahead(724), Ahead(9000)));
            Assert.Equal((61, 61, 60, 60, 60), (Behind(236), Behind(239), Behind(240), Behind(244), Behind(3000)));
            // A quarter is rounded toward 120 on both sides, and the average down.
            Assert.Equal((120, 121, 120, 119), (Ahead(3), Ahead(4), Behind(3), Behind(4)));
            Assert.Equal(121, GoldRules.PriceOf(604, 1806, 1802)); // 604 less 600, not less 600.67 or 601

            Assert.Throws<ArgumentOutOfRangeException>(() => GoldRules.PriceOf(-1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => GoldRules.PriceOf(10, 9, 0)); // his own is part of his team's
            Assert.Throws<ArgumentOutOfRangeException>(() => GoldRules.PriceOf(0, 0, -1));

            static int Ahead(int lead) => GoldRules.PriceOf(3000 + lead, 20_000, 9000);
            static int Behind(int gap) => GoldRules.PriceOf(3000 - gap, 20_000, 9000);
        }

        [Fact]
        public void Prices_of_one_tick_do_not_depend_on_each_other() => EconomyMatch.BothWays(match =>
        {
            // Averages 800 and 500, and a lead of 900. Everybody has one more from tick 300, which changes no price.
            match.Give(1000, 800, 600, 500, 300, 700).Until(301);
            int minion = match.Minion(Team.Red);
            match.Hit(325, 5, 3, 10);
            // On one tick, which is also one of passive gold: two fall to the same hero, who falls himself. One more earns a camp and one
            // falls to a minion, so the last who hurt him is paid. With any of that counted the second price would be another one.
            match.Hit(330, 1, 6).Hit(330, 4, TestField.WestFang).Hit(330, 6, 1).Hit(330, 6, 2).Hit(330, minion, 3).Until(331);
            Assert.Equal(new[] { (330, 1, 6, 95), (330, 4, TestField.WestFang, 80), (330, 5, 3, 145), (330, 6, 1, 245), (330, 6, 2, 195) }, match.Paid);
            Assert.Equal(new[] { 1002 + 95, 802, 602, 502 + 80, 302 + 145, 702 + 245 + 195 }, match.Golds);

            // From the next tick on all of it counts. The averages are 833 and 723. The 6 has 1,142, so he is 309 ahead, but his team is
            // behind. The 1 has 1,097, which is 374 ahead, and his team leads by 330.
            match.Until(match.ReturnTick(5) + 70);
            foreach (int seat in new[] { 0, 1, 2, 5 }) Assert.True(match.Hero(seat).IsAlive);
            int now = match.World.Tick;
            match.Hit(now, 2, 6).Hit(now, 6, 1).Until(now + 1);
            Assert.Equal(new[] { (now, 2, 6, 120), (now, 6, 1, 202) }, match.Paid.Where(p => p.Tick == now));
        });

        [Fact]
        public void Gate_marks()
        {
            // 2,400 HP: at 1,800, 1,200 and 600, exactly on the mark too, and each one once.
            Assert.Equal(new[] { 0, 1, 0, 1, 0, 1, 0, 0 }, new[] { (2400, 1801), (1801, 1800), (1800, 1201), (1201, 1200), (1200, 601), (601, 600), (600, 1), (1, 0) }
                .Select(hp => GoldRules.GatePieces(hp.Item1, hp.Item2)));
            Assert.Equal((0, 2, 3, 3, 2), (GoldRules.GatePieces(2400, 2400), GoldRules.GatePieces(2400, 1200), GoldRules.GatePieces(2400, 600),
                GoldRules.GatePieces(2400, 0), GoldRules.GatePieces(1800, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => GoldRules.GatePieces(2401, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => GoldRules.GatePieces(100, 101));
            Assert.Throws<ArgumentOutOfRangeException>(() => GoldRules.GatePieces(100, -1));
        }

        [Fact]
        public void Passive_gold_comes_every_second_from_ten_seconds()
        {
            // SPEC section 38: the first one on tick 300, then every 30 ticks.
            int total = 0;
            var first = new List<int>();
            for (int tick = 0; tick < 27_000; tick++)
            {
                int gold = GoldRules.Passive(tick);
                Assert.InRange(gold, 0, 1);
                total += gold;
                if (gold > 0 && first.Count < 4) first.Add(tick);
            }
            Assert.Equal(new[] { 300, 330, 360, 390 }, first);
            Assert.Equal(890, total); // 00:10 to 14:59, both included
        }

        [Fact]
        public void Environment_kills()
        {
            const int nobody = EntityIds.None;

            // The most recent damage wins, in whatever order it is listed.
            Assert.Equal(5, TakedownRules.TakerOf(Death, nobody, new[] { Damage(4, 8900), Damage(5, 8950) }));
            Assert.Equal(5, TakedownRules.TakerOf(Death, nobody, new[] { Damage(5, 8950), Damage(4, 8900) }));

            // On one tick the later hit is the more recent one. The id does not matter.
            Assert.Equal(4, TakedownRules.TakerOf(Death, nobody, new[] { Damage(5, 8950), Damage(4, 8950) }));
            Assert.Equal(5, TakedownRules.TakerOf(Death, nobody, new[] { Damage(4, 8950), Damage(5, 8950) }));

            // Control is not damage. It still makes a helper.
            var both = new[] { Damage(4, 8900), Control(5, 8950) };
            Assert.Equal(4, TakedownRules.TakerOf(Death, nobody, both));
            Assert.Equal(new[] { (5, 40) }, Assists(4, both));

            // 8 s, half-open.
            Assert.Equal(4, TakedownRules.TakerOf(Death, nobody, new[] { Damage(4, 8761) }));
            Assert.Equal(nobody, TakedownRules.TakerOf(Death, nobody, new[] { Damage(4, 8760) }));
            Assert.Equal(nobody, TakedownRules.TakerOf(Death, nobody, Array.Empty<HeroContact>()));

            // No takedown, no assist.
            Assert.Equal(nobody, TakedownRules.TakerOf(Death, nobody, new[] { Control(5, 8950) }));
            Assert.Empty(Assists(nobody, Control(5, 8950)));

            // A hero who lands the kill has it, whoever else was there.
            Assert.Equal(6, TakedownRules.TakerOf(Death, 6, new[] { Damage(6, 8990), Damage(4, 8999) }));
        }

        [Fact]
        public void Nonsense_is_refused()
        {
            var late = new[] { Damage(4, Death + 1) };
            Assert.Throws<ArgumentOutOfRangeException>(() => GoldRules.Passive(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => GoldRules.LastHit((UnitKind)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeroContact(EntityIds.None, 1, true));
            Assert.Throws<ArgumentException>(() => TakedownRules.TakerOf(Death, EntityIds.None, late));
            Assert.Throws<ArgumentException>(() => TakedownRules.Assists(Death, 5, late));
        }
    }
}

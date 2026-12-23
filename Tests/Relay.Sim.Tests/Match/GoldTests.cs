using Relay.Sim;

namespace Relay.Sim.Tests.Match
{
    public class GoldTests
    {
        private const int Death = 9000;

        private static HeroContact Damage(int hero, int tick) => new HeroContact(hero, tick, true);
        private static HeroContact Control(int hero, int tick) => new HeroContact(hero, tick, false);

        private static (int, int)[] Assists(int taker, params HeroContact[] contacts) =>
            TakedownRules.Assists(Death, taker, contacts, 40).Select(s => (s.HeroId, s.Gold)).ToArray();

        [Fact]
        public void Every_source_pays_its_number()
        {
            Assert.Equal(50, GoldRules.LastHit(UnitKind.MeleeMinion)); // League 20, times 2.5
            Assert.Equal(35, GoldRules.LastHit(UnitKind.RangedMinion));
            Assert.Equal(125, GoldRules.LastHit(UnitKind.SiegeRam));
            Assert.Equal(225, GoldRules.LastHit(UnitKind.Camp));
            Assert.Throws<ArgumentOutOfRangeException>(() => GoldRules.LastHit(UnitKind.Hero)); // see BountyTests
            Assert.Equal((300, 250, 750, 375), (GoldRules.GatePiece, GoldRules.GateFall, BountyRules.BaseKillGold, BountyRules.MostAssistGold));
            Assert.Equal(0, GoldRules.LastHit(UnitKind.Gate));
            Assert.Equal(0, GoldRules.LastHit(UnitKind.Boss));
            Assert.Equal(0, GoldRules.LastHit(UnitKind.Core));
            Assert.Equal(8, Enum.GetValues<UnitKind>().Length); // a new kind needs a price above

            // Half when nobody hit it last. Only minions can die like that and pay.
            Assert.Equal(new[] { 0, 25, 17, 62, 0, 0, 0, 0 }, Enum.GetValues<UnitKind>().Order().Select(GoldRules.MissedLastHit));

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
                Assert.True(gold == 0 || gold == (tick % 300 == 0 ? 6 : 5), $"{gold} on {tick}");
                total += gold;
                if (gold > 0 && first.Count < 4) first.Add(tick);
            }
            Assert.Equal(new[] { 300, 330, 360, 390 }, first);
            Assert.Equal(89 * 51, total); // 00:10 to 14:59, both included. League: 20.4 in ten seconds, times 2.5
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
            Assert.Throws<ArgumentException>(() => TakedownRules.Assists(Death, 5, late, 40));
        }
    }
}

using Relay.Sim;
using Relay.Tools.Playtest;

namespace Relay.Tools.Tests.Playtests
{
    public class PlaytestTests
    {
        private static readonly string Root = Relay.Tools.Matrix.Known.Root();
        private static readonly PlaytestData Data = PlaytestData.Load(Root);

        private static Sheet Of129() => Sheet.Read(File.ReadAllLines(Path.Combine(Root, "Tests/Relay.Tools.Tests/Playtest/relay-1.29.txt")));

        [Fact]
        public void Finds_what_Michael_found()
        {
            // Measured on relay-1.29, the version he played on 23 December.
            var sheet = Of129();
            Assert.Equal("relay-1.29", sheet.Rules);
            var found = Judge.Read(sheet, Data).Suspicious;

            Assert.Contains(found, f => f.Name == "Jinwoo R" && f.Says.Contains("takes 0.90 s"));                     // "the cast time is way too long"
            Assert.Contains(found, f => f.Name == "Jinwoo W" && f.Says.Contains("body looks away from the cursor"));   // "it doesn't go off where I'm pointing"
            Assert.Contains(found, f => f.Says.StartsWith("Three average people win") && f.Says.Contains("regular"));  // "this bot is fucking OP"
            Assert.Contains(found, f => f.Says.StartsWith("One average player has") && f.Says.Contains("regular"));
            Assert.Contains(found, f => f.Says.Contains("a bot stands in brush"));                                     // "hiding in bushes"
            // And what he liked is not on the list.
            Assert.DoesNotContain(found, f => f.Name is "Jinwoo Q" or "Jinwoo E");
        }

        [Fact]
        public void The_old_kick_is_slow_and_a_fast_one_is_not()
        {
            Assert.Contains(KickFindings(releaseTick: 27), f => f.Says.StartsWith("takes 0.90 s"));
            Assert.DoesNotContain(KickFindings(releaseTick: 12), f => f.Says.StartsWith("takes"));
        }

        private static IEnumerable<Finding> KickFindings(int releaseTick)
        {
            var kick = new AbilityDef(1_650, releaseTick + 5, shot: new ShotDef(releaseTick, 300, 2_500, 15_000, 18_000, false, 1_500));
            var hero = new HeroSheet("jinwoo", new HeroDef(1_200, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0), r: kick));
            var sheet = new Sheet();
            ButtonBench.Measure(sheet, new[] { hero }, Data, new PersonProfile());
            Assert.Equal(releaseTick / 30.0, sheet.Of("jinwoo.R.press_s"), 3);
            return Judge.Read(sheet, Data).Suspicious.Where(f => f.Name == "Jinwoo R");
        }

        /// <summary>A wall leaves nothing and moves nobody. What counts is when it stands. And a shield that is held guards as long as it is up.</summary>
        [Fact]
        public void Braums_wall_and_shield()
        {
            var sheet = new Sheet();
            ButtonBench.Measure(sheet, new[] { HeroSheet.Braum }, Data, new PersonProfile());
            var (r, w) = (BraumKit.Hero.R!, BraumKit.Hero.W!);
            Assert.Equal(r.Wall!.Value.RiseTick / 30.0, sheet.Of("braum.R.press_s"), 3);
            Assert.Equal(w.Guard!.Value.WindowTicks / 30.0, sheet.Of("braum.W.guard_s"), 3);
            Assert.Equal(0, sheet.Of("braum.W.body_off_percent"));
            Assert.Contains(Judge.Read(sheet, Data).Fine.Concat(Judge.Read(sheet, Data).Suspicious), f => f.Name == "Braum R" && f.Says.StartsWith("takes 0.57 s"));
        }

        [Fact]
        public void Other_games_are_measured_like_ours()
        {
            // Kite's arrow in the real rules, and the same numbers written down as if it came from another game.
            var ours = Data.WorldOf("ours")!;
            var person = new PersonProfile();
            var hero = HeroSheet.Kite.Def;
            var shot = hero.Q!.Shot!.Value;
            var same = new KnownAbility("line shot", "ours", "Thread", shot.ReleaseTick / 30.0, shot.WidthMm / 1000.0, shot.SpeedMmPerSec / 1000.0, shot.RangeMm / 1000.0, 0, "");
            var played = Dodge.Ours(hero, AbilitySlot.Q, HeroSheet.Jinwoo.Def, ours, person, 400, 1);
            var worked = Dodge.Known(same, ours, person, 4_000, 1);
            for (int i = 0; i < played.Length; i++) Assert.InRange(played[i] - worked[i], -9, 9);
        }

        [Fact]
        public void Slower_shots_are_easier_to_dodge_and_slow_people_are_easier_to_hit()
        {
            var lol = Data.WorldOf("LoL")!;
            double Chance(double press, double reaction) =>
                Dodge.Known(new KnownAbility("", "LoL", "", press, 120, 2_000, 1_200, 0, ""), lol, new PersonProfile { ReactionSeconds = reaction }, 2_000, 5).Average();
            Assert.True(Chance(0.25, 0.25) > Chance(0.6, 0.25) + 10);
            Assert.True(Chance(0.25, 0.4) > Chance(0.25, 0.25) + 5);
        }

        [Fact]
        public void A_new_hero_needs_only_data()
        {
            // Without a line about him the page says so, instead of keeping silent.
            var sheet = new Sheet();
            sheet.Set("nova.Q.press_s", 0.9);
            Assert.Contains(Judge.Read(sheet, Data).Suspicious, f => f.Name == "Nova Q" && f.Says == "has nothing to be compared with");
            var more = PlaytestData.Read(File.ReadLines(Path.Combine(Root, PlaytestData.Path)).Append("ability | nova | Q | line shot"));
            Assert.Contains(Judge.Read(sheet, more).Suspicious, f => f.Name == "Nova Q" && f.Says.StartsWith("takes 0.90 s"));
            // Everyone in the game has all his lines.
            foreach (var hero in HeroSheet.All)
                foreach (var slot in Enum.GetValues<AbilitySlot>())
                    if (hero.Def.Ability(slot) != null) Assert.NotNull(Data.KindOf(hero.Name, slot.ToString()));
        }

        [Fact]
        public void Every_benchmark_has_a_source_and_every_limit_a_reason()
        {
            Assert.All(Data.Known, k => Assert.StartsWith("https://", k.Source));
            Assert.All(Data.Limits, l => Assert.True(l.Why.Length > 20));
            var measured = Of129();
            // Until relay-1.41 a lead in a lane was one of ranks.
            Assert.All(Data.Limits, l => Assert.True(measured.Has(l.Name.Replace("lane_level_gap", "lane_rank_gap")), l.Name)); // a misspelt name would never find anything
            var e = Assert.Throws<FormatException>(() => PlaytestData.Read(new[] { "limit | x | mots | 3 | a | b" }));
            Assert.Contains("mots", e.Message);
        }

        [Fact]
        public void A_sheet_survives_as_text()
        {
            var sheet = Of129();
            var again = Sheet.Read(sheet.Lines());
            Assert.Equal(sheet.Lines(), again.Lines());
            Assert.Equal(PlaytestPage.Write(sheet, Data), PlaytestPage.Write(again, Data));
        }

        [Fact]
        public void A_person_is_slow_clumsy_and_always_the_same()
        {
            var table = Table.All(HeroSheet.All).Single(t => t.Name == "alone-beginner-jinwoo");
            FeelRecord one = table.Play(7, new PersonProfile()), two = table.Play(7, new PersonProfile());
            Assert.Equal(one.Ticks, two.Ticks);
            Assert.Equal(one.Gold.Select(g => string.Join(' ', g)), two.Gold.Select(g => string.Join(' ', g)));

            double minutes = one.Ticks / 1_800.0;
            Assert.InRange(one.Clicks[0] / minutes, 40, 160);                         // far from the 360 a bot may give
            Assert.InRange(100.0 * one.Misclicks[0] / one.Clicks[0], 2, 25);
            Assert.InRange(one.LastHits[0] / minutes, 1.5, 7);                        // of the 12 that come to a lane
            Assert.True(one.Gold[^1][0] > 0);
            Assert.Equal(0, one.Clicks.Skip(1).Sum());                                // the others are bots
        }

        [Fact]
        public void Wrong_words_are_answered_with_the_right_ones()
        {
            var said = new StringWriter();
            Assert.Equal(2, new PlaytestCommand(said).Run(new[] { "watch", "nobody", "1", "x" }));
            Assert.Contains("alone-regular-jinwoo", said.ToString());
        }
    }
}

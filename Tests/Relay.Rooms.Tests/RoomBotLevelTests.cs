using Relay.Rooms;

namespace Relay.Rooms.Tests
{
    public class RoomBotLevelTests
    {
        private static RoomOutcome Set(Table table, char player, string? level) =>
            table.Send(player, new RoomRequest(table.NewId(), table.See(player).Revision, RoomAction.SetBotLevel, BotLevel: level)).Outcome;

        /// <summary>The leader chooses, everybody sees it, and it is still there for the next match.</summary>
        [Fact]
        public void The_leader_chooses_and_everybody_sees_it()
        {
            var table = Table.With("abc");
            Assert.All("abc", p => Assert.Equal("regular", table.See(p).BotLevel));

            long before = table.See('b').Revision;
            Assert.Equal(RoomOutcome.Done, Set(table, 'a', "strong"));
            Assert.All("abc", p => Assert.Equal("strong", table.See(p).BotLevel));
            Assert.True(table.See('b').Revision > before); // or his window would not be told

            // Once more the same is no news.
            before = table.See('b').Revision;
            Assert.Equal(RoomOutcome.Done, Set(table, 'a', "strong"));
            Assert.Equal(before, table.See('b').Revision);

            Assert.Equal(RoomOutcome.OnlyTheLeader, Set(table, 'b', "beginner"));
            Assert.Equal("strong", table.See('a').BotLevel);

            // Who comes later sees it too, and it does not go with the leader who chose it.
            Assert.Equal(RoomOutcome.Done, table.Join('d', table.See('a').Code).Outcome);
            Assert.Equal("strong", table.See('d').BotLevel);
            table.Do('a', RoomAction.Leave);
            Assert.Equal("strong", table.See('b').BotLevel);
            Assert.Equal(RoomOutcome.Done, Set(table, 'b', "beginner"));
            Assert.Equal("beginner", table.See('c').BotLevel);
        }

        [Fact]
        public void Only_before_the_match()
        {
            var table = Table.With("ab");
            Assert.Equal(RoomOutcome.Done, Set(table, 'a', "beginner"));
            table.Do('a', RoomAction.FillWithBots);

            table.Do('a', RoomAction.StartCheck);
            Refused(RoomPhase.ReadyCheck);
            table.Do('b', RoomAction.Accept);
            Refused(RoomPhase.Picking);
            table.Do('a', RoomAction.LockHero, hero: "braum");
            table.Do('b', RoomAction.LockHero, hero: "kite");
            Refused(RoomPhase.Loading);
            var plan = Assert.Single(table.Book.Matches);
            Assert.Equal("beginner", plan.BotLevel);
            foreach (char player in "ab") Assert.True(table.Book.Loaded(plan.MatchId, Table.Id(player), table.Now));
            Refused(RoomPhase.Playing);
            Assert.True(table.Book.Ended(plan.MatchId, RoomSide.West, table.Now));
            Refused(RoomPhase.Results);

            table.All("ab", RoomAction.PlayAgain);
            Assert.Equal((RoomPhase.Open, "beginner"), (table.See('b').Phase, table.See('b').BotLevel));
            Assert.Equal(RoomOutcome.Done, Set(table, 'a', "strong"));

            void Refused(RoomPhase phase)
            {
                Assert.Equal(phase, table.See('a').Phase);
                Assert.Equal(RoomOutcome.NotNow, Set(table, 'a', "strong"));
                Assert.All("ab", p => Assert.Equal("beginner", table.See(p).BotLevel));
            }
        }

        /// <summary>A level that this service does not have gets a word and changes nothing. A new one is one more name on the list.</summary>
        [Fact]
        public void An_unknown_level_is_refused_with_a_word()
        {
            var table = Table.With("a");
            foreach (string? level in new[] { null, "", "unfair", "Strong", " strong", "exact", new string('x', 1500) })
            {
                Assert.Equal(RoomOutcome.NoSuchBotLevel, Set(table, 'a', level));
                Assert.Equal("regular", table.See('a').BotLevel);
            }

            var more = Table.With("a", new RoomSettings { BotLevels = new[] { "beginner", "easy", "regular" }, BotLevel = "beginner" });
            Assert.Equal("beginner", more.See('a').BotLevel);
            Assert.Equal(RoomOutcome.Done, Set(more, 'a', "easy"));
            Assert.Equal("easy", more.See('a').BotLevel);
            Assert.Equal(RoomOutcome.NoSuchBotLevel, Set(more, 'a', "strong"));

            // A service that starts with a level it does not have would break every match.
            Assert.Throws<ArgumentException>(() => new Table(new RoomSettings { BotLevel = "unfair" }));
        }
    }
}

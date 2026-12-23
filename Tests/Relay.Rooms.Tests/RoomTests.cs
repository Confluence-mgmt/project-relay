using System.Text.Json;
using System.Text.RegularExpressions;
using Relay.Rooms;

namespace Relay.Rooms.Tests
{
    public class RoomTests
    {
        private const string Six = "abcdef";

        /// <summary>Who sits where: players by their number in the room, a bot as B, nobody as a dot.</summary>
        private static string Seats(RoomView view) => string.Concat(view.Seats.Select(s => s.Kind == SeatKind.Bot ? "B" : s.Kind == SeatKind.Empty ? "." : s.Guest.ToString()));

        [Fact]
        public void From_code_to_full()
        {
            var table = new Table(new RoomSettings { MovePauseMs = 0, RefusedPauseMs = 0 });
            var opened = table.Open('a');
            var room = opened.Room!;
            Assert.Equal((RoomOutcome.Done, RoomPhase.Open, 0, 0, "1....."), (opened.Outcome, room.Phase, room.YourSeat, room.LeaderSeat, Seats(room)));
            Assert.Matches($"^[{RoomBook.CodeLetters}]{{6}}$", room.Code);
            Assert.Equal(new[] { "West Solo", "West Jungle", "West Carry", "East Solo", "East Jungle", "East Carry" }, room.Seats.Select(s => $"{s.Side} {s.Role}"));

            // The code as people write it. A wrong one, and nobody can be in two rooms.
            Assert.Equal(RoomOutcome.Done, table.Join('b', $" {room.Code[..3].ToLowerInvariant()}-{room.Code[3..]} ").Outcome);
            Assert.Equal(RoomOutcome.NoSuchCode, table.Join('c', "AAAAAA").Outcome);
            Assert.Equal(RoomOutcome.InAnotherRoom, table.Open('b').Outcome);
            string elsewhere = table.Open('z').Room!.Code;
            Assert.NotEqual(room.Code, elsewhere);
            Assert.Equal(RoomOutcome.InAnotherRoom, table.Join('b', elsewhere).Outcome);
            Assert.Equal(RoomOutcome.Done, table.Join('b', room.Code).Outcome); // he is in it already
            Assert.Equal("12....", Seats(table.See('a')));

            // A free seat is taken at once, that of a friend only when he agrees.
            Assert.Equal(RoomOutcome.Done, table.Do('b', RoomAction.TakeSeat, 4));
            Assert.Equal(RoomOutcome.SeatIsTaken, table.Do('b', RoomAction.TakeSeat, 0));
            Assert.Equal(RoomOutcome.NobodyThere, table.Do('b', RoomAction.AskSwap, 1));
            Assert.Equal(RoomOutcome.Done, table.Do('b', RoomAction.AskSwap, 0));
            Assert.Equal((4, 0), Assert.Single(table.See('a').Swaps.Select(s => (s.FromSeat, s.ToSeat))));
            Assert.Equal("1...2.", Seats(table.See('a')));
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.AcceptSwap, 4));
            Assert.Equal(("2...1.", 4), (Seats(table.See('a')), table.See('a').LeaderSeat));
            Assert.Empty(table.See('a').Swaps);
            // Refused, forgotten after 15 seconds, and asked by both, which is an agreement.
            table.Do('b', RoomAction.AskSwap, 4);
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.RefuseSwap, 0));
            Assert.Empty(table.See('b').Swaps);
            table.Do('b', RoomAction.AskSwap, 4);
            Assert.Single(table.Wait(14_000, "abz").See('a').Swaps);
            Assert.Empty(table.Wait(1_000, "abz").See('a').Swaps);
            Assert.Equal(RoomOutcome.NobodyThere, table.Do('a', RoomAction.AcceptSwap, 0));
            table.Do('b', RoomAction.AskSwap, 4);
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.AskSwap, 0));
            Assert.Equal("1...2.", Seats(table.See('a')));

            // Only the leader has bots and may take someone out. A friend goes before a bot.
            Assert.Equal(RoomOutcome.OnlyTheLeader, table.Do('b', RoomAction.FillWithBots));
            Assert.Equal(RoomOutcome.SeatsAreEmpty, table.Do('a', RoomAction.StartCheck));
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.AddBot, 5));
            Assert.Equal(RoomOutcome.SeatIsTaken, table.Do('a', RoomAction.AddBot, 5));
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.FillWithBots));
            Assert.Equal("1BBB2B", Seats(table.See('a')));
            table.Do('b', RoomAction.TakeSeat, 5); // and the bot goes where he was
            Assert.Equal("1BBBB2", Seats(table.See('a')));
            foreach (char player in "cdef") Assert.Equal(RoomOutcome.Done, table.Join(player, room.Code).Outcome);
            Assert.Equal("134562", Seats(table.See('a')));
            Assert.Equal(RoomOutcome.RoomIsFull, table.Join('g', room.Code).Outcome);
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.TakeOut, guest: 3));
            Assert.Equal((null, RoomGoodbye.Removed), (table.Look('c').Room, table.Look('c').Goodbye));
            Assert.Equal(RoomOutcome.LeaderSaidNo, table.Join('c', room.Code).Outcome);
            Assert.Equal(RoomOutcome.NotInARoom, table.Send('c', new RoomRequest(table.NewId(), 1, RoomAction.TakeSeat, 1)).Outcome);

            // Without the leader whoever was here longest leads.
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.Leave));
            Assert.Equal((5, "..4562"), (table.See('b').LeaderSeat, Seats(table.See('b'))));
            Assert.Equal(RoomGoodbye.Left, table.Look('a').Goodbye);

            var old = Table.With("abc");
            old.Do('b', RoomAction.TakeSeat, 3);
            old.Do('a', RoomAction.Leave);
            Assert.Equal((3, "..32.."), (old.See('c').LeaderSeat, Seats(old.See('c'))));
            old = Table.With("abc");
            old.Do('b', RoomAction.TakeSeat, 1);
            old.Do('a', RoomAction.Leave);
            Assert.Equal(1, old.See('c').LeaderSeat);

            // A client that is silent for a minute is gone. Nobody left: no room, and its code does not work any more.
            table.Wait(59_000, "bdef");
            Assert.Equal("..4562", Seats(table.See('b')));
            table.Wait(60_000, "bde");
            Assert.Equal("..45.2", Seats(table.See('b')));
            Assert.Equal(RoomGoodbye.NotHeardOf, table.Look('f').Goodbye);
            foreach (char player in "bde") table.Do(player, RoomAction.Leave);
            Assert.Equal(RoomOutcome.NoSuchCode, table.Join('f', room.Code).Outcome);
            Assert.Equal(0, table.Wait(61_000).Book.RoomCount);

            // People who only sit there for an hour do not keep it for ever.
            table.Open('a');
            Assert.Equal(RoomPhase.Open, table.Wait(3_599_000, "a").See('a').Phase);
            Assert.Equal(RoomGoodbye.RoomExpired, table.Wait(2_000, "a").Look('a').Goodbye);
        }

        [Fact]
        public void Two_matches_in_a_row()
        {
            var table = Table.With(Six);
            string code = table.See('a').Code;

            // One says no, and it is open again. One says nothing, and it is after 20 seconds.
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.StartCheck));
            Assert.Equal((RoomPhase.ReadyCheck, table.Now + 20_000), (table.See('b').Phase, table.See('b').EndsAtMs));
            Assert.Equal(new[] { true, false, false, false, false, false }, table.See('b').Seats.Select(s => s.HasSaidYes));
            table.Do('c', RoomAction.Decline);
            Assert.Equal((RoomPhase.Open, RoomNote.Declined, 2), (table.See('a').Phase, table.See('a').Note, Assert.Single(table.See('a').NoteSeats)));
            table.Do('a', RoomAction.StartCheck);
            table.All("bcde", RoomAction.Accept);
            Assert.Equal(RoomPhase.ReadyCheck, table.Wait(19_999, Six).See('a').Phase);
            table.Wait(1, Six);
            Assert.Equal((RoomPhase.Open, RoomNote.NotAllReady, 5), (table.See('a').Phase, table.See('a').Note, Assert.Single(table.See('a').NoteSeats)));
            Assert.All(table.See('a').Seats, s => Assert.False(s.HasSaidYes));
            table.Do('a', RoomAction.StartCheck);
            table.All("bcdef", RoomAction.Accept);
            Assert.Equal((RoomPhase.Picking, table.Now + 35_000), (table.See('a').Phase, table.See('a').EndsAtMs));

            // The own side sees what one looks at. Two may look at the same, only one can lock it, and that is final.
            Assert.Equal(RoomOutcome.NoSuchHero, table.Do('a', RoomAction.LockHero, hero: "zed"));
            table.Do('a', RoomAction.PreviewHero, hero: "jinwoo");
            table.Do('b', RoomAction.PreviewHero, hero: "jinwoo");
            Assert.Equal(new[] { "jinwoo", "jinwoo", null, null, null, null }, table.See('c').Seats.Select(s => s.Hero));
            Assert.All(table.See('d').Seats, s => Assert.Null(s.Hero));
            // The other side does not even notice that somebody is looking. That he has locked it may see.
            string before = Table.Text(table.See('d'));
            table.Do('c', RoomAction.PreviewHero, hero: "vex");
            Assert.Equal(before, Table.Text(table.See('d')));
            Assert.Contains("vex", Table.Text(table.See('a')));
            Assert.Equal(RoomOutcome.Done, table.Do('b', RoomAction.LockHero, hero: "jinwoo"));
            Assert.Null(table.See('a').Seats[0].Hero);
            Assert.Equal(RoomOutcome.HeroIsTaken, table.Do('a', RoomAction.LockHero, hero: "jinwoo"));
            Assert.Equal(RoomOutcome.NotNow, table.Do('b', RoomAction.LockHero, hero: "vex"));
            // The other side may have him too, and nobody learns that he already has.
            Assert.Equal(RoomOutcome.Done, table.Do('e', RoomAction.LockHero, hero: "jinwoo"));
            Assert.Equal((true, null), (table.See('a').Seats[4].HasLocked, table.See('a').Seats[4].Hero));
            Assert.Empty(table.Book.Matches);

            // Time is up. c was looking at sable and gets her, a wanted nothing and gets the one for his seat. The other solo is left for d.
            table.Do('c', RoomAction.PreviewHero, hero: "sable");
            table.Wait(35_000, Six);
            string[] heroes = { "braum", "jinwoo", "sable", "braum", "jinwoo", "kite" };
            Assert.Equal((RoomPhase.Loading, table.Now + 60_000), (table.See('a').Phase, table.See('a').EndsAtMs));
            foreach (char player in Six) Assert.Equal(heroes, table.See(player).Seats.Select(s => s.Hero));
            var plan = Assert.Single(table.Book.Matches);
            Assert.Equal(Six.Select((p, i) => new PlannedSeat(i, Table.Id(p), heroes[i])), plan.Seats);
            Assert.Equal(plan.MatchId, table.See('f').MatchId);
            Assert.Equal(RoomOutcome.MatchIsRunning, table.Join('g', code).Outcome);

            // Nobody plays before all six have loaded.
            foreach (char player in "abcde") Assert.True(table.Book.Loaded(plan.MatchId, Table.Id(player), table.Now));
            Assert.False(table.Book.Loaded(plan.MatchId, Table.Id('g'), table.Now));
            Assert.False(table.Book.Loaded(plan.MatchId + 1, Table.Id('f'), table.Now));
            Assert.Equal(RoomPhase.Loading, table.See('a').Phase);
            Assert.True(table.Book.Loaded(plan.MatchId, Table.Id('f'), table.Now));
            Assert.Equal(RoomPhase.Playing, table.See('a').Phase);

            // Whoever leaves the match keeps his seat, cannot go elsewhere, and comes back with the code. f stays away.
            table.Do('b', RoomAction.Leave);
            table.Do('f', RoomAction.Leave);
            Assert.Equal((true, 1), (table.See('b').Seats[1].IsAway, table.See('b').YourSeat));
            Assert.Equal(RoomOutcome.InAnotherRoom, table.Open('b').Outcome);
            Assert.Equal(RoomOutcome.Done, table.Join('b', code).Outcome);
            Assert.False(table.See('a').Seats[1].IsAway);

            // Silent for 13 minutes, as in a real match. The result counts once and cannot be changed.
            table.Wait(780_000);
            Assert.True(table.Book.Ended(plan.MatchId, RoomSide.East, table.Now));
            Assert.True(table.Book.Ended(plan.MatchId, RoomSide.East, table.Now));
            Assert.False(table.Book.Ended(plan.MatchId, RoomSide.West, table.Now));
            var results = table.See('a');
            Assert.Equal((RoomPhase.Results, RoomSide.East, plan.MatchId, "12345."), (results.Phase, results.Winner, results.MatchId, Seats(results)));
            Assert.Equal(heroes[..5], results.Seats.Take(5).Select(s => s.Hero));
            Assert.Equal(RoomGoodbye.Left, table.Look('f').Goodbye);

            // Four want to go on, one says nothing for two minutes. The room opens with nothing left of the first match.
            table.All("abcd", RoomAction.PlayAgain);
            Assert.Equal(RoomPhase.Results, table.Wait(119_000, "abcde").See('a').Phase);
            table.Wait(1_000, "abcde");
            Assert.Equal(RoomGoodbye.DidNotStay, table.Look('e').Goodbye);
            var again = table.See('a');
            Assert.Equal((RoomPhase.Open, "1234..", code), (again.Phase, Seats(again), again.Code));
            Assert.All(again.Seats, s => Assert.Equal((null, false, false), (s.Hero, s.HasLocked, s.HasSaidYes)));

            // Sides are swapped, a new friend and a bot fill it, and it all goes once more.
            table.Do('a', RoomAction.AskSwap, 3);
            Assert.Equal(RoomOutcome.Done, table.Do('d', RoomAction.AcceptSwap, 0));
            Assert.Equal(RoomOutcome.Done, table.Join('g', code).Outcome);
            table.Do('a', RoomAction.FillWithBots);
            Assert.Equal("42317B", Seats(table.See('a')));
            table.Do('a', RoomAction.StartCheck);
            table.All("bcdg", RoomAction.Accept);
            Assert.All(table.See('a').Seats, s => Assert.Equal((null, false), (s.Hero, s.HasLocked)));
            // The bots pick last, so g gets kite, and they do not hold up anyone.
            foreach (var (player, hero) in new[] { ('a', "vex"), ('b', "vex"), ('c', "kite"), ('d', "mira"), ('g', "kite") }) Assert.Equal(RoomOutcome.Done, table.Do(player, RoomAction.LockHero, hero: hero));
            var second = Assert.Single(table.Book.Matches);
            Assert.NotEqual(plan.MatchId, second.MatchId);
            Assert.Equal(new PlannedSeat(5, null, "mira"), second.Seats[5]);
            Assert.False(table.Book.Ended(plan.MatchId, RoomSide.East, table.Now)); // the old one is long over
            foreach (char player in "abcdg") table.Book.Loaded(second.MatchId, Table.Id(player), table.Now);
            Assert.True(table.Book.Ended(second.MatchId, null, table.Now));
            Assert.Equal((RoomPhase.Results, null, second.MatchId), (table.See('g').Phase, table.See('g').Winner, table.See('g').MatchId));
            table.All("abcdg", RoomAction.PlayAgain);
            Assert.Equal((RoomPhase.Open, "42317B"), (table.See('a').Phase, Seats(table.See('a'))));
        }

        [Fact]
        public void One_player_starts_with_five_bots()
        {
            var table = Table.With("a");
            table.Do('a', RoomAction.FillWithBots);
            table.Do('a', RoomAction.StartCheck);
            Assert.Equal(RoomPhase.Picking, table.See('a').Phase); // there is nobody to wait for
            table.Do('a', RoomAction.LockHero, hero: "kite");
            var plan = Assert.Single(table.Book.Matches);
            Assert.Equal(new[] { "kite", "jinwoo", "mira", "braum", "jinwoo", "kite" }, plan.Seats.Select(s => s.Hero));
            Assert.Equal(Table.Id('a'), Assert.Single(plan.Seats, s => s.Player != null).Player);
            table.Book.Loaded(plan.MatchId, Table.Id('a'), table.Now);
            Assert.Equal(RoomPhase.Playing, table.See('a').Phase);
        }

        /// <summary>However a match fails to happen, the others stay together in their seats.</summary>
        [Fact]
        public void Nobody_is_stuck_when_it_goes_wrong()
        {
            Table Until(RoomPhase phase)
            {
                var table = Table.With(Six);
                table.Do('a', RoomAction.StartCheck);
                if (phase == RoomPhase.ReadyCheck) return table;
                table.All("bcdef", RoomAction.Accept);
                if (phase == RoomPhase.Picking) return table;
                table.Wait(35_000, Six);
                ulong match = table.Book.Matches[0].MatchId;
                foreach (char player in phase == RoomPhase.Loading ? "ab" : Six) table.Book.Loaded(match, Table.Id(player), table.Now);
                Assert.Equal(phase, table.See('a').Phase);
                return table;
            }

            foreach (var phase in new[] { RoomPhase.ReadyCheck, RoomPhase.Picking, RoomPhase.Loading })
            {
                var table = Until(phase);
                table.Do('b', RoomAction.Leave);
                var left = table.See('a');
                Assert.Equal((RoomPhase.Open, RoomNote.SomeoneLeft, "1.3456", null), (left.Phase, left.Note, Seats(left), left.MatchId));
                Assert.Equal(1, Assert.Single(left.NoteSeats));
                Assert.All(left.Seats, s => Assert.Null(s.Hero));
                Assert.Empty(table.Book.Matches);
            }

            var loading = Until(RoomPhase.Loading).Wait(60_000, Six);
            Assert.Equal((RoomPhase.Open, RoomNote.NotAllLoaded), (loading.See('a').Phase, loading.See('a').Note));
            Assert.Equal(new[] { 2, 3, 4, 5 }, loading.See('a').NoteSeats);

            // The match server is gone, and says so, or not even that.
            var broken = Until(RoomPhase.Playing);
            broken.Do('c', RoomAction.Leave);
            Assert.True(broken.Book.Void(1, broken.Now));
            Assert.False(broken.Book.Ended(1, RoomSide.West, broken.Now));
            Assert.Equal((RoomPhase.Open, RoomNote.MatchWasVoid, "12.456"), (broken.See('a').Phase, broken.See('a').Note, Seats(broken.See('a'))));
            var silent = Until(RoomPhase.Playing).Wait(3_600_000, "a");
            Assert.Equal((RoomPhase.Open, RoomNote.MatchWasVoid), (silent.See('a').Phase, silent.See('a').Note));

            // All of them leave: the match goes on without them, and after it nothing is left.
            var empty = Until(RoomPhase.Playing);
            empty.All(Six, RoomAction.Leave);
            Assert.True(empty.Book.Ended(1, RoomSide.West, empty.Now));
            Assert.Equal(0, empty.Book.RoomCount);
        }

        [Fact]
        public void A_press_does_nothing_twice_and_nothing_late()
        {
            var table = Table.With("ab");
            var press = new RoomRequest(table.NewId(), table.See('b').Revision, RoomAction.TakeSeat, 3);
            Assert.Equal(RoomOutcome.Done, table.Send('b', press).Outcome);
            table.Wait(1_000);
            table.Do('b', RoomAction.TakeSeat, 5);
            // The first one again, late. It is answered as before, and he stays where he is now.
            var twice = table.Send('b', press);
            Assert.Equal((RoomOutcome.Done, 5), (twice.Outcome, twice.Room!.YourSeat));
            Assert.Equal(RoomOutcome.IdUsedTwice, table.Send('b', press with { Seat = 4 }).Outcome);
            // The same with a new ID: what he saw then is not true any more. Nor can he know what comes.
            Assert.Equal(RoomOutcome.Outdated, table.Send('b', press with { Id = table.NewId() }).Outcome);
            Assert.Equal(RoomOutcome.Outdated, table.Send('b', press with { Id = table.NewId(), Expects = table.See('b').Revision + 1 }).Outcome);
            Assert.Equal(5, table.See('b').YourSeat);

            // Opening twice is one room, joining twice one seat.
            Guid opens = table.NewId(), joins = table.NewId();
            string code = table.Book.Open(Table.Id('x'), opens, table.Now).Room!.Code;
            Assert.Equal(code, table.Book.Open(Table.Id('x'), opens, table.Now).Room!.Code);
            Assert.Equal(2, table.Book.RoomCount);
            for (int i = 0; i < 2; i++) Assert.Equal("12....", Seats(table.Book.Join(Table.Id('y'), joins, code, table.Now).Room!));
            // The ID belongs to him. Another player may have the same one by accident.
            Assert.Equal("123...", Seats(table.Book.Join(Table.Id('z'), joins, code, table.Now).Room!));

            // Six say yes with the same picture on their screens, and none of them has to do it again.
            table = Table.With(Six);
            table.Do('a', RoomAction.StartCheck);
            long seen = table.See('b').Revision;
            foreach (char player in "bcdef") Assert.Equal(RoomOutcome.Done, table.Send(player, new RoomRequest(table.NewId(), seen, RoomAction.Accept)).Outcome);
            // But a yes to this check is none to the next one.
            table.Do('b', RoomAction.Leave);
            table.Do('a', RoomAction.FillWithBots);
            table.Do('a', RoomAction.StartCheck);
            Assert.Equal(RoomOutcome.Outdated, table.Send('c', new RoomRequest(table.NewId(), seen, RoomAction.Accept)).Outcome);
            // A late "leave" of someone who has come back since does not throw him out.
            table.Wait(1_000);
            var leave = new RoomRequest(table.NewId(), table.See('f').Revision, RoomAction.Leave);
            string back = table.See('a').Code;
            table.Do('f', RoomAction.Leave);
            table.Join('f', back);
            Assert.Equal(RoomOutcome.Outdated, table.Send('f', leave).Outcome);
        }

        [Fact]
        public void Codes_cannot_be_guessed_and_lead_to_no_stranger()
        {
            var table = Table.With("a");
            string code = table.See('a').Code;
            for (int i = 0; i < 10; i++) Assert.Equal(RoomOutcome.NoSuchCode, table.Join('x', new string('C', i)).Outcome);
            Assert.Equal(RoomOutcome.TooManyTries, table.Join('x', code).Outcome);
            Assert.Equal(RoomOutcome.Done, table.Wait(60_000, "a").Join('x', code).Outcome);

            // The code of a closed room rests for an hour, even if chance brings it again.
            var stubborn = new Stubborn();
            var book = new RoomBook(new RoomSettings(), stubborn);
            string first = book.Open(Table.Id('a'), Guid.NewGuid(), 0).Room!.Code;
            book.Do(Table.Id('a'), new RoomRequest(Guid.NewGuid(), 1, RoomAction.Leave), 0);
            Assert.Equal(0, book.RoomCount);
            Assert.NotEqual(first, book.Open(Table.Id('b'), Guid.NewGuid(), 1).Room!.Code);
            Assert.Throws<ArgumentException>(() => new RoomBook(new RoomSettings { Heroes = new[] { new RoomHero("a", RoomRole.Solo), new RoomHero("b", RoomRole.Solo) } }, stubborn));
        }

        /// <summary>The same number again and again, and then the next one.</summary>
        private sealed class Stubborn : IRoomChance
        {
            private int _calls;
            public int Below(int limit) => _calls++ / 12 % limit;
            public ulong NewMatchId() => 1;
        }

        /// <summary>One who hops from seat to seat, asks without end and comes back after every goodbye cannot keep five others from playing.</summary>
        [Fact]
        public void Nobody_can_hold_up_the_others()
        {
            var table = Table.With("abcde");
            string code = table.See('a').Code;
            // Not more than one move in a second.
            Assert.Equal(RoomOutcome.Done, table.Do('e', RoomAction.TakeSeat, 5));
            Assert.Equal(RoomOutcome.TooSoon, table.Do('e', RoomAction.TakeSeat, 4));
            Assert.Equal(RoomOutcome.Done, table.Wait(1_000).Do('e', RoomAction.TakeSeat, 4));

            // Whoever said no is not asked again by the same one for half a minute. He may ask himself, and others may.
            table.Wait(1_000).Do('e', RoomAction.AskSwap, 1);
            table.Do('b', RoomAction.RefuseSwap, 4);
            Assert.Equal(RoomOutcome.TooSoon, table.Wait(29_999, "abcde").Do('e', RoomAction.AskSwap, 1));
            Assert.Equal(RoomOutcome.Done, table.Do('c', RoomAction.AskSwap, 1));
            Assert.Equal(RoomOutcome.Done, table.Wait(1).Do('e', RoomAction.AskSwap, 1));

            // The leader presses with what he saw before the last hop. To start, and to take him out, wherever he sits by now.
            table.Do('a', RoomAction.FillWithBots);
            long seen = table.See('a').Revision;
            table.Wait(1_000).Do('e', RoomAction.TakeSeat, 5);
            Assert.Equal(RoomOutcome.Done, table.Send('a', new RoomRequest(table.NewId(), seen, RoomAction.StartCheck)).Outcome);
            table.Do('e', RoomAction.Decline);
            seen = table.See('a').Revision;
            table.Wait(1_000).Do('e', RoomAction.TakeSeat, 4);
            Assert.Equal(RoomOutcome.SeatIsTaken, table.Do('a', RoomAction.ClearSeat, 4)); // that is for bots
            Assert.Equal(RoomOutcome.NobodyThere, table.Do('a', RoomAction.TakeOut, guest: 1)); // not himself
            Assert.Equal(RoomOutcome.NobodyThere, table.Do('a', RoomAction.TakeOut, guest: 9));
            Assert.Equal(RoomOutcome.OnlyTheLeader, table.Do('b', RoomAction.TakeOut, guest: 5));
            Assert.Equal(RoomOutcome.Done, table.Send('a', new RoomRequest(table.NewId(), seen, RoomAction.TakeOut, Guest: 5)).Outcome);
            for (int i = 0; i < 100; i++) Assert.Equal((RoomOutcome.LeaderSaidNo, null), (table.Join('e', code).Outcome, table.Look('e').Room));

            // Only the leader knows whom he took out, and only he can let him come back. He is the same number then.
            Assert.Equal((5, 0), (Assert.Single(table.See('a').TakenOut), table.See('b').TakenOut.Count));
            Assert.Equal(RoomOutcome.OnlyTheLeader, table.Do('b', RoomAction.LetBackIn, guest: 5));
            Assert.Equal(RoomOutcome.NobodyThere, table.Do('a', RoomAction.LetBackIn, guest: 2));
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.LetBackIn, guest: 5));
            Assert.Equal(RoomOutcome.Done, table.Join('e', code).Outcome);
            Assert.Equal(5, table.See('e').Seats[table.See('e').YourSeat].Guest);
            // Also in the moment in which he is out by himself.
            table.Do('e', RoomAction.Leave);
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.TakeOut, guest: 5));
            Assert.Equal(RoomOutcome.LeaderSaidNo, table.Join('e', code).Outcome);
            Assert.Equal(RoomOutcome.NoSuchAction, table.Do('b', (RoomAction)99));
            Assert.Equal(RoomOutcome.NoSuchAction, table.Do('b', (RoomAction)(-1)));
        }

        [Fact]
        public void A_leader_who_is_asleep_leads_no_more()
        {
            var table = Table.With("abc");
            Assert.Null(table.Wait(89_999, "abc").See('b').LeaderPassesAtMs);
            Assert.Equal((0, table.Now + 30_001), (table.See('b').LeaderSeat, table.Wait(1, "abc").See('b').LeaderPassesAtMs));
            // He is there: any press will do, also one for just that.
            Assert.Equal(RoomOutcome.OnlyTheLeader, table.Do('b', RoomAction.StillHere));
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.StillHere));
            Assert.Null(table.See('b').LeaderPassesAtMs);
            Assert.Equal(0, table.Wait(119_999, "abc").See('b').LeaderSeat);
            // To the next, and round again, so that it finds whoever is awake.
            Assert.Equal((1, null), (table.Wait(1, "abc").See('b').LeaderSeat, table.See('b').LeaderPassesAtMs));
            Assert.Equal(2, table.Wait(120_000, "abc").See('b').LeaderSeat);
            Assert.Equal(0, table.Wait(120_000, "abc").See('b').LeaderSeat);
            Assert.Equal(RoomOutcome.OnlyTheLeader, table.Do('c', RoomAction.FillWithBots));
            // It keeps nobody's room alive: an hour without a press is an hour.
            Assert.Equal(RoomGoodbye.RoomExpired, table.Wait(3_600_000, "abc").Look('a').Goodbye);

            // Who waits alone for his friends is never asked, and has his full time when the first one comes.
            table = Table.With("a");
            string code = table.Wait(600_000, "a").See('a').Code;
            table.Join('b', code);
            Assert.Null(table.Wait(89_000, "ab").See('a').LeaderPassesAtMs);
            Assert.NotNull(table.Wait(1_000, "ab").See('a').LeaderPassesAtMs);
            table.Do('b', RoomAction.Leave);
            Assert.Null(table.See('a').LeaderPassesAtMs);

            // And he leads: also when he has waited far longer than a leader of others may do nothing.
            table.Wait(600_000, "a").Join('c', code);
            Assert.Equal(0, table.See('c').LeaderSeat);
            Assert.Equal(0, table.Wait(119_999, "ac").See('c').LeaderSeat);
        }

        /// <summary>Who leads because the leader fell asleep has it only until he wakes up.</summary>
        [Fact]
        public void A_leader_who_wakes_up_leads_again()
        {
            var table = Table.With("abc");
            table.Wait(120_000, "abc");
            Assert.Equal(1, table.See('c').LeaderSeat);
            Assert.Equal(RoomOutcome.Done, table.Do('b', RoomAction.FillWithBots));
            // It is his room: nobody takes him out meanwhile, also not the one after the next. Others they can.
            Assert.Equal(RoomOutcome.NotNow, table.Do('b', RoomAction.TakeOut, guest: 1));
            table.Wait(120_000, "abc");
            Assert.Equal(2, table.See('a').LeaderSeat);
            Assert.Equal(RoomOutcome.NotNow, table.Do('c', RoomAction.TakeOut, guest: 1));
            Assert.Equal(RoomOutcome.Done, table.Do('c', RoomAction.TakeOut, guest: 2));

            // Looking is not pressing. Any press is, and it counts as one of the leader already.
            Assert.Equal(2, table.See('a').LeaderSeat);
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.ClearSeat, 5));
            Assert.Equal((0, null), (table.See('c').LeaderSeat, table.See('c').LeaderPassesAtMs));
            Assert.Equal(RoomOutcome.OnlyTheLeader, table.Do('c', RoomAction.FillWithBots));
            Assert.Equal(0, table.Wait(119_999, "ac").See('c').LeaderSeat);
            Assert.Equal(2, table.Wait(1, "ac").See('c').LeaderSeat);

            // Whoever has it for a while goes: it is his again. He goes himself: then it is no loan any more.
            table.Do('c', RoomAction.Leave);
            Assert.Equal(0, table.See('a').LeaderSeat);
            table = Table.With("abc");
            string code = table.See('a').Code;
            table.Wait(240_000, "abc");
            table.Do('a', RoomAction.Leave);
            Assert.Equal(2, table.See('b').LeaderSeat);
            table.Join('a', code);
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.TakeSeat, 4));
            Assert.Equal(2, table.See('a').LeaderSeat);
            Assert.Equal(RoomOutcome.Done, table.Do('c', RoomAction.TakeOut, guest: 1));
            // Now it is hers, although b is here longer. When the one who has it for a while goes, she has it again and not b.
            table.Join('d', code);
            table.Wait(120_000, "bcd");
            Assert.Equal(0, table.See('b').LeaderSeat);
            table.Do('d', RoomAction.Leave);
            Assert.Equal(RoomOutcome.Done, table.Do('c', RoomAction.StillHere));
            Assert.Equal(2, table.See('b').LeaderSeat);
        }

        [Fact]
        public void Whoever_leads_next_has_his_full_time()
        {
            var table = Table.With("abc");
            table.Wait(110_000, "abc").Do('a', RoomAction.Leave);
            Assert.Equal((1, null), (table.See('b').LeaderSeat, table.See('b').LeaderPassesAtMs));
            Assert.Null(table.Wait(89_999, "bc").See('b').LeaderPassesAtMs);
            Assert.Equal(1, table.Wait(30_000, "bc").See('b').LeaderSeat);
            Assert.Equal(2, table.Wait(1, "bc").See('b').LeaderSeat);
        }

        /// <summary>He had loaded and is gone again. The room waits for him and no longer than for anybody else.</summary>
        [Fact]
        public void Whoever_drops_out_while_loading_is_missing_again()
        {
            var table = Table.With("ab");
            table.Do('a', RoomAction.FillWithBots);
            table.Do('a', RoomAction.StartCheck);
            table.Do('b', RoomAction.Accept);
            table.Wait(35_000, "ab");
            ulong match = table.See('a').MatchId!.Value;
            Assert.True(table.Book.Loaded(match, Table.Id('a'), table.Now));
            Assert.True(table.Book.NotLoaded(match, Table.Id('a'), table.Now));
            Assert.False(table.Book.NotLoaded(match, Table.Id('x'), table.Now));
            Assert.True(table.Book.Loaded(match, Table.Id('b'), table.Now));
            Assert.Equal(RoomPhase.Loading, table.Wait(59_999, "ab").See('b').Phase);
            table.Wait(1, "ab");
            Assert.Equal((RoomPhase.Open, RoomNote.NotAllLoaded, 0), (table.See('b').Phase, table.See('b').Note, Assert.Single(table.See('b').NoteSeats)));
            Assert.False(table.Book.NotLoaded(match, Table.Id('b'), table.Now));
        }

        [Fact]
        public void An_old_take_out_does_not_undo_let_back_in()
        {
            var table = Table.With("ab");
            string code = table.See('a').Code;
            long seen = table.See('a').Revision;
            table.Do('a', RoomAction.TakeOut, guest: 2);
            table.Do('a', RoomAction.LetBackIn, guest: 2);
            table.Join('b', code);
            Assert.Equal(RoomOutcome.Outdated, table.Send('a', new RoomRequest(table.NewId(), seen, RoomAction.TakeOut, Guest: 2)).Outcome);
            Assert.NotNull(table.Look('b').Room);
        }

        [Fact]
        public void A_press_keeps_the_room_for_another_hour()
        {
            var table = Table.With("a");
            table.Wait(3_599_999, "a");
            Assert.Equal(RoomOutcome.Done, table.Do('a', RoomAction.TakeSeat, 3));
            Assert.NotNull(table.Wait(3_599_999, "a").Look('a').Room);
            Assert.Equal(RoomGoodbye.RoomExpired, table.Wait(1, "a").Look('a').Goodbye);
        }

        [Fact]
        public void A_friend_who_comes_during_the_ready_check_replaces_a_bot()
        {
            var table = Table.With("ab");
            table.Do('a', RoomAction.FillWithBots);
            table.Do('a', RoomAction.StartCheck);
            Assert.Equal(RoomPhase.ReadyCheck, table.See('a').Phase);
            Assert.Equal(RoomOutcome.Done, table.Join('c', table.See('a').Code).Outcome);
            var view = table.See('a');
            Assert.Equal((RoomPhase.Open, RoomNote.SomeoneJoined, "123BBB", 2), (view.Phase, view.Note, Seats(view), Assert.Single(view.NoteSeats)));
            Assert.All(view.Seats, s => Assert.False(s.HasSaidYes));
            // Without a bot there is no place, and while heroes are picked it is too late.
            table.Do('a', RoomAction.StartCheck);
            table.All("bc", RoomAction.Accept);
            Assert.Equal((RoomPhase.Picking, RoomOutcome.NotNow), (table.See('a').Phase, table.Join('d', view.Code).Outcome));
            table = Table.With(Six);
            table.Do('a', RoomAction.StartCheck);
            Assert.Equal((RoomOutcome.RoomIsFull, RoomPhase.ReadyCheck), (table.Join('g', table.See('a').Code).Outcome, table.See('a').Phase));
        }

        [Fact]
        public void People_pick_before_bots_when_the_time_is_up()
        {
            // The bot has the first seat and would like braum, but the person in the third one was looking at him. The other one wants nobody and gets the one for the
            // jungle, and only then the bot takes what is left for a solo.
            var table = Table.With("abc", new RoomSettings { MovePauseMs = 0 });
            table.Do('a', RoomAction.TakeSeat, 4);
            table.Do('a', RoomAction.FillWithBots);
            Assert.Equal("B23B1B", Seats(table.See('a')));
            table.Do('a', RoomAction.StartCheck);
            table.All("bc", RoomAction.Accept);
            table.Do('c', RoomAction.PreviewHero, hero: "braum");
            table.Wait(35_000, "abc");
            Assert.Equal(new[] { "sable", "jinwoo", "braum" }, table.See('a').Seats.Take(3).Select(s => s.Hero));

            // With three heroes for three seats the bots take what people leave, also from a seat before theirs.
            var three = new RoomSettings { MovePauseMs = 0, Heroes = new[] { new RoomHero("one", RoomRole.Solo), new RoomHero("two", RoomRole.Solo), new RoomHero("three", RoomRole.Solo) } };
            table = Table.With("ab", three);
            table.Do('b', RoomAction.TakeSeat, 2);
            table.Do('a', RoomAction.TakeSeat, 5);
            table.Do('a', RoomAction.FillWithBots);
            table.Do('a', RoomAction.StartCheck);
            table.All("b", RoomAction.Accept);
            table.Wait(35_000, "ab");
            Assert.Equal(new[] { "two", "three", "one", "two", "three", "one" }, table.See('a').Seats.Select(s => s.Hero));
        }

        [Fact]
        public void An_older_preview_never_wins()
        {
            var table = Table.With(Six);
            table.Do('a', RoomAction.StartCheck);
            table.All("bcdef", RoomAction.Accept);
            long seen = table.See('a').Revision;
            RoomOutcome Preview(string hero, long order) => table.Send('a', new RoomRequest(table.NewId(), seen, RoomAction.PreviewHero, Hero: hero, Order: order)).Outcome;
            Assert.Equal(RoomOutcome.Done, Preview("vex", 2));
            Assert.Equal((RoomOutcome.Outdated, RoomOutcome.Outdated), (Preview("kite", 1), Preview("mira", 2)));
            Assert.Equal("vex", table.See('b').Seats[0].Hero);
            Assert.Equal(RoomOutcome.Done, Preview("kite", 3));

            // In the next match the count begins again: he may have started his game anew.
            table.Wait(35_000, Six);
            table.Book.Void(table.See('a').MatchId!.Value, table.Now);
            table.Do('a', RoomAction.StartCheck);
            table.All("bcdef", RoomAction.Accept);
            seen = table.See('a').Revision;
            Assert.Equal(RoomOutcome.Done, Preview("vex", 1));
        }

        /// <summary>Everything that a number could tell of what the other side does while heroes are picked.</summary>
        [Fact]
        public void The_revision_says_nothing_about_the_other_side()
        {
            (long During, long After) Play(int previews, bool isCancelled)
            {
                var table = Table.With(Six);
                table.Do('a', RoomAction.StartCheck);
                table.All("bcdef", RoomAction.Accept);
                for (int i = 0; i < previews; i++) Assert.Equal(RoomOutcome.Done, table.Do('d', RoomAction.PreviewHero, hero: i % 2 == 0 ? "vex" : "kite"));
                table.Do('e', RoomAction.LockHero, hero: "mira"); // this one everybody sees
                long during = table.See('a').Revision;
                // He cannot find it out by trying either: a number above his own is wrong, whatever the other side has.
                foreach (int more in new[] { 1, 2, 5, 20 })
                    Assert.Equal(RoomOutcome.Outdated, table.Send('a', new RoomRequest(table.NewId(), during + more, RoomAction.LockHero, Hero: "jinwoo")).Outcome);
                Assert.Equal(during + previews, table.See('d').Revision);
                if (isCancelled) table.Do('f', RoomAction.Leave);
                else table.Wait(35_000, Six);
                Assert.Equal(isCancelled ? RoomPhase.Open : RoomPhase.Loading, table.See('a').Phase);
                Assert.Equal(table.See('a').Revision, table.See('d').Revision);
                Assert.True(table.See('d').Revision > during + previews);
                return (during, table.See('a').Revision);
            }
            foreach (bool isCancelled in new[] { true, false }) Assert.Equal(Play(0, isCancelled), Play(25, isCancelled));
        }

        [Fact]
        public void Back_in_the_match_is_back()
        {
            var table = Table.With(Six);
            table.Do('a', RoomAction.StartCheck);
            table.All("bcdef", RoomAction.Accept);
            table.Wait(35_000, Six);
            ulong match = table.Book.Matches[0].MatchId;
            foreach (char player in Six) table.Book.Loaded(match, Table.Id(player), table.Now);
            Assert.False(table.Book.Loaded(match, Table.Id('x'), table.Now)); // a stranger, also while it runs

            // By the code, and straight at the match server. A second "leave" from before does not send him away again.
            foreach (bool byCode in new[] { true, false })
            {
                long seen = table.See('b').Revision;
                table.Do('b', RoomAction.Leave);
                Assert.True(table.See('a').Seats[1].IsAway);
                if (byCode) table.Join('b', table.See('a').Code);
                else Assert.True(table.Book.Loaded(match, Table.Id('b'), table.Now));
                Assert.False(table.See('a').Seats[1].IsAway);
                Assert.Equal(RoomOutcome.Outdated, table.Send('b', new RoomRequest(table.NewId(), seen, RoomAction.Leave)).Outcome);
                Assert.False(table.See('a').Seats[1].IsAway);
            }
            table.Book.Ended(match, RoomSide.West, table.Now);
            Assert.Equal("123456", Seats(table.See('b')));

            // Everybody else wants to play again. When the last one goes, there is nobody to wait for.
            table.All("abcde", RoomAction.PlayAgain);
            Assert.Equal(RoomPhase.Results, table.See('a').Phase);
            table.Do('f', RoomAction.Leave);
            Assert.Equal((RoomPhase.Open, "12345."), (table.See('a').Phase, Seats(table.See('a'))));
        }

        /// <summary>It does not matter how often anyone asks: what is due happens at its own time.</summary>
        [Fact]
        public void Time_passes_the_same_in_small_and_large_steps()
        {
            string Play(int stepMs)
            {
                var table = Table.With("abc", new RoomSettings { SilenceMs = 200_000 });
                table.Do('a', RoomAction.FillWithBots);
                table.Do('b', RoomAction.AskSwap, 0);
                for (int ms = 0; ms < 60_000; ms += stepMs) table.Wait(stepMs);
                table.Do('a', RoomAction.StartCheck);
                table.All("bc", RoomAction.Accept);
                for (int ms = 0; ms < 300_000; ms += stepMs) table.Wait(stepMs);
                return string.Join("\n", "abc".Select(p => Table.Text(table.Look(p))));
            }
            Assert.Equal(Play(60_000), Play(1_000));
            Assert.Equal(Play(60_000), Play(300_000 / 300 * 60));
        }

        // ---- everything at once

        private sealed record Step(int Wait, int Kind, int Player, int Seat, int Hero, int Action, int Other);

        /// <summary>
        /// 100,000 random things by 14 players and match servers: presses of now, of long ago, twice, with an ID of before, in rooms they are not in. After each
        /// one everything has to be right. And all of it is played twice: the second time the east picks other heroes, and the west may not notice before
        /// the picks are shown.
        /// </summary>
        [Fact]
        public void Nothing_breaks_it()
        {
            const string players = "abcdefghijklmn";
            var random = new Random(94);
            var steps = Enumerable.Range(0, 109_000).Select(_ => new Step(random.Next(4) == 0 ? random.Next(6_000) : random.Next(300), random.Next(100), random.Next(players.Length),
                random.Next(-1, 7), random.Next(6), random.Next(100), random.Next(1_000))).ToArray();
            var seen = new HashSet<RoomPhase>();
            var outcomes = new HashSet<RoomOutcome>();
            var goodbyes = new HashSet<RoomGoodbye>();
            var notes = new HashSet<RoomNote>();
            int matches = 0;

            List<string> Play(bool isOther)
            {
                var table = new Table(new RoomSettings { SilenceMs = 40_000 });
                var heard = new List<string>(); // all that anyone in the west hears while heroes are picked
                var views = players.ToDictionary(p => p, _ => new List<RoomView>());
                var olds = players.ToDictionary(p => p, _ => new List<long>()); // revisions he has seen, but not those of the picks: there the two plays differ
                var sent = players.ToDictionary(p => p, _ => new List<RoomRequest>());
                var codes = new List<string> { "CCCCCC" };
                string[] heroes = new RoomSettings().Heroes.Select(h => h.Id).ToArray();
                int index = 0, actions = 0;
                long order = 0;
                foreach (var step in steps)
                {
                    // One of them after the other is asleep for some minutes. The others keep asking, as clients do.
                    char asleep = players[index++ / 400 % players.Length];
                    char player = players[step.Player];
                    table.Wait(step.Wait);
                    if (player == asleep) continue;
                    actions++;
                    foreach (char other in players) if (step.Other % 2 == 0 && other != asleep) Note(other, table.Look(other), views);
                    var now = table.Look(player).Room;
                    if (step.Kind < 4 || now == null)
                    {
                        // Now and then somebody guesses.
                        for (int guess = 0; guess < 11 && step.Other % 100 == 7; guess++) Note(player, table.Join(player, $"{guess}"), views);
                        // The newest code more often, or nobody would ever meet.
                        string code = codes[Math.Max(0, codes.Count - 1 - (step.Other % 3 == 0 ? step.Other % 20 : 0))];
                        var answer = step.Other % 12 == 0 || codes.Count == 1 ? table.Open(player) : table.Join(player, code);
                        if (answer.Room is RoomView room && !codes.Contains(room.Code)) codes.Add(room.Code);
                        Note(player, answer, views);
                    }
                    else if (step.Kind < 30)
                    {
                        // The match servers, also with matches that are over.
                        foreach (var plan in table.Book.Matches)
                        {
                            if (step.Kind < 24) foreach (var seat in plan.Seats.Where(s => s.Player != null).Take(plan.MatchId % 5 == 0 ? 1 : 6)) table.Book.Loaded(plan.MatchId, seat.Player!.Value, table.Now);
                            else if (step.Kind == 24) table.Book.Void(plan.MatchId, table.Now);
                            else if (step.Kind < 28 && table.Book.Ended(plan.MatchId, step.Other % 3 == 0 ? null : (RoomSide)(step.Other % 2), table.Now) && !isOther) matches++;
                        }
                        table.Book.Ended((ulong)step.Other, RoomSide.West, table.Now);
                    }
                    else if (step.Kind < 40 && sent[player].Count > 0)
                    {
                        // An old press again, as it was, with something else in it, with a new ID, or from someone else.
                        var old = sent[player][Math.Max(0, sent[player].Count - 1 - step.Other % 40)];
                        if (step.Kind < 32) old = old with { Seat = step.Seat };
                        else if (step.Kind < 34) old = old with { Id = table.NewId() };
                        char by = step.Kind == 34 ? players[step.Other % players.Length] : player;
                        // Someone else may sit on the other side, where the heroes have other names.
                        if (by == player) Note(by, table.Send(by, old), views);
                        else Note(by, table.Send(by, old with { Hero = null }), views);
                    }
                    else
                    {
                        var action = Wanted(now, step);
                        string hero = step.Other % 50 == 1 ? "nobody" : heroes[isOther && now.YourSeat > 2 ? (step.Hero + 1) % 6 : step.Hero];
                        long expects = step.Other % 25 == 0 && olds[player].Count > 5 ? olds[player][^5] : step.Other % 23 == 0 ? now.Revision + 1 + step.Other % 7 : now.Revision;
                        // The other time the east tries many more heroes.
                        if (isOther && now.YourSeat > 2 && action == RoomAction.PreviewHero)
                            for (int more = 0; more < 1 + step.Other % 5; more++)
                                Note(player, table.Send(player, new RoomRequest(table.NewId(), table.Book.Glimpse(Table.Id(player))!.Revision, action, Hero: heroes[more], Order: ++order)), views);
                        var request = new RoomRequest(table.NewId(), expects, action, step.Seat, action is RoomAction.LockHero or RoomAction.PreviewHero ? hero : null, step.Other % 9, ++order);
                        sent[player].Add(request);
                        Note(player, table.Send(player, request), views);
                    }
                    Check(table, players, isThorough: step.Other % 20 == 0);
                }
                Assert.True(actions >= 100_000, $"{actions}");
                return heard;

                void Note(char player, RoomAnswer answer, Dictionary<char, List<RoomView>> all)
                {
                    outcomes.Add(answer.Outcome);
                    goodbyes.Add(answer.Goodbye);
                    if (answer.Room is not RoomView view) return;
                    seen.Add(view.Phase);
                    notes.Add(view.Note);
                    if (all[player].Count == 0 || all[player][^1].Code != view.Code || all[player][^1].Revision != view.Revision)
                    {
                        all[player].Add(view);
                        if (view.Phase != RoomPhase.Picking) olds[player].Add(view.Revision);
                    }
                    else Assert.Equal(Table.Text(all[player][^1]), Table.Text(view)); // the same revision is the same room
                    if (view.Phase == RoomPhase.Picking && view.YourSeat < 3) heard.Add($"{player} {Table.Text(answer)}");
                }
            }

            // Something that makes sense now, and sometimes anything.
            static RoomAction Wanted(RoomView now, Step step)
            {
                if (step.Action < 8) return (RoomAction)(step.Other % 19);
                if (now.Swaps.Any(s => s.ToSeat == now.YourSeat) && step.Action < 40) return RoomAction.AcceptSwap;
                bool isFull = now.Seats.All(s => s.Kind != SeatKind.Empty);
                return now.Phase switch
                {
                    RoomPhase.Open when step.Action < 30 => RoomAction.TakeSeat,
                    RoomPhase.Open when step.Action < 45 => RoomAction.AskSwap,
                    RoomPhase.Open when step.Action < 50 => RoomAction.AddBot,
                    RoomPhase.Open when step.Action < 55 => RoomAction.Leave,
                    RoomPhase.Open => isFull ? RoomAction.StartCheck : step.Action < 90 ? RoomAction.FillWithBots : step.Action < 93 ? RoomAction.ClearSeat : step.Action < 96 ? RoomAction.TakeOut : RoomAction.LetBackIn,
                    RoomPhase.ReadyCheck => step.Action < 12 ? RoomAction.Decline : RoomAction.Accept,
                    RoomPhase.Picking => step.Action < 50 ? RoomAction.PreviewHero : RoomAction.LockHero,
                    RoomPhase.Playing => step.Action < 30 ? RoomAction.Leave : RoomAction.PlayAgain,
                    _ => step.Action < 15 ? RoomAction.Leave : RoomAction.PlayAgain,
                };
            }

            var first = Play(isOther: false);
            Assert.True(first.Count > 1_000, $"{first.Count}");
            var second = Play(isOther: true);
            Assert.Equal(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++) Assert.Equal(first[i], second[i]);

            // It was worth playing: all that can happen did.
            Assert.True(matches > 100, $"{matches} matches");
            Assert.Equal(Enum.GetValues<RoomPhase>(), seen.Order());
            Assert.Equal(Enum.GetValues<RoomOutcome>(), outcomes.Order());
            Assert.Equal(Enum.GetValues<RoomGoodbye>().Except(new[] { RoomGoodbye.RoomExpired }), goodbyes.Order());
            Assert.Equal(Enum.GetValues<RoomNote>(), notes.Order());
        }

        private static void Check(Table table, string players, bool isThorough)
        {
            var views = players.Select(p => (Player: p, View: table.Book.Glimpse(Table.Id(p)))).Where(p => p.View != null).Select(p => (p.Player, View: p.View!)).ToArray();
            foreach (var room in views.GroupBy(v => v.View.Code))
            {
                var seats = room.First().View.Seats;
                // One seat for each player and one player for each seat, and all of them agree about that.
                int[] taken = room.Select(v => v.View.YourSeat).ToArray();
                Assert.Equal(seats.Where(s => s.Kind == SeatKind.Player).Select(s => s.Seat), taken.Order());
                Assert.Single(room.Select(v => string.Join(",", v.View.Seats.Select(s => $"{s.Kind}{s.Guest}{s.HasLocked}{s.HasSaidYes}{s.IsAway}"))).Distinct());
                Assert.Single(room.Select(v => (v.View.Phase, v.View.LeaderSeat, v.View.EndsAtMs, v.View.MatchId)).Distinct());
                Assert.Contains(room.First().View.LeaderSeat, taken);
                foreach (var (player, view) in room)
                {
                    // Nothing is stuck: every phase but the open one has an end, and it is still to come.
                    Assert.Equal(view.Phase != RoomPhase.Open, view.EndsAtMs.HasValue);
                    Assert.True(view.EndsAtMs is null || view.EndsAtMs > table.Now);
                    if (view.Phase is RoomPhase.ReadyCheck or RoomPhase.Picking or RoomPhase.Loading) Assert.DoesNotContain(view.Seats, s => s.Kind == SeatKind.Empty);
                    bool isShown = view.Phase is RoomPhase.Loading or RoomPhase.Playing;
                    foreach (var side in view.Seats.GroupBy(s => s.Side))
                    {
                        // No hero twice on a side, and none of the other one before everybody has locked.
                        var locked = side.Where(s => s.HasLocked && s.Hero != null).Select(s => s.Hero).ToArray();
                        Assert.Equal(locked.Length, locked.Distinct().Count());
                        if (isShown) Assert.Equal(3, locked.Length);
                        if (view.Phase == RoomPhase.Picking && side.Key != view.Seats[view.YourSeat].Side) Assert.All(side, s => Assert.Null(s.Hero));
                    }
                    if (view.Phase is RoomPhase.Open or RoomPhase.ReadyCheck) Assert.All(view.Seats, s => Assert.Null(s.Hero));
                    // Nobody is told who the others really are.
                    if (isThorough) Assert.DoesNotContain("player-", Table.Text(view));
                }
            }
            // The match servers are told the same as the players, and nobody plays in two matches.
            var plans = table.Book.Matches;
            var playing = plans.SelectMany(p => p.Seats).Where(s => s.Player != null).Select(s => s.Player!.Value).ToArray();
            Assert.Equal(playing.Length, playing.Distinct().Count());
            foreach (var plan in plans)
                foreach (var seat in plan.Seats.Where(s => s.Player != null))
                    Assert.Contains(views, v => Table.Id(v.Player) == seat.Player && v.View.MatchId == plan.MatchId && v.View.YourSeat == seat.Seat && v.View.Seats[seat.Seat].Hero == seat.Hero);
        }
    }
}

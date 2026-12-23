using System;
using System.Globalization;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;
using OwnHero = Relay.Client.OwnHero; // the bots have one too

namespace Relay.Game
{
    /// <summary>The words on the screen.</summary>
    public static class DuelText
    {
        /// <summary>Why an order was not even sent.</summary>
        public static string NotTaken(MatchClient client, OrderMark order) =>
            client.Status != ClientStatus.Playing || client.State.Newest.Tick == 0 ? "The match has not started yet."
            : order.TargetId != EntityIds.None && !client.State.Newest.Shows(order.TargetId) ? EntityIds.IsHero(order.TargetId) ? "You do not see him any more." : "It is not there any more."
            : Interpolation.TryFind(client.State.Newest, client.HeroId, out _) ? "Too much at once. Press it again."
            : "Your hero is not there.";

        /// <summary>Why the server did not do what was pressed.</summary>
        public static string Of(OrderRefusal reason) => reason switch
        {
            OrderRefusal.NoSuchTarget => "There is nobody to attack.",
            OrderRefusal.TargetIsAlly => "That is a teammate.",
            OrderRefusal.OutsideMap => "That is outside the map.",
            OrderRefusal.TooMany => "Too many orders at once.",
            OrderRefusal.NoAbility => "Nothing on that button.",
            OrderRefusal.NotReady => "Not ready yet: still on cooldown.",
            OrderRefusal.Busy => "Busy: finish the attack or cast first.",
            OrderRefusal.Disabled => "You cannot do that while stunned or rooted.",
            OrderRefusal.TooLittleGold => "You have too little gold.",
            _ when OrderRefusedMessage.ShopReasonOf(reason) != ShopRefusal.None => ShopText.Of(OrderRefusedMessage.ShopReasonOf(reason), 0) + ".",
            OrderRefusal.NoRoom => "Not there: it would block a gate, a fountain or the pit.",
            OrderRefusal.NoMark => "Mark someone first, see him, and be near enough.",
            OrderRefusal.NoTrail => "Only within 3 seconds after a Lunge.",
            _ => $"The server refused that ({reason}).",
        };

        /// <summary>Why there is no seat. Null stands for a server that did not say.</summary>
        public static string Of(JoinRefusal? reason) => reason switch
        {
            null => "No server is answering.",
            JoinRefusal.WrongVersion => "This game and the server are different versions.",
            JoinRefusal.WrongRules => "This game and the server have different rules.",
            JoinRefusal.WrongMatch => "The server plays another match.",
            JoinRefusal.BadToken => "The server does not know this seat.",
            JoinRefusal.SeatTaken => "Someone else still has this seat.",
            JoinRefusal.MatchFull => "The match is full.",
            JoinRefusal.MatchOver => "The last match is just closing.",
            JoinRefusal.ServerBusy => "The server is busy.",
            _ => $"The server gave no seat ({reason}).",
        };

        /// <summary>Why this game left a match by itself.</summary>
        /// <param name="hero">His number, 0 when the server did not say who somebody is.</param>
        public static string UnknownHero(int hero) => hero == 0 ? "The server does not say who the heroes are." : $"The match has a hero that this game does not know (number {hero}).";

        /// <summary>One line about the connection and the match.</summary>
        public static string Status(DuelSession session)
        {
            MatchClient client = session.Client;
            if (session.IsHopeless) return $"{session.Problem} Close this window and run play-duel again.";
            switch (client.Status)
            {
                case ClientStatus.Playing:
                    int tick = client.State.Newest.Tick;
                    return tick == 0 ? "Connected. Waiting for the other player" : $"Connected   {Clock(tick)}";
                case ClientStatus.Finished:
                    return "The match is over";
                default:
                    return session.Problem == null ? "Looking for the server ..." : $"{session.Problem} Trying again ...";
            }
        }

        /// <summary>For us while we test: how well the own hero was guessed. Null when nothing is guessed.</summary>
        public static string Corrections(DuelSession session)
        {
            OwnHero own = session.Client.Own;
            if (own == null || !own.IsKnown) return null;
            string last = session.LastCorrection is OwnCorrection c ? $", last {c.SizeMm} mm{(c.IsSnap ? " (snap)" : "")}" : "";
            string faults = own.Faults > 0 ? $"   FAULTS {own.Faults}: {own.LastFault.GetType().Name}: {own.LastFault.Message}" : "";
            return $"own hero: {own.Corrections} corrected, {own.Snaps} snapped{last}{faults}";
        }

        /// <summary>The two start at opposite ends of the map, out of each other's sight.</summary>
        public static string Welcome(Team own) =>
            $"Go! {NameOf(own == Team.Blue ? Team.Red : Team.Blue)} comes from the {(own == Team.Blue ? "right" : "left")}. Walk to the middle of the map.";

        /// <summary>For a whole match, where nobody has to look for anybody.</summary>
        public static string WelcomeToMatch(Team own) =>
            $"You are {NameOf(own)}. Break one of the two gates in the {(own == Team.Blue ? "east" : "west")}. That opens the core.";

        public const string CoreIsClosed = "The core is closed until one of its gates falls.";

        /// <summary>Who won, as the server said it.</summary>
        public static string Winner(FinishMessage result) => result.Outcome switch
        {
            MatchOutcome.BlueWins => "BLUE WINS",
            MatchOutcome.RedWins => "RED WINS",
            MatchOutcome.Draw => "DRAW",
            _ => "NO RESULT",
        };

        /// <summary>The same in one word for the player of this team.</summary>
        public static string Title(FinishMessage result, Team own) => result.Outcome switch
        {
            MatchOutcome.BlueWins => own == Team.Blue ? "VICTORY" : "DEFEAT",
            MatchOutcome.RedWins => own == Team.Red ? "VICTORY" : "DEFEAT",
            _ => Winner(result),
        };

        /// <summary>How it ended, and after how long.</summary>
        public static string Ending(FinishMessage result)
        {
            string how = result.Reason switch
            {
                FinishReason.HeroDefeated => "A hero has fallen",
                FinishReason.CoreDestroyed => $"The {(result.Outcome == MatchOutcome.BlueWins ? "red" : "blue")} core is broken",
                FinishReason.RingCaptured => "The ring is taken",
                FinishReason.TimeScore => "By what was left at 15:00",
                FinishReason.OvertimeDraw => "Nobody took the ring in time",
                FinishReason.TimeLimit => "Time is up",
                FinishReason.Abandoned => "Everyone left",
                FinishReason.ServerFault => "The server stopped. This match does not count",
                _ => $"{result.Reason}",
            };
            return $"{how}  ·  {Clock(result.Tick)}";
        }

        /// <summary>The seconds of a cooldown: whole ones rounded up, and tenths in the last one, when they matter.</summary>
        public static string Wait(double seconds)
        {
            if (seconds <= 1) return (Math.Ceiling(Math.Max(0, seconds) * 10 - 1e-6) / 10).ToString("0.0", CultureInfo.InvariantCulture);
            int whole = (int)Math.Ceiling(seconds - 1e-6);
            return whole < 60 ? $"{whole}" : $"{whole / 60}:{whole % 60:00}";
        }

        /// <summary>The seconds as <see cref="Wait"/> rounds them, in tenths: a text that is kept is only written anew when this changes.</summary>
        public static long Tenths(double seconds) => (long)Math.Ceiling(Math.Max(0, seconds) * 10 - 1e-6);

        public static string WaitOf(long tenths) => Wait(tenths / 10.0);

        /// <summary>What is written over a hero, so that nobody has to go by colour alone.</summary>
        public static string NameOf(int entityId, Team team, bool isOwn) => isOwn ? "YOU" : $"{NameOf(team)} {(entityId - EntityIds.FirstHero) % (WorldState.SeatCount / 2) + 1}";

        public static string NameOf(Team team) => team == Team.Blue ? "BLUE" : "RED";

        private static string Clock(int tick)
        {
            int seconds = tick / Simulation.TicksPerSecond;
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }
    }
}

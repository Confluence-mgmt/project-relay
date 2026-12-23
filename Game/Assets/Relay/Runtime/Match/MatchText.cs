using System;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>A line that is only written again when its number changes. A frame that shows the same as the last one makes no new text.</summary>
    public sealed class KeptText
    {
        private long key = long.MinValue;
        private string text = "", name;

        /// <param name="number">All that the line depends on.</param>
        /// <param name="write">A lambda that uses nothing from outside. C# 9 makes anything else anew on every call, the name of a method too.</param>
        public string Of(long number, Func<long, string> write)
        {
            if (number == key) return text;
            key = number;
            return text = write(number);
        }

        /// <param name="part">Also in the line. A name that changes is another text, so it is enough to see whether it is the same one.</param>
        public string Of(long number, string part, Func<long, string, string> write)
        {
            if (number == key && ReferenceEquals(part, name)) return text;
            key = number;
            name = part;
            return text = write(number, part);
        }

        public static KeptText[] Many(int count)
        {
            var kept = new KeptText[count];
            for (int i = 0; i < count; i++) kept[i] = new KeptText();
            return kept;
        }
    }

    /// <summary>The words of a whole match.</summary>
    public static class MatchText
    {
        public static string Clock(long tick)
        {
            long seconds = tick / Simulation.TicksPerSecond;
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }

        /// <summary>Whole seconds until a tick, rounded up. Never below 0.</summary>
        public static int SecondsUntil(int tick, double now) => Math.Max(0, (int)Math.Ceiling((tick - now) / Simulation.TicksPerSecond - 1e-6));

        /// <summary>What everybody calls it, from this player's side.</summary>
        /// <param name="who">Knows the names of the heroes. Without it they have only a team and a number.</param>
        public static string NameOf(int id, int ownHeroId, WhoIsWho who = null)
        {
            if (EntityIds.IsHero(id) && who != null) return who.NameOf(id);
            if (EntityIds.IsHero(id)) return DuelText.NameOf(id, TeamOfHero(id), id == ownHeroId);
            if (EntityIds.IsMinion(id)) return "a minion";
            bool isOurs;
            if (EntityIds.IsCamp(id))
            {
                // West first, and the west is blue's.
                isOurs = id < EntityIds.FirstCamp + 3 == (TeamOfHero(ownHeroId) == Team.Blue);
                return $"{(isOurs ? "our" : "their")} {(CampKind)((id - EntityIds.FirstCamp) % 3 + 1)}";
            }
            if (id == EntityIds.Smith) return "the Smith";
            if (!EntityIds.IsStructure(id)) return "somebody";
            // A core, then the upper and the lower gate. Blue first.
            isOurs = id < EntityIds.FirstStructure + 3 == (TeamOfHero(ownHeroId) == Team.Blue);
            string which = ((id - EntityIds.FirstStructure) % 3) switch { 0 => "core", 1 => "upper gate", _ => "lower gate" };
            return $"{(isOurs ? "our" : "their")} {which}";
        }

        /// <summary>The line for an announcement. Null for one that is shown in another way or not at all.</summary>
        public static string Of(AnnouncementMessage told, int ownHeroId, WhoIsWho names = null)
        {
            string who = Start(NameOf(told.UnitId, ownHeroId, names));
            bool isMe = told.UnitId == ownHeroId;
            switch (told.Kind)
            {
                // Who took him down is no secret (ruling R115). None when it was a gate, a camp or a minion.
                case MatchEventKind.HeroFell when EntityIds.IsHero(told.OtherId):
                    return $"{Start(NameOf(told.OtherId, ownHeroId, names))} took {NameOf(told.UnitId, ownHeroId, names)} down, back in {SecondsUntil(told.Amount, told.Tick)} s";
                case MatchEventKind.HeroFell: return $"{who} {(isMe ? "have" : "has")} fallen, back in {SecondsUntil(told.Amount, told.Tick)} s";
                case MatchEventKind.LevelReached: return $"{who} {(isMe ? "are" : "is")} level {told.Amount} now";
                case MatchEventKind.Spawned: return EntityIds.IsMinion(told.UnitId) ? null : $"{who} {(isMe ? "are" : "is")} back";
                case MatchEventKind.CampWoke: return EntityIds.IsHero(told.OtherId) ? $"{Start(NameOf(told.OtherId, ownHeroId, names))} woke {NameOf(told.UnitId, ownHeroId)}" : null;
                case MatchEventKind.CampGaveUp: return $"{who} goes home. Nothing hurts it on the way";
                case MatchEventKind.OvertimeStarted: return "OVERTIME: hold the ring in the middle";
                case MatchEventKind.RingChanged: return told.Team is Team team ? $"{DuelText.NameOf(team)} holds the ring" : "Nobody holds the ring";
                // Whoever sees him vanish hears why. The own one is said big, and one that was stopped is seen by its bar.
                case MatchEventKind.RecallEnded: return told.Amount == 1 && !isMe ? $"{who} has gone home" : null;
                // Gold is beside the own gold. The end has a panel of its own, slams have a circle, and healing is in the bar.
                default: return null;
            }
        }

        /// <summary>The line for something that the Smith did or somebody did to him. Null for what one only sees.</summary>
        public static string Of(SmithEventMessage said, int ownHeroId, WhoIsWho names = null)
        {
            string who = said.HeroId == EntityIds.None ? "" : Start(NameOf(said.HeroId, ownHeroId, names));
            switch (said.Kind)
            {
                case SmithEventKind.Warned: return $"The Smith comes in {SmithClock.WarnTicks / Simulation.TicksPerSecond} s";
                case SmithEventKind.Spawned: return "The Smith stands in the pit";
                case SmithEventKind.SealBroken: return $"{who} broke a seal of the Smith";
                case SmithEventKind.Kneeled: return $"The Smith kneels. Hold {KeyCaps.Of(GameAction.Interact)} beside him";
                case SmithEventKind.Claimed: return $"{who} claimed the Smith: rams on the {NameOf(said.Lane.Value)} road";
                case SmithEventKind.Expired: return "The Smith has gone. Nobody claimed him";
                default: return null;
            }
        }

        public static string NameOf(SmithLane lane) => lane == SmithLane.Upper ? "upper" : "lower";

        /// <summary>Why the own claim is over. Null when the player knows: he let go.</summary>
        public static string ClaimStopped(ClaimBreak why) => why switch
        {
            ClaimBreak.EnemyHeroDamage => "You were hit. Claim stopped",
            ClaimBreak.Displaced => "You were pushed. Claim stopped",
            ClaimBreak.Moved => "You moved. Claim stopped",
            ClaimBreak.Cast => "You used a skill. Claim stopped",
            _ => null,
        };

        /// <summary>What ended the own recall.</summary>
        /// <param name="hurtBy">Whoever hit him, <see cref="EntityIds.None"/> for one he does not see. Null when nobody did.</param>
        /// <param name="order">What the player did instead. Null when he did nothing.</param>
        public static string RecallStopped(int? hurtBy, Verb? order, int ownHeroId, WhoIsWho names = null)
        {
            string why = hurtBy is int id ? $"{Start(NameOf(id, ownHeroId, names))} hit you. "
                : order == Verb.Move ? "You moved. "
                : order == Verb.AttackTarget ? "You attacked. "
                : order.HasValue && AbilitySlots.Of(order.Value).HasValue ? "You used a skill. "
                : "";
            return why + "Recall stopped.";
        }

        public const string Home = "You are home.";

        public static string Fallen(int structureId, int ownHeroId) => $"{Start(NameOf(structureId, ownHeroId))} has fallen";

        public static string Timer(CampTimerKind kind, int seconds) => kind switch
        {
            CampTimerKind.Standing => "there",
            CampTimerKind.Returns => $"{seconds / 60}:{seconds % 60:00}",
            CampTimerKind.Unknown => "?",
            _ => "-",
        };

        private static Team TeamOfHero(int id) => id < EntityIds.FirstHero + WorldState.SeatCount / 2 ? Team.Blue : Team.Red;

        private static string Start(string name) => char.ToUpperInvariant(name[0]) + name.Substring(1);
    }
}

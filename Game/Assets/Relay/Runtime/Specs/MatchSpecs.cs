using System;
using System.Linq;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// The choice of a real match, read from what the server says. The screen gives it a client and tells it of every hit; it guesses nothing.
    /// </summary>
    public sealed class MatchSpecs : ISpecs
    {
        /// <summary>For so long after a hit he fights.</summary>
        private const int FightTicks = Simulation.TicksPerSecond;

        private readonly Func<MatchClient> client;
        private readonly (ChoiceNode? Node, HeroStats Hero, HeroSpec Spec)[] known = new (ChoiceNode?, HeroStats, HeroSpec)[WorldState.SeatCount];
        private readonly (ChoiceNode Node, HeroStats Hero, HeroSpec Spec)[] offered = new (ChoiceNode, HeroStats, HeroSpec)[2];
        private MatchClient heard;
        private int foughtAt = int.MinValue / 2;

        /// <param name="client">The one of now. After a broken connection it is another one. Null while there is none.</param>
        public MatchSpecs(Func<MatchClient> client) => this.client = client;

        private SnapshotMessage Newest => client()?.State.Newest;

        public bool IsOver => client()?.State.Result != null;

        public bool IsDead => client() is MatchClient mine && Newest?.Find(mine.HeroId) is HeroSnapshot me && me.Hp <= 0;

        public bool IsFighting => heard != null && heard == client() && Newest is SnapshotMessage now && now.Tick - foughtAt < FightTicks;

        public bool AreKeysTaken => client()?.IsClaiming == true;

        public SpecOffer? Offer
        {
            get
            {
                // In a duel nobody chooses.
                if (IsOver || !(Newest is SnapshotMessage now) || now.Match == null || !(StatsOf(client().Seat) is HeroStats hero)) return null;
                ChoiceNode? picked = now.Match.Specs[client().Seat].Node;
                if (IsOpen(now.Tick, ChoiceTier.Branch))
                    return new SpecOffer(Offered(hero, new ChoiceNode(ChoiceSide.Left)), Offered(hero, new ChoiceNode(ChoiceSide.Right)), Left(now.Tick, ChoiceTier.Branch), picked?.Branch);
                if (!IsOpen(now.Tick, ChoiceTier.Upgrade) || !(picked is ChoiceNode has)) return null;
                return new SpecOffer(Offered(hero, new ChoiceNode(has.Branch, ChoiceSide.Left)), Offered(hero, new ChoiceNode(has.Branch, ChoiceSide.Right)), Left(now.Tick, ChoiceTier.Upgrade), has.Upgrade);
            }
        }

        public HeroSpec Of(int seat)
        {
            if (seat < 0 || seat >= known.Length || !(Newest?.Match is MatchSnapshot match) || !(StatsOf(seat) is HeroStats hero)) return default;
            ChoiceNode? node = match.Specs[seat].Node;
            // Asked on every frame, and it changes twice in a match.
            ref var kept = ref known[seat];
            if (kept.Hero != hero || !Nullable.Equals(kept.Node, node)) kept = (node, hero, SpecChoice.Of(hero, node));
            return kept.Spec;
        }

        public void Pick(ChoiceSide side)
        {
            if (!(Newest is SnapshotMessage now) || !(Offer is SpecOffer offer) || offer.Picked != null) return;
            client().Choose(IsOpen(now.Tick, ChoiceTier.Upgrade) ? ChoiceTier.Upgrade : ChoiceTier.Branch, side);
        }

        /// <summary>Everything that happens in the fight, once.</summary>
        public void Hear(CombatEventMessage happened)
        {
            if (!(client() is MatchClient mine)) return;
            bool isMine = happened.SourceId == mine.HeroId && EntityIds.IsHero(happened.TargetId) || happened.TargetId == mine.HeroId && EntityIds.IsHero(happened.SourceId);
            if (happened.Kind == SimEventKind.Damage && isMine) (heard, foughtAt) = (mine, happened.Tick);
        }

        private HeroStats StatsOf(int seat) => client()?.Heroes?[seat].Stats;

        private static bool IsOpen(int tick, ChoiceTier tier) => tick >= ChoiceClock.OpenTick(tier) && tick < ChoiceClock.DeadlineTick(tier);

        private static int Left(int tick, ChoiceTier tier) => ChoiceClock.DeadlineTick(tier) - tick;

        private HeroSpec Offered(HeroStats hero, ChoiceNode node)
        {
            ref var kept = ref offered[(node.Upgrade ?? node.Branch) == ChoiceSide.Left ? 0 : 1];
            if (kept.Hero != hero || !kept.Node.Equals(node)) kept = (node, hero, SpecChoice.Of(hero, node));
            return kept.Spec;
        }
    }
}

using System;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// The way home of the own hero: how far it is, and what ended it. How far comes from the newest snapshot. That it ended comes from the server too,
    /// but it does not say why, so that is looked for in what happened on the same tick and in what the player ordered.
    /// </summary>
    public sealed class RecallShow
    {
        private readonly KeptText name = new KeptText();
        private int hurtOn = -1, hurtBy, castOn = -1;
        private Verb castVerb;
        private Verb? order;
        private string end;

        /// <summary>The big bar. Null while he does not recall.</summary>
        public ChannelShow? Channel { get; private set; }

        /// <summary>How much of a recall is over at this time, from 0 to 1.</summary>
        public static float PartOf(int startTick, double now) => (float)Math.Max(0, Math.Min(1, (now - startTick) / RecallStage.ChannelTicks));

        /// <summary>For the next match.</summary>
        public void Forget()
        {
            hurtOn = castOn = -1;
            order = null;
            end = null;
            Channel = null;
        }

        /// <summary>The player gave an order, and it goes to the server.</summary>
        public void Ordered(Verb verb)
        {
            // A skill may be refused, and then nothing has happened. The one that starts is heard of.
            if (!AbilitySlots.Of(verb).HasValue) order = verb == Verb.Recall ? (Verb?)null : verb;
        }

        /// <summary>Tell it all events before the announcements.</summary>
        public void Hear(CombatEventMessage happened, int ownHeroId)
        {
            if (happened.Kind == SimEventKind.CastStarted && happened.SourceId == ownHeroId)
            {
                castOn = happened.Tick;
                castVerb = Verb.CastQ + happened.Amount;
            }
            bool isHurt = happened.Kind == SimEventKind.Damage || happened.Kind == SimEventKind.ShieldDamaged || happened.Kind == SimEventKind.Executed;
            if (!isHurt || happened.TargetId != ownHeroId) return;
            hurtOn = happened.Tick;
            hurtBy = happened.SourceId;
        }

        public void Hear(AnnouncementMessage told, int ownHeroId)
        {
            if (told.Kind != MatchEventKind.RecallEnded || told.UnitId != ownHeroId) return;
            end = told.Amount == 1 ? MatchText.Home
                : MatchText.RecallStopped(hurtOn == told.Tick ? hurtBy : (int?)null, castOn == told.Tick ? castVerb : order, ownHeroId);
        }

        /// <summary>What ended it, once, to be said for a moment.</summary>
        public bool TryTakeEnd(out string line)
        {
            line = end;
            end = null;
            return line != null;
        }

        /// <summary>Call it every frame.</summary>
        /// <param name="newest">Null when no match is running.</param>
        /// <param name="now">The server's time by now.</param>
        public void Read(SnapshotMessage newest, int ownHeroId, double now)
        {
            Channel = null;
            if (newest == null || !Interpolation.TryFind(newest, ownHeroId, out var own) || !(own.RecallStartTick is int start)) return;
            Channel = new ChannelShow(name.Of(MatchText.SecondsUntil(start + RecallStage.ChannelTicks, now), s => $"RECALL   {s}"), PartOf(start, now));
        }
    }
}

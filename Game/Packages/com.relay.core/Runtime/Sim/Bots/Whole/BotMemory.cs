namespace Relay.Sim
{
    /// <summary>
    /// What one bot remembers between two thoughts, built only from the <see cref="TeamView"/>s it was given. The match itself does not
    /// depend on it: a replay has the orders. Foes are counted 0 solo, 1 jungle, 2 carry.
    /// </summary>
    public sealed class BotMemory
    {
        private const int Foes = WorldState.SeatCount / 2, MoodTicks = 10 * Simulation.TicksPerSecond;

        private readonly int[] _seenSince = { -1, -1, -1 };
        private readonly int[] _seenAt = { -1, -1, -1 };
        private readonly Vec2[] _place = new Vec2[Foes];
        private readonly Vec2[] _step = new Vec2[Foes]; // the way it made in one second
        private readonly int[,] _castAt = new int[Foes, AbilitySlots.Count];
        private int _moodUntil;

        internal BotMemory(RandomStream random)
        {
            Random = random;
            for (int foe = 0; foe < Foes; foe++)
                for (int slot = 0; slot < AbilitySlots.Count; slot++) _castAt[foe, slot] = -1;
            StartsNorth = random.Next(2) == 0;
        }

        public RandomStream Random { get; }

        /// <summary>Its feeling for fights is off by this much now, in percent.</summary>
        public int MisjudgePercent { get; private set; }

        /// <summary>On its way to the fountain, until it is full again.</summary>
        public bool IsGoingHome { get; internal set; }

        /// <summary>The camp a jungle bot has chosen, <see cref="EntityIds.None"/> for none.</summary>
        public int CampId { get; internal set; }

        /// <summary>Which outer camp it begins with.</summary>
        public bool StartsNorth { get; }

        /// <summary>A trip to help a lane ends on this tick, and the next one may begin on <see cref="NextHelpTick"/>.</summary>
        public int HelpUntil { get; internal set; }

        public int NextHelpTick { get; internal set; }

        /// <summary>It has made up its mind about the blows of this foe up to this tick.</summary>
        internal int[] AnsweredUntil { get; } = new int[Foes];

        /// <summary>By how much it misreads the HP of a minion now. It changes with every last hit.</summary>
        public int LastHitErrorHp { get; internal set; }

        /// <summary>True when this foe could be seen long enough to have reacted to it.</summary>
        internal bool HasNoticed(int foe, int tick, int reactionTicks) => _seenSince[foe] >= 0 && tick - _seenSince[foe] >= reactionTicks;

        /// <summary>The last tick this foe was seen, and where. Below zero for never.</summary>
        internal int SeenAt(int foe, out Vec2 place)
        {
            place = _place[foe];
            return _seenAt[foe];
        }

        /// <summary>Where it will be after this many ticks if it goes on like this.</summary>
        internal Vec2 Ahead(int foe, int ticks) => _place[foe] + new Vec2(
            _step[foe].X * ticks / Simulation.TicksPerSecond, _step[foe].Y * ticks / Simulation.TicksPerSecond);

        /// <summary>As far as it knows. What it did not see, or has not had time to notice, it takes for ready.</summary>
        internal bool IsReady(int foe, AbilitySlot slot, AbilityDef ability, int tick, int reactionTicks)
        {
            int cast = _castAt[foe, (int)slot];
            return tick >= ability.UnlockTick && (cast < 0 || tick < cast + reactionTicks || tick >= cast + ability.CooldownTicks);
        }

        internal void See(TeamView view, BotSkill skill)
        {
            for (int foe = 0; foe < Foes; foe++)
                if (view.FoeIsDead[foe]) _seenAt[foe] = -1;
            bool a = false, b = false, c = false;
            foreach (var seen in view.Foes)
            {
                int foe = seen.Index;
                if (foe == 0) a = true;
                else if (foe == 1) b = true;
                else c = true;
                int ticks = view.Tick - _seenAt[foe];
                if (_seenSince[foe] < 0)
                {
                    _seenSince[foe] = view.Tick;
                    _step[foe] = default;
                }
                else if (ticks > 0)
                {
                    Vec2 way = seen.Place - _place[foe];
                    _step[foe] = new Vec2(way.X * Simulation.TicksPerSecond / ticks, way.Y * Simulation.TicksPerSecond / ticks);
                }
                _place[foe] = seen.Place;
                _seenAt[foe] = view.Tick;
                if (seen.Cast is SeenCast cast) _castAt[foe, (int)cast.Slot] = cast.StartTick;
            }
            if (!a) _seenSince[0] = -1;
            if (!b) _seenSince[1] = -1;
            if (!c) _seenSince[2] = -1;

            if (view.Tick < _moodUntil) return;
            _moodUntil = view.Tick + MoodTicks;
            MisjudgePercent = Error(skill.MisjudgePercent);
        }

        /// <summary>Anything from minus to plus this, each as likely.</summary>
        internal int Error(int most) => most == 0 ? 0 : Random.Next(2 * most + 1) - most;

        internal bool Happens(int percent) => Random.Next(100) < percent;
    }
}

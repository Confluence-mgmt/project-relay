namespace Relay.Sim
{
    /// <summary>
    /// What one bot remembers between two thoughts, built only from the <see cref="TeamView"/>s it was given. The match itself does not
    /// depend on it: a replay has the orders. Foes are counted 0 solo, 1 jungle, 2 carry, and friends the same after them.
    /// </summary>
    public sealed class BotMemory
    {
        private const int Foes = WorldState.SeatCount / 2, MoodTicks = 10 * Simulation.TicksPerSecond, PlanTicks = 30 * Simulation.TicksPerSecond;

        private readonly int[] _seenSince = { -1, -1, -1 };
        private readonly int[] _seenAt = { -1, -1, -1 };
        private readonly Vec2[] _place = new Vec2[Foes];
        private readonly Vec2[] _step = new Vec2[Foes]; // the way it made in one second
        private readonly int[,] _castAt = new int[WorldState.SeatCount, AbilitySlots.Count];
        private readonly int[] _noticedAt = new int[AbilitySlots.Count];
        private readonly bool[] _wasReady = new bool[AbilitySlots.Count];
        private readonly RandomStream _sense;
        private int _moodUntil, _planUntil, _smithVisit = -1;

        internal BotMemory(RandomStream random, RandomStream sense, RandomStream smith)
        {
            Random = random;
            _sense = sense;
            Smith = smith;
            for (int hero = 0; hero < WorldState.SeatCount; hero++)
                for (int slot = 0; slot < AbilitySlots.Count; slot++) _castAt[hero, slot] = -1;
            StartsNorth = random.Next(2) == 0;
        }

        public RandomStream Random { get; }

        /// <summary>Its feeling for fights is off by this much now, in percent.</summary>
        public int MisjudgePercent { get; private set; }

        /// <summary>It thinks of the whole map now, and not only of what is in front of it.</summary>
        public bool HasPlan { get; private set; }

        /// <summary>It knows better than to run after somebody who is gone, to hit into a block or to stay too long at a gate (<see cref="BotSkill.SensePercent"/>).</summary>
        public bool HasSense { get; private set; }

        /// <summary>For everything about the Smith, so that the rest of its match does not depend on him.</summary>
        internal RandomStream Smith { get; }

        /// <summary>It has the Smith in mind on this visit (<see cref="BotSkill.SmithPercent"/>).</summary>
        public bool WantsSmith { get; private set; }

        /// <summary>It has made up its mind about the strike that leaves on this tick.</summary>
        internal int SmithAnswered { get; set; } = -1;

        /// <summary>It keeps its arms up until his strike has come.</summary>
        internal int SmithLands { get; set; } = -1;

        /// <summary>It has shown the road for the claim that began on this tick.</summary>
        internal int SmithPinged { get; set; } = -1;

        /// <summary>On its way to the fountain, until it is full again.</summary>
        public bool IsGoingHome { get; internal set; }

        /// <summary>The same, only to buy something.</summary>
        public bool IsGoingShopping { get; internal set; }

        /// <summary>It does not try to recall before this tick: the last try was a moment ago, and it is still not home.</summary>
        internal int NextRecallTick { get; set; }

        /// <summary>The camp a jungle bot has chosen, <see cref="EntityIds.None"/> for none.</summary>
        public int CampId { get; internal set; }

        /// <summary>Which outer camp it begins with.</summary>
        public bool StartsNorth { get; }

        /// <summary>A trip to help a lane ends on this tick, and the next one may begin on <see cref="NextHelpTick"/>.</summary>
        public int HelpUntil { get; internal set; }

        public int NextHelpTick { get; internal set; }

        /// <summary>It has made up its mind about the blows of this foe up to this tick.</summary>
        internal int[] AnsweredUntil { get; } = new int[Foes];

        /// <summary>The field it has made up its mind about, by its end, and whether it walks out of it.</summary>
        internal int FieldEndTick { get; set; } = -1;

        internal bool LeavesField { get; set; }

        /// <summary>By how much it misreads the HP of a minion now. It changes with every last hit.</summary>
        public int LastHitErrorHp { get; internal set; }

        /// <summary>It thinks of no other button before this tick.</summary>
        internal int NextPressTick { get; set; }

        /// <summary>Not even of one that belongs to the last one (<see cref="BotSkill.ChainTicks"/>).</summary>
        internal int NextChainTick { get; set; }

        /// <summary>It has dashed up to somebody in order to strike him, and until this tick the strike belongs to that.</summary>
        internal int StrikeUntil { get; set; }

        /// <summary>Since when a foe is near enough to fight. Below zero for not at all.</summary>
        internal int FoeSince { get; set; } = -1;

        /// <summary>It has thought about the foe long enough. Someone beside it leaves no time to think.</summary>
        internal bool HasDecided(int tick, bool isPressed, int hesitateTicks)
        {
            if (FoeSince < 0) FoeSince = tick;
            return isPressed || tick - FoeSince >= hesitateTicks;
        }

        /// <summary>It has looked at the button since it is ready again.</summary>
        internal bool HasNoticedReady(AbilitySlot slot, int tick) => tick >= _noticedAt[(int)slot];

        /// <summary>True when this foe could be seen long enough to have reacted to it.</summary>
        internal bool HasNoticed(int foe, int tick, int reactionTicks) => _seenSince[foe] >= 0 && tick - _seenSince[foe] >= reactionTicks;

        /// <summary>
        /// False when it was already casting as it came into sight. A player is only told of a cast that he sees begin. On the tick after it began
        /// the match shows it for the first time.
        /// </summary>
        internal bool SawStart(int foe, SeenCast cast) => _seenSince[foe] >= 0 && _seenSince[foe] <= cast.StartTick + 1;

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
        internal bool IsReady(int who, in SeenHero hero, AbilitySlot slot, AbilityDef ability, int tick, int reactionTicks)
        {
            int cast = _castAt[who, (int)slot];
            return hero.Level >= ability.FromLevel && (cast < 0 || tick < cast + reactionTicks || tick >= cast + HeroDef.CooldownTicksWith(ability, hero.Sheet));
        }

        /// <summary>The same of a friend. No player is told the cooldowns of the others in his team, so a bot has to watch them too.</summary>
        internal bool IsFriendReady(in SeenHero friend, AbilitySlot slot, AbilityDef ability, int tick, int reactionTicks) =>
            IsReady(Foes + friend.Index, friend, slot, ability, tick, reactionTicks);

        /// <summary>Looks at its own buttons.</summary>
        internal void Look(OwnHero own, HeroDef def, int tick, BotSkill skill)
        {
            for (int slot = 0; slot < _noticedAt.Length; slot++)
            {
                var state = own.Ability((AbilitySlot)slot);
                bool isReady = def.Ability((AbilitySlot)slot) != null && state.Charges > 0 && tick >= state.NextCastTick;
                if (isReady && !_wasReady[slot]) _noticedAt[slot] = skill.NoticeTicks == 0 ? tick : tick + Random.Next(skill.NoticeTicks + 1);
                _wasReady[slot] = isReady;
            }
        }

        internal void See(TeamView view, BotSkill skill)
        {
            foreach (var friend in view.Friends)
                if (friend.Cast is SeenCast seenCast) _castAt[Foes + friend.Index, (int)seenCast.Slot] = seenCast.StartTick;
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
                if (seen.Cast is SeenCast cast && SawStart(foe, cast)) _castAt[foe, (int)cast.Slot] = cast.StartTick;
            }
            if (!a) _seenSince[0] = -1;
            if (!b) _seenSince[1] = -1;
            if (!c) _seenSince[2] = -1;

            int visit = BotSmith.VisitAt(view.Tick);
            if (visit != _smithVisit) WantsSmith = Smith.Next(100) < skill.SmithPercent;
            _smithVisit = visit;

            // Longer than a mood, or it would turn round before every gate.
            if (view.Tick >= _planUntil)
            {
                _planUntil = view.Tick + PlanTicks;
                HasPlan = Happens(view.Tick >= BotSkill.LateTick ? skill.LatePlanPercent : skill.PlanPercent);
            }
            if (view.Tick < _moodUntil) return;
            _moodUntil = view.Tick + MoodTicks;
            MisjudgePercent = Error(skill.MisjudgePercent);
            HasSense = _sense.Next(100) < skill.SensePercent;
        }

        /// <summary>Anything from minus to plus this, each as likely.</summary>
        internal int Error(int most) => most == 0 ? 0 : Random.Next(2 * most + 1) - most;

        internal bool Happens(int percent) => Random.Next(100) < percent;
    }
}

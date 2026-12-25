using System;

namespace Relay.Sim
{
    /// <summary>
    /// What the specs must remember on one hero: his own stacks, chains and hunt, and what others' specs did to him. Only <see cref="SpecRules"/>
    /// writes it.
    /// <para>Everything a hit sets off counts <b>from the next tick on</b>. So whoever asks during a tick gets the same answer, whatever has already
    /// happened on it.</para>
    /// </summary>
    public sealed class SpecMemory
    {
        // Long before any match, but far enough from the smallest int to subtract it.
        internal const int LongAgo = -1_000_000_000;

        // ---- his own ----

        internal TickStacks Layers, Rage;

        /// <summary>Killing Blow: the Q of the chain, and how many of its jabs have hurt each hero, by seat.</summary>
        internal int ChainCastId;
        internal int[] ChainJabs = new int[WorldState.SeatCount];

        /// <summary>Executioner: when his leap last hit each hero, by seat.</summary>
        internal int[] LeapHitTick = new int[WorldState.SeatCount];

        /// <summary>Flood: for each button its last cast that hit somebody, and how many heroes it has counted.</summary>
        internal int[] UndertowCastId = new int[AbilitySlots.Count];
        internal int[] UndertowHeroes = new int[AbilitySlots.Count];

        /// <summary>Battlemage: the last bolt that hit somebody, when it first did, and how many it was since the last burst.</summary>
        internal int BoltCastId, BoltTick = LongAgo, Bolts;

        internal int LeapTick = LongAgo;

        /// <summary>Battlemage: her last jump that no bolt has used yet, and the bolt that did.</summary>
        internal int SwapTick = LongAgo, OverloadCastId;

        /// <summary>Healer: where she sang last, for the echo.</summary>
        internal Vec2 SongPlace;
        internal int SongTick = LongAgo;

        /// <summary>Lance: when her Q last touched somebody.</summary>
        internal PassiveMemory.Moment LanceTouch = PassiveMemory.Moment.Never;

        /// <summary>Whether her Q is ready once more though its cooldown runs, and the last lance that was thrown so.</summary>
        internal bool HasOffer;
        internal int SecondLanceCastId;

        // ---- done to him by others ----

        internal TickStacks PiercedStacks, Blessings;
        internal BleedState Bleed;
        internal TauntState TauntOnHim;

        public SpecMemory()
        {
            for (int i = 0; i < LeapHitTick.Length; i++) LeapHitTick[i] = LongAgo;
        }

        /// <summary>Hunter's heads. Death does not take it away here: <see cref="SpecRules.EndTick"/> does what death does to it.</summary>
        public HuntState Hunt { get; internal set; }

        /// <summary>Iron Body, for the plates on his arms: with those of this tick.</summary>
        public int IronLayers(int now) => Layers.CountAt(now);

        /// <summary>Warrior, for the glow of his shield: with those of this tick.</summary>
        public int RageStacks(int now) => Rage.CountAt(now);

        /// <summary>
        /// Who has taunted him, <see cref="EntityIds.None"/> for nobody. While it is somebody, he walks to that one and hits him with basics: no
        /// orders, no casts. It begins on the tick after the shout.
        /// </summary>
        public int TauntedBy(int now) => TauntOnHim.SourceAt(now);

        /// <summary>The one who taunted him fell or got out of his team's sight.</summary>
        public void EndTaunt() => TauntOnHim = default;

        /// <summary>He died. What was on him and what he had gathered is gone. Finished hunts and heads are not in here.</summary>
        public void Fall()
        {
            Layers = Rage = PiercedStacks = Blessings = default;
            Bleed = default;
            TauntOnHim = default;
            ChainCastId = BoltCastId = Bolts = OverloadCastId = SecondLanceCastId = 0;
            HasOffer = false;
            BoltTick = LeapTick = SwapTick = SongTick = LongAgo;
            LanceTouch = PassiveMemory.Moment.Never;
            Array.Clear(ChainJabs, 0, ChainJabs.Length);
        }

        public SpecMemory Clone()
        {
            var clone = (SpecMemory)MemberwiseClone();
            clone.ChainJabs = (int[])ChainJabs.Clone();
            clone.LeapHitTick = (int[])LeapHitTick.Clone();
            clone.UndertowCastId = (int[])UndertowCastId.Clone();
            clone.UndertowHeroes = (int[])UndertowHeroes.Clone();
            return clone;
        }

        public void WriteTo(StateHasher hasher)
        {
            Layers.WriteTo(hasher);
            Rage.WriteTo(hasher);
            hasher.Add(ChainCastId);
            Write(hasher, ChainJabs);
            Write(hasher, LeapHitTick);
            Write(hasher, UndertowCastId);
            Write(hasher, UndertowHeroes);
            hasher.Add(BoltCastId);
            hasher.Add(BoltTick);
            hasher.Add(Bolts);
            hasher.Add(LeapTick);
            hasher.Add(SwapTick);
            hasher.Add(OverloadCastId);
            hasher.Add(SongPlace.X);
            hasher.Add(SongPlace.Y);
            hasher.Add(SongTick);
            hasher.Add(HasOffer);
            hasher.Add(SecondLanceCastId);
            LanceTouch.WriteTo(hasher);
            PiercedStacks.WriteTo(hasher);
            Blessings.WriteTo(hasher);
            Bleed.WriteTo(hasher);
            TauntOnHim.WriteTo(hasher);
            Hunt.WriteTo(hasher);
        }

        private static void Write(StateHasher hasher, int[] values)
        {
            hasher.AddLength(values.Length);
            foreach (int value in values) hasher.Add(value);
        }

        /// <summary>Hits that add up for a while. Each one starts the time anew, and at the end all of them go. It remembers what there was before this tick.</summary>
        internal struct TickStacks
        {
            private int _count, _endTick, _changedTick, _before;

            /// <summary>With what was added on this tick. For the screen.</summary>
            public readonly int CountAt(int now) => now < _endTick ? _count : 0;

            /// <summary>As it was when this tick began. For every rule.</summary>
            public readonly int CountBefore(int now) => now == _changedTick ? _before : CountAt(now);

            public void Add(int now, int more, int most, int ticks)
            {
                if (now != _changedTick)
                {
                    _before = CountAt(now);
                    _changedTick = now;
                    _count = _before;
                }
                _count = Math.Min(most, _count + more);
                _endTick = now + ticks;
            }

            public readonly void WriteTo(StateHasher hasher)
            {
                hasher.Add(_count);
                hasher.Add(_endTick);
                hasher.Add(_changedTick);
                hasher.Add(_before);
            }
        }

        /// <summary>
        /// The bleeding of one hero. A new wound takes the place of the old one, but not of its pulse on that very tick. Of two on the same tick the larger, then the
        /// lower number.
        /// </summary>
        internal struct BleedState
        {
            private int _sourceId, _startTick, _damage;

            // The pulse that the wound before this one still had on the tick of this one.
            private int _lastPulse, _lastSourceId;

            public void Open(int sourceId, int now, int damage)
            {
                if (_startTick != now) (_lastPulse, _lastSourceId) = PulseAt(now);
                else if (_damage > damage || _damage == damage && _sourceId < sourceId) return;
                (_sourceId, _startTick, _damage) = (sourceId, now, damage);
            }

            /// <summary>What the pulse of this tick does, and whose it is. The pulses together are exactly all of it.</summary>
            public readonly (int Damage, int SourceId) PulseAt(int now)
            {
                if (_sourceId == EntityIds.None) return (0, EntityIds.None);
                if (now == _startTick) return (_lastPulse, _lastSourceId);
                int since = now - _startTick, pulse = since / SpecTable.BleedEveryTicks;
                if (since <= 0 || since % SpecTable.BleedEveryTicks != 0 || pulse > SpecTable.BleedPulses) return (0, EntityIds.None);
                int damage = (int)((long)_damage * pulse / SpecTable.BleedPulses - (long)_damage * (pulse - 1) / SpecTable.BleedPulses);
                return (damage, damage > 0 ? _sourceId : EntityIds.None);
            }

            public readonly void WriteTo(StateHasher hasher)
            {
                hasher.Add(_sourceId);
                hasher.Add(_startTick);
                hasher.Add(_damage);
                hasher.Add(_lastPulse);
                hasher.Add(_lastSourceId);
            }
        }

        /// <summary>
        /// One taunt. A newer one takes the place of an older one from the next tick on. Of two on the same tick the nearer one counts, then the lower number: both shouted at him, so
        /// they are of one team, and no colour gains.
        /// </summary>
        internal struct TauntState
        {
            private int _sourceId, _startTick, _ticks, _lastSourceId;
            private long _distanceSquared;

            public readonly int SourceAt(int now)
            {
                if (_sourceId == EntityIds.None) return EntityIds.None;
                return now == _startTick ? _lastSourceId : now > _startTick && now <= _startTick + _ticks ? _sourceId : EntityIds.None;
            }

            public void Hear(int sourceId, int now, int ticks, long distanceSquared)
            {
                if (_sourceId == EntityIds.None || _startTick != now) _lastSourceId = SourceAt(now);
                else if (_distanceSquared < distanceSquared || _distanceSquared == distanceSquared && _sourceId <= sourceId) return;
                (_sourceId, _startTick, _ticks, _distanceSquared) = (sourceId, now, ticks, distanceSquared);
            }

            public readonly void WriteTo(StateHasher hasher)
            {
                hasher.Add(_sourceId);
                hasher.Add(_startTick);
                hasher.Add(_ticks);
                hasher.Add(_lastSourceId);
                hasher.Add(_distanceSquared);
            }
        }
    }
}

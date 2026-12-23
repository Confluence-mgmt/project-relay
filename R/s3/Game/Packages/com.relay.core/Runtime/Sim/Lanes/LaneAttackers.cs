using System;

namespace Relay.Sim
{
    /// <summary>
    /// The enemy heroes who hurt an ally lately, and until when that counts. A team has three heroes, so three places are
    /// enough, and nothing has to be allocated. The default value is nobody.
    /// </summary>
    internal struct LaneAttackers
    {
        private Entry _first, _second, _third;

        /// <summary>A place is free when its time is over. The end is not included.</summary>
        private struct Entry
        {
            public int HeroId;
            public int EndTick;

            public readonly bool Has(int heroId, int tick) => HeroId == heroId && tick < EndTick;

            public bool TryTake(int heroId, int tick)
            {
                if (HeroId != heroId && tick < EndTick) return false;
                HeroId = heroId;
                EndTick = tick + LaneNumbers.HelpTicks;
                return true;
            }

            public readonly void WriteTo(StateHasher hasher)
            {
                hasher.Add(HeroId);
                hasher.Add(EndTick);
            }
        }

        public readonly bool Has(int heroId, int tick) =>
            _first.Has(heroId, tick) || _second.Has(heroId, tick) || _third.Has(heroId, tick);

        /// <summary>Someone already here starts again.</summary>
        public void Add(int heroId, int tick)
        {
            if (heroId <= EntityIds.None) throw new ArgumentOutOfRangeException(nameof(heroId));
            // The own place first. Otherwise a hero could take a free one and be here twice.
            if (_second.Has(heroId, tick)) _second.TryTake(heroId, tick);
            else if (_third.Has(heroId, tick)) _third.TryTake(heroId, tick);
            else if (!_first.TryTake(heroId, tick) && !_second.TryTake(heroId, tick) && !_third.TryTake(heroId, tick))
                throw new InvalidOperationException("A fourth enemy hero. A team has three.");
        }

        public readonly void WriteTo(StateHasher hasher)
        {
            _first.WriteTo(hasher);
            _second.WriteTo(hasher);
            _third.WriteTo(hasher);
        }
    }
}

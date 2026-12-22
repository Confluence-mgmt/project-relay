namespace Relay.Sim
{
    /// <summary>
    /// Whether the match is over, and the ring of overtime (SPEC section 07). It only counts and asks: the rules are in
    /// <see cref="MatchResult"/> and <see cref="RingProgress"/>, and gates and cores themselves take no damage any more from 15:00 on
    /// (<see cref="StructureState.IsImmune"/>).
    /// </summary>
    public sealed class EndingStage : IEndingStage
    {
        /// <summary>The ring is in the middle of the map, (0, 0). Whoever has his middle on the edge is inside.</summary>
        public const int RingRadiusMm = 5_000;

        public void Judge(WorldState world, TickData tick)
        {
            StructureHp blue = HpOf(world, Team.Blue), red = HpOf(world, Team.Red);
            var status = MatchResult.Judge(world.Tick, blue, red, default);
            if (status == MatchStatus.Overtime)
            {
                if (world.Status != MatchStatus.Overtime) tick.Announce(world, MatchEventKind.OvertimeStarted);
                status = MatchResult.Judge(world.Tick, blue, red, CountRing(world, tick));
            }

            world.Status = status;
            if (world.IsOver) tick.Announce(world, MatchEventKind.MatchEnded, amount: (int)status, team: WinnerOf(status));
        }

        private static RingProgress CountRing(WorldState world, TickData tick)
        {
            int blue = 0, red = 0;
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || !Ranges.InRange(default, hero.Position, RingRadiusMm)) continue;
                if (hero.Team == Team.Blue) blue++;
                else red++;
            }

            var before = world.EndingMemory.Ring;
            var ring = before.Next(world.Tick, blue, red);
            world.EndingMemory.Ring = ring;
            if (ring.Holder != before.Holder) tick.Announce(world, MatchEventKind.RingChanged, team: ring.Holder);
            return ring;
        }

        private static StructureHp HpOf(WorldState world, Team team)
        {
            int core = 0, upper = 0, lower = 0;
            for (int i = 0; i < world.Structures.Length; i++)
            {
                ref readonly Structure structure = ref world.Structures[i];
                if (structure.Team != team) continue;
                if (structure.Kind == UnitKind.Core) core = structure.State.Hp;
                else if (structure.Lane == SmithLane.Upper) upper = structure.State.Hp;
                else lower = structure.State.Hp;
            }
            return new StructureHp(core, upper, lower);
        }

        private static Team? WinnerOf(MatchStatus status)
        {
            switch (status)
            {
                case MatchStatus.BlueWins: return Team.Blue;
                case MatchStatus.RedWins: return Team.Red;
                default: return null;
            }
        }
    }
}

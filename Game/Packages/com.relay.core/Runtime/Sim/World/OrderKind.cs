namespace Relay.Sim
{
    /// <summary>What a hero is doing about the player's last command.</summary>
    public enum OrderKind
    {
        /// <summary>Standing still: nothing ordered yet, stopped, arrived, or the target is gone. If the player wants it, he hits an enemy in reach (<see cref="SeatState.HitsBack"/>).</summary>
        None = 0,

        /// <summary>Walking to <see cref="HeroState.MoveGoal"/>.</summary>
        Move = 1,

        /// <summary>Attacking <see cref="HeroState.OrderTargetId"/> again and again, and following it when it is out of range. With a
        /// <see cref="HeroState.March"/> an attack-move picked it, and goes on afterwards.</summary>
        Attack = 2,

        /// <summary>Staying on this spot and attacking whoever comes into reach, without a step.</summary>
        Hold = 3,

        /// <summary>Walking to the end of the <see cref="HeroState.March"/> and attacking whoever is on the way.</summary>
        AttackMove = 4,
    }
}

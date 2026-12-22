namespace Relay.Sim
{
    /// <summary>What a hero is doing about the player's last command.</summary>
    public enum OrderKind
    {
        /// <summary>Standing still: nothing ordered yet, stopped, arrived, or the target is gone.</summary>
        None = 0,

        /// <summary>Walking to <see cref="HeroState.MoveGoal"/>.</summary>
        Move = 1,

        /// <summary>Attacking <see cref="HeroState.OrderTargetId"/> again and again, and following it when it is out of range.</summary>
        Attack = 2,

        /// <summary>Staying on this spot. In Phase 1 this acts like None.</summary>
        Hold = 3,
    }
}

namespace Relay.Sim
{
    /// <summary>The numbers on a hero's stat sheet (docs/design/STATS.md). "Bp" is a share in basis points, where 10,000 is 100%.</summary>
    public enum StatKind
    {
        Health = 0,
        Armor = 1,
        MagicResist = 2,
        AttackDamage = 3,
        AbilityPower = 4,

        /// <summary>Bp more attacks in the same time. Below zero for a hero who is slowed by his spec.</summary>
        AttackSpeed = 5,

        /// <summary>100 of it halves a cooldown.</summary>
        Haste = 6,

        /// <summary>Bp. The chance of a basic to be a crit (<see cref="CritDice"/>).</summary>
        CritChance = 7,

        /// <summary>Bp of what a basic really took.</summary>
        Lifesteal = 8,

        /// <summary>Armor of the target that does not count.</summary>
        Lethality = 9,

        /// <summary>Bp of the target's armor that does not count.</summary>
        ArmorPenetration = 10,

        /// <summary>Bp of the target's magic resist that does not count.</summary>
        MagicPenetration = 11,

        /// <summary>Millimetres a second.</summary>
        MoveSpeed = 12,

        /// <summary>Bp that a stun, root or taunt is shorter.</summary>
        Tenacity = 13,

        /// <summary>Bp that his heals and shields are stronger.</summary>
        HealPower = 14,
    }

    /// <summary>What kind of damage a hit does, so what the target has against it.</summary>
    public enum HitKind
    {
        /// <summary>Armor counts.</summary>
        Physical = 1,

        /// <summary>Magic resist counts.</summary>
        Magic = 2,

        /// <summary>Nothing counts. Only the fountain and the Smith.</summary>
        True = 3,
    }
}

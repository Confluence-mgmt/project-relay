using Relay.Protocol;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>What both duel bots work out before they press their ultimate, from what a player sees: the levels and the health.</summary>
    internal static class DragonMath
    {
        /// <summary>This shot would kill him now, by itself or because it finishes off whoever is left with too little.</summary>
        public static bool Finishes(ShotDef shot, HeroDef mine, HeroSnapshot me, HeroDef theirs, HeroSnapshot foe)
        {
            int damage = mine.Stats is HeroStats own && theirs.Stats is HeroStats his
                ? StatFormulas.Damage(own.At(me.Level).AmountOf(own.Ability(shot.Amount)), own.Ability(shot.Amount).Hit ?? HitKind.Physical, own.At(me.Level), his.At(foe.Level))
                : shot.Damage;
            return foe.Hp < damage + (long)foe.MaxHp * shot.ExecuteBelowBp / StatTable.FullBp;
        }
    }
}

using System;

namespace Relay.Sim
{
    /// <summary>
    /// The second lance (<see cref="UpgradeId.SecondLance"/>): after one that touched a hero the button is ready once more for a while. It is a charge like any other, so
    /// everybody who asks whether Q can be pressed gets the right answer, and the cooldown goes on beside it.
    /// </summary>
    internal static class Lances
    {
        /// <summary>When a tick begins, after the cooldowns: gives the charge, and takes it back when nobody used it in time.</summary>
        public static void Offer(HeroState hero, int now)
        {
            if (hero.Spec.Upgrade != UpgradeId.SecondLance || !(hero.ForSpecs is SpecHero me)) return;
            const int q = (int)AbilitySlot.Q;
            AbilityState state = hero.Abilities[q];
            bool isOpen = SpecRules.HasSecondLance(me, now);
            if (isOpen && !hero.Memory.HasOffer && state.Charges == 0)
            {
                hero.Memory.HasOffer = true;
                hero.Abilities[q] = new AbilityState(1, state.NextChargeTick, now);
            }
            else if (!isOpen && hero.Memory.HasOffer)
            {
                hero.Memory.HasOffer = false;
                if (state.NextChargeTick != 0) hero.Abilities[q] = new AbilityState(0, state.NextChargeTick, state.NextCastTick);
            }
        }

        /// <summary>She throws. Whether it is the second one is decided now.</summary>
        public static void Throw(HeroState hero, int castId)
        {
            if (!hero.Memory.HasOffer) return;
            hero.Memory.HasOffer = false;
            hero.Memory.SecondLanceCastId = castId;
            SpecRules.ThrewSecondLance(hero.ForSpecs!.Value);
        }

        /// <summary>Whether this shot of hers was the second one. It does a share of the damage and brings no third.</summary>
        public static bool IsSecond(HeroState? hero, int castId) => castId != 0 && hero?.Memory.SecondLanceCastId == castId;

        public static (int Damage, HitKind Kind) ShareOf((int Damage, HitKind Kind) hit) => (Math.Max(1, (int)((long)hit.Damage * SpecTable.SecondLanceBp / StatTable.FullBp)), hit.Kind);
    }
}

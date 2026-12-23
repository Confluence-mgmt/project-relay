using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>One of the four buttons, as the server last told about it.</summary>
    public readonly struct SkillButton
    {
        private SkillButton(AbilitySlot slot, int charges, int maxCharges, bool isReady, bool isLocked, bool isRunning, bool isHeld, double waitSeconds, float waitPart, double chargeSeconds, int fromLevel = 1)
        {
            Slot = slot;
            Charges = charges;
            MaxCharges = maxCharges;
            IsReady = isReady;
            IsLocked = isLocked;
            IsRunning = isRunning;
            IsHeld = isHeld;
            WaitSeconds = waitSeconds;
            WaitPart = waitPart;
            ChargeSeconds = chargeSeconds;
            FromLevel = fromLevel;
        }

        public AbilitySlot Slot { get; }
        public int Charges { get; }
        public int MaxCharges { get; }

        /// <summary>This hero has nothing on this button yet: Braum's R.</summary>
        public bool IsMissing => MaxCharges == 0;

        /// <summary>No cooldown is in the way. Only the server's own tick decides that, never the clock of this machine.</summary>
        public bool IsReady { get; }

        /// <summary>The hero does not have it yet: Dragon Kick below level 3.</summary>
        public bool IsLocked { get; }

        /// <summary>The level that opens it.</summary>
        public int FromLevel { get; }

        /// <summary>This very skill is being cast.</summary>
        public bool IsRunning { get; }

        /// <summary>Something else is in the way: another cast, a stun, a root for E, or death.</summary>
        public bool IsHeld { get; }

        /// <summary>Until <see cref="IsReady"/>. Above zero as long as it is not ready, unless there is nothing at all or it waits for a level.</summary>
        public double WaitSeconds { get; }

        /// <summary>The same from 1, just used, to 0.</summary>
        public float WaitPart { get; }

        /// <summary>Until one more charge is back. 0 when all are there.</summary>
        public double ChargeSeconds { get; }

        internal static SkillButton Of(HeroDef kit, OwnSnapshot own, AbilitySlot slot, int tick, double now, bool isAlive, bool isStunned, bool isRooted, bool hasBeacon = false)
        {
            AbilityState state = Beacons.ButtonOf(own.Abilities[(int)slot], hasBeacon);
            AbilityDef ability = kit.Ability(slot);
            if (ability == null) return new SkillButton(slot, 0, 0, false, false, false, true, 0, 0f, 0);
            if (state.IsLocked) return new SkillButton(slot, 0, ability.Charges, false, true, false, false, 0, 0f, 0, ability.FromLevel);
            int until = state.Charges > 0 ? state.NextCastTick : Math.Max(state.NextCastTick, state.NextChargeTick);
            bool isReady = tick >= until;
            int whole = state.Charges > 0 ? Math.Max(1, ability.TicksBetweenCasts) : ability.CooldownTicks;
            double wait = isReady ? 0 : Seconds(until);
            bool isRunning = own.Cast is CastSnapshot cast && cast.Slot == slot;
            bool isHeld = !isAlive || isStunned || (isRooted && slot == AbilitySlot.E) || (!isRunning && IsHolding(kit, own.Cast));
            return new SkillButton(slot, state.Charges, ability.Charges, isReady, false, isRunning, isHeld, wait,
                (float)Math.Min(1, wait * Simulation.TicksPerSecond / whole), state.NextChargeTick > tick ? Seconds(state.NextChargeTick) : 0);

            // The clock only makes the number run evenly between two snapshots. It never brings it to zero.
            double Seconds(int end) => Math.Max(1, end - Math.Max(now, tick)) / Simulation.TicksPerSecond;
        }

        // Whether another skill has to wait for this cast. One can leave a block that is held at any time (ruling R116), and a hit that was blocked
        // frees its hero (ruling R72): in a cast without a dash, that is all DashStopped can mean.
        private static bool IsHolding(HeroDef kit, CastSnapshot? running) =>
            running is CastSnapshot cast && !(kit.Ability(cast.Slot) is AbilityDef ability && (ability.Guard?.IsHeld == true || cast.DashStopped && !ability.Dash.HasValue));
    }

    /// <summary>
    /// What only this player is told about his own hero, ready to be shown: cooldowns, charges, shields and effects. All of it
    /// comes from the newest snapshot. An event or a pressed button changes nothing here (docs/MUST-HOLD.md, line 3).
    /// </summary>
    public sealed class OwnPanel
    {
        private readonly List<SkillButton> buttons = new List<SkillButton>();
        private readonly List<string> effects = new List<string>();
        private readonly KeptText stun = new KeptText(), root = new KeptText(), slow = new KeptText(), bonus = new KeptText();
        private readonly Func<HeroDef> kit;

        /// <param name="kit">Of the own hero. Null: Jinwoo's.</param>
        public OwnPanel(Func<HeroDef> kit = null) => this.kit = kit ?? (() => HeroKit.Guess);

        /// <summary>By <see cref="AbilitySlot"/>. Empty before the first snapshot.</summary>
        public IReadOnlyList<SkillButton> Buttons => buttons;

        /// <summary>Whose buttons they are.</summary>
        public HeroDef Kit { get; private set; } = HeroKit.Guess;

        /// <summary>What all shields together can still take.</summary>
        public int Shield { get; private set; }

        /// <summary>Stuns, roots, slows and the damage bonus, with the seconds that are left.</summary>
        public IReadOnlyList<string> Effects => effects;

        public bool IsAlive { get; private set; }

        /// <param name="newest">Null before the first snapshot.</param>
        /// <param name="heroId">The own one.</param>
        /// <param name="now"><see cref="ServerClock.Now"/>.</param>
        public void Read(SnapshotMessage newest, int heroId, double now)
        {
            buttons.Clear();
            effects.Clear();
            Shield = 0;
            IsAlive = false;
            if (newest == null || newest.Own == null) return;
            OwnSnapshot own = newest.Own;
            IsAlive = Interpolation.TryFind(newest, heroId, out var hero) && hero.Hp > 0;
            for (int i = 0; i < own.Shields.Count; i++)
                if (own.Shields[i].EndTick > newest.Tick) Shield += own.Shields[i].Amount;

            bool isStunned = Tell(StatusKind.Stun, "STUNNED", stun), isRooted = Tell(StatusKind.Root, "ROOTED", root);
            Tell(StatusKind.Slow, "SLOWED", slow);
            if (own.DamageBuff is DamageBuff buff && buff.EndTick > newest.Tick) effects.Add(bonus.Of(buff.BonusBp / 100 * 1_000_000L + Left(buff.EndTick), n => $"+{n / 1_000_000}% DAMAGE {DuelText.WaitOf(n % 1_000_000)}"));
            Kit = kit();
            for (int slot = 0; slot < AbilitySlots.Count; slot++)
                buttons.Add(SkillButton.Of(Kit, own, (AbilitySlot)slot, newest.Tick, now, IsAlive, isStunned, isRooted, Beacons.HasSecondPress(Kit.Ability((AbilitySlot)slot)) && newest.Mystic.Mine(newest.Tick).HasValue));

            bool Tell(StatusKind kind, string word, KeptText kept)
            {
                int end = 0;
                for (int i = 0; i < own.Statuses.Count; i++)
                    if (own.Statuses[i].Kind == kind) end = Math.Max(end, own.Statuses[i].EndTick);
                if (end <= newest.Tick) return false;
                effects.Add(kept.Of(Left(end), word, (tenths, what) => $"{what} {DuelText.WaitOf(tenths)}"));
                return true;
            }

            long Left(int end) => DuelText.Tenths(Math.Max(1, end - Math.Max(now, newest.Tick)) / Simulation.TicksPerSecond);
        }
    }
}

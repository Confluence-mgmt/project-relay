// Made by Tools/sound/make.py from Tools/sound/sounds.toml. Do not change it here.
namespace Relay.Game
{
    /// <summary>What sounds, in the order of <see cref="SoundTable.Sounds"/>.</summary>
    public enum Sound
    {
        Swing,
        BasicHit,
        Jab,
        QLast,
        GuardUp,
        Perfect,
        GuardHit,
        Dash,
        RLeap,
        RFlip,
        RKick,
        RDragon,
        RHit,
        RKill,
        Stun,
        Death,
        MinionHit,
        GateHit,
        Gold,
        ArrowShot,
        ArrowHit,
        ThreadShot,
        ThreadHit,
        Turn,
        Vault,
        RailAim,
        RailShot,
        RailHit,
        HeavySwing,
        BashHit,
        BashBig,
        Brace,
        Shoulder,
        Rampart,
        MinionClash,
        MinionShot,
        GateShot,
        CampStrike,
        Slam,
        GateFall,
        Takedown,
        SmithWarn,
        SmithWindup,
        SmithStrike,
        SealBreak,
        SmithKneel,
        ClaimStart,
        ClaimBroken,
        Claimed,
        DangerDeadly,
        DangerAimed,
        DangerGate,
        LowHealth,
        Crit,
        ItemSign,
        HornWave,
        HornRams,
        Overtime,
        Recall,
        RecallHome,
        RecallBroken,
        Ping,
        WindowOpen,
        WindowClose,
        Buy,
        Sell,
        Refused,
        Choose,
        Victory,
        Defeat,
    }

    /// <summary>A move of a hero with the sounds that belong to it, in the order of <see cref="SoundTable.Moves"/>.</summary>
    public enum SoundMove
    {
        Basic,
        Q,
        W,
        WParry,
        E,
        R,
        Stun,
        Death,
        Gold,
        KiteBasic,
        KiteQ,
        KiteW,
        KiteE,
        KiteR,
        BraumBasic,
        BraumQ,
        BraumW,
        BraumE,
        BraumR,
    }

    /// <summary>What sounds when, and how loud. The words are explained in Tools/sound/sounds.toml.</summary>
    public static class SoundTable
    {
        public const float OtherHero = -5f, Units = -9f, Pan = 0.35f, Full = 6f, Half = 14f, Silent = 26f, DullNear = 18000f, DullFar = 2500f;
        public const float DuckBy = -4f, DuckDown = 0.01f, DuckHold = 0.12f, DuckBack = 0.25f;
        public const int AtOnce = 12;

        public static readonly SoundDef[] Sounds =
        {
            new SoundDef("swing", takes: 4, volume: -10f, pitch: 0.6f, mark: 55f, rank: 3, most: 3, group: SoundGroup.Fight),
            new SoundDef("basic_hit", takes: 5, volume: -4f, pitch: 0.4f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("jab", takes: 4, volume: -5.5f, pitch: 0.25f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight, inOrder: true),
            new SoundDef("q_last", takes: 3, volume: -1f, pitch: 0.3f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight, ducks: true),
            new SoundDef("guard_up", takes: 3, volume: -5f, pitch: 0.4f, mark: 87f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("perfect", takes: 3, volume: -1f, pitch: 0.15f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight, ducks: true),
            new SoundDef("guard_hit", takes: 4, volume: -6f, pitch: 0.4f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("dash", takes: 3, volume: -6f, pitch: 0.4f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("r_leap", takes: 2, volume: -3f, pitch: 0.2f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("r_flip", takes: 2, volume: -5f, pitch: 0.4f, mark: 25f, rank: 3, most: 3, group: SoundGroup.Fight),
            new SoundDef("r_kick", takes: 2, volume: 0f, pitch: 0.2f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight, ducks: true),
            new SoundDef("r_dragon", takes: 2, volume: -8f, pitch: 0.2f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight, flight: true),
            new SoundDef("r_hit", takes: 2, volume: -1f, pitch: 0.2f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight, ducks: true),
            new SoundDef("r_kill", takes: 1, volume: -3f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("stun", takes: 2, volume: -3f, pitch: 0.2f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("death", takes: 2, volume: -4f, pitch: 0.2f, mark: 467f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("minion_hit", takes: 5, volume: -8f, pitch: 0.8f, mark: 0f, rank: 3, most: 3, group: SoundGroup.Fight),
            new SoundDef("gate_hit", takes: 3, volume: -4f, pitch: 0.4f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("gold", takes: 3, volume: -4f, pitch: 0.5f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("arrow_shot", takes: 5, volume: -6f, pitch: 0.5f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("arrow_hit", takes: 5, volume: -6f, pitch: 0.5f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("thread_shot", takes: 3, volume: -4f, pitch: 0.3f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("thread_hit", takes: 3, volume: -5f, pitch: 0.4f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("turn", takes: 2, volume: -4f, pitch: 0.4f, mark: 20f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("vault", takes: 3, volume: -6f, pitch: 0.4f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("rail_aim", takes: 1, volume: -3f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("rail_shot", takes: 2, volume: -1f, pitch: 0.2f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight, ducks: true),
            new SoundDef("rail_hit", takes: 2, volume: -1f, pitch: 0.2f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight, ducks: true),
            new SoundDef("heavy_swing", takes: 3, volume: -7f, pitch: 0.5f, mark: 60f, rank: 3, most: 3, group: SoundGroup.Fight),
            new SoundDef("bash_hit", takes: 4, volume: -4f, pitch: 0.4f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("bash_big", takes: 2, volume: -2f, pitch: 0.3f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("brace", takes: 2, volume: -5f, pitch: 0.3f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("shoulder", takes: 2, volume: -6f, pitch: 0.3f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("rampart", takes: 2, volume: -1f, pitch: 0.2f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight, ducks: true),
            new SoundDef("minion_clash", takes: 5, volume: -6f, pitch: 0.9f, mark: 0f, rank: 3, most: 3, group: SoundGroup.Fight),
            new SoundDef("minion_shot", takes: 3, volume: -7f, pitch: 0.9f, mark: 0f, rank: 3, most: 3, group: SoundGroup.Fight),
            new SoundDef("gate_shot", takes: 3, volume: -4f, pitch: 0.4f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("camp_strike", takes: 3, volume: -4f, pitch: 0.5f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("slam", takes: 2, volume: -2f, pitch: 0.3f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("gate_fall", takes: 1, volume: 0f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight, ducks: true),
            new SoundDef("takedown", takes: 1, volume: -2f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("smith_warn", takes: 1, volume: -2f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("smith_windup", takes: 1, volume: -3f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("smith_strike", takes: 2, volume: 0f, pitch: 0.2f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight, ducks: true),
            new SoundDef("seal_break", takes: 2, volume: -1f, pitch: 0.2f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight, ducks: true),
            new SoundDef("smith_kneel", takes: 1, volume: -1f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("claim_start", takes: 1, volume: -3f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("claim_broken", takes: 1, volume: -3f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("claimed", takes: 1, volume: -1f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight, ducks: true),
            new SoundDef("danger_deadly", takes: 1, volume: 0f, pitch: 0f, mark: 0f, rank: 0, most: 3, group: SoundGroup.Fight, ducks: true),
            new SoundDef("danger_aimed", takes: 1, volume: -1f, pitch: 0f, mark: 0f, rank: 0, most: 3, group: SoundGroup.Fight, ducks: true),
            new SoundDef("danger_gate", takes: 1, volume: -2f, pitch: 0f, mark: 0f, rank: 0, most: 3, group: SoundGroup.Fight),
            new SoundDef("low_health", takes: 1, volume: -2f, pitch: 0f, mark: 0f, rank: 0, most: 3, group: SoundGroup.Fight),
            new SoundDef("crit", takes: 3, volume: -1f, pitch: 0.3f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("item_sign", takes: 3, volume: -4f, pitch: 0.4f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("horn_wave", takes: 1, volume: -5f, pitch: 0f, mark: 70f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("horn_rams", takes: 1, volume: -4f, pitch: 0f, mark: 70f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("overtime", takes: 1, volume: -1f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Fight),
            new SoundDef("recall", takes: 1, volume: -5f, pitch: 0f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("recall_home", takes: 1, volume: -4f, pitch: 0f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("recall_broken", takes: 1, volume: -4f, pitch: 0f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Fight),
            new SoundDef("ping", takes: 2, volume: -3f, pitch: 0.2f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Interface),
            new SoundDef("window_open", takes: 1, volume: -3f, pitch: 0.2f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Interface),
            new SoundDef("window_close", takes: 1, volume: -3f, pitch: 0.2f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Interface),
            new SoundDef("buy", takes: 2, volume: -3f, pitch: 0.3f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Interface),
            new SoundDef("sell", takes: 1, volume: -3f, pitch: 0.3f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Interface),
            new SoundDef("refused", takes: 1, volume: -3f, pitch: 0.2f, mark: 0f, rank: 2, most: 3, group: SoundGroup.Interface),
            new SoundDef("choose", takes: 1, volume: -2f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Interface),
            new SoundDef("victory", takes: 1, volume: -1f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Interface),
            new SoundDef("defeat", takes: 1, volume: -2f, pitch: 0f, mark: 0f, rank: 1, most: 3, group: SoundGroup.Interface),
        };

        public static readonly SoundRow[][] Moves =
        {
            new[] // basic
            {
                new SoundRow(Sound.Swing, at: 5.2f, hit: 0),
                new SoundRow(Sound.BasicHit, at: 6f, hit: 1, minion: Sound.MinionHit, gate: Sound.GateHit, crit: Sound.Crit),
            },
            new[] // q
            {
                new SoundRow(Sound.Swing, at: 4.2f, hit: 0),
                new SoundRow(Sound.Swing, at: 13.2f, hit: 0),
                new SoundRow(Sound.Swing, at: 22.2f, hit: 0),
                new SoundRow(Sound.Swing, at: 31.2f, hit: 0),
                new SoundRow(Sound.Swing, at: 47.2f, hit: 0),
                new SoundRow(Sound.Jab, at: 5f, hit: 1),
                new SoundRow(Sound.Jab, at: 14f, hit: 2),
                new SoundRow(Sound.Jab, at: 23f, hit: 3),
                new SoundRow(Sound.Jab, at: 32f, hit: 4),
                new SoundRow(Sound.QLast, at: 48f, hit: 5),
            },
            new[] // w
            {
                new SoundRow(Sound.GuardUp, at: 2.6f, hit: 0),
            },
            new[] // w_parry
            {
                new SoundRow(Sound.Perfect, at: 0f, hit: 0, again: Sound.GuardHit),
            },
            new[] // e
            {
                new SoundRow(Sound.Dash, at: 0.5f, hit: 0),
            },
            new[] // r
            {
                new SoundRow(Sound.RLeap, at: 2.5f, hit: 0),
                new SoundRow(Sound.RFlip, at: 4.4f, hit: 0),
                new SoundRow(Sound.RKick, at: 12f, hit: 0),
                new SoundRow(Sound.RDragon, at: 12f, hit: 0),
                new SoundRow(Sound.RHit, at: 0f, hit: 1, also: Sound.RKill),
            },
            new[] // stun
            {
                new SoundRow(Sound.Stun, at: 0f, hit: 0),
            },
            new[] // death
            {
                new SoundRow(Sound.Death, at: 14f, hit: 0),
            },
            new[] // gold
            {
                new SoundRow(Sound.Gold, at: 2.4f, hit: 0),
            },
            new[] // kite_basic
            {
                new SoundRow(Sound.ArrowShot, at: 6f, hit: 0),
                new SoundRow(Sound.ArrowHit, at: 0f, hit: 1, gate: Sound.GateHit, crit: Sound.Crit),
            },
            new[] // kite_q
            {
                new SoundRow(Sound.ThreadShot, at: 6f, hit: 0),
                new SoundRow(Sound.ThreadHit, at: 0f, hit: 1),
            },
            new[] // kite_w
            {
                new SoundRow(Sound.Turn, at: 0.6f, hit: 0),
            },
            new[] // kite_e
            {
                new SoundRow(Sound.Vault, at: 0f, hit: 0),
            },
            new[] // kite_r
            {
                new SoundRow(Sound.RailAim, at: 0f, hit: 0),
                new SoundRow(Sound.RailShot, at: 24f, hit: 0),
                new SoundRow(Sound.RailHit, at: 0f, hit: 1),
            },
            new[] // braum_basic
            {
                new SoundRow(Sound.HeavySwing, at: 7.8f, hit: 0),
                new SoundRow(Sound.BashHit, at: 9f, hit: 1, minion: Sound.MinionHit, gate: Sound.GateHit, crit: Sound.Crit),
            },
            new[] // braum_q
            {
                new SoundRow(Sound.HeavySwing, at: 4.8f, hit: 0),
                new SoundRow(Sound.BashBig, at: 6f, hit: 1),
            },
            new[] // braum_w
            {
                new SoundRow(Sound.Brace, at: 1f, hit: 0),
            },
            new[] // braum_e
            {
                new SoundRow(Sound.Shoulder, at: 1f, hit: 0),
                new SoundRow(Sound.BashBig, at: 0f, hit: 1),
            },
            new[] // braum_r
            {
                new SoundRow(Sound.Rampart, at: 17f, hit: 0),
                new SoundRow(Sound.BashBig, at: 0f, hit: 1),
            },
        };
    }
}

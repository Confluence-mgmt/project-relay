namespace Relay.Sim
{
    /// <summary>
    /// How well a bot plays. Every strength has the same hero, the same gold and the same eyes. They differ in what separates people:
    /// how fast they react, how often they think again, how exactly they hit, how well they judge a fight and how far they plan.
    /// The shape is Dota's, whose easier bots wait longer, press less often and miss last hits by some tenths of a second.
    /// </summary>
    public sealed class BotSkill
    {
        /// <summary>Slow, sees half of what happens, fights at the wrong moment, and never leaves its lane to help.</summary>
        public static readonly BotSkill Beginner = new BotSkill("beginner", thinkTicks: 18, reactionTicks: 20, commandGapTicks: 12, lastHitErrorHp: 110,
            aimErrorDegrees: 16, guardPercent: 15, guardErrorTicks: 6, pressPercent: 30, misjudgePercent: 40, plans: false);

        /// <summary>Knows the game. About what most people who play now and then can do.</summary>
        public static readonly BotSkill Regular = new BotSkill("regular", thinkTicks: 12, reactionTicks: 12, commandGapTicks: 8, lastHitErrorHp: 50,
            aimErrorDegrees: 8, guardPercent: 40, guardErrorTicks: 3, pressPercent: 60, misjudgePercent: 20, plans: true);

        /// <summary>Quick and exact, but only as quick as a good player: a quarter of a second, and at most six orders a second.</summary>
        public static readonly BotSkill Strong = new BotSkill("strong", thinkTicks: 6, reactionTicks: 8, commandGapTicks: 5, lastHitErrorHp: 10,
            aimErrorDegrees: 3, guardPercent: 75, guardErrorTicks: 1, pressPercent: 90, misjudgePercent: 8, plans: true);

        private BotSkill(string name, int thinkTicks, int reactionTicks, int commandGapTicks, int lastHitErrorHp, int aimErrorDegrees,
            int guardPercent, int guardErrorTicks, int pressPercent, int misjudgePercent, bool plans)
        {
            Name = name;
            ThinkTicks = thinkTicks;
            ReactionTicks = reactionTicks;
            CommandGapTicks = commandGapTicks;
            LastHitErrorHp = lastHitErrorHp;
            AimErrorDegrees = aimErrorDegrees;
            GuardPercent = guardPercent;
            GuardErrorTicks = guardErrorTicks;
            PressPercent = pressPercent;
            MisjudgePercent = misjudgePercent;
            Plans = plans;
        }

        public string Name { get; }

        /// <summary>From one decision to the next. A multiple of <see cref="BotCrew.PeriodTicks"/>.</summary>
        public int ThinkTicks { get; }

        /// <summary>A foe, a cast or a shot is only noticed after it could be seen for this long.</summary>
        public int ReactionTicks { get; }

        /// <summary>Never two orders closer together than this.</summary>
        public int CommandGapTicks { get; }

        /// <summary>A last hit is tried this many HP too early or too late, at most.</summary>
        public int LastHitErrorHp { get; }

        /// <summary>To either side, at most.</summary>
        public int AimErrorDegrees { get; }

        /// <summary>How often it answers a blow it has noticed.</summary>
        public int GuardPercent { get; }

        public int GuardErrorTicks { get; }

        /// <summary>How often it presses a button in a thought in which that makes sense.</summary>
        public int PressPercent { get; }

        /// <summary>How far off its feeling for a fight is, either way, at most. It changes every ten seconds.</summary>
        public int MisjudgePercent { get; }

        /// <summary>Helps other lanes, moves together later in the match and saves gates and cores.</summary>
        public bool Plans { get; }

        public static BotSkill? Find(string name)
        {
            foreach (var skill in new[] { Beginner, Regular, Strong })
                if (skill.Name == name) return skill;
            return null;
        }

        public int Variant;
        public BotSkill V(int v) { var c = (BotSkill)MemberwiseClone(); c.Variant = v; return c; }
        public override string ToString() => Name + (Variant == 0 ? "" : "/" + Variant);
    }
}

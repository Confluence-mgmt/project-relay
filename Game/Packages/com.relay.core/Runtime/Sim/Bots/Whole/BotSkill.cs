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
        public static readonly BotSkill Beginner = Env("BEGINNER") ?? new BotSkill("beginner", thinkTicks: 18, reactionTicks: 20, commandGapTicks: 12, lastHitErrorHp: 110,
            aimErrorDegrees: 16, guardPercent: 15, guardErrorTicks: 6, pressPercent: 30, misjudgePercent: 40, planPercent: 0, latePlanPercent: 0);

        /// <summary>Knows the game. About what most people who play now and then can do.</summary>
        public static readonly BotSkill Regular = Env("REGULAR") ?? new BotSkill("regular", thinkTicks: 12, reactionTicks: 12, commandGapTicks: 8, lastHitErrorHp: 50,
            aimErrorDegrees: 8, guardPercent: 40, guardErrorTicks: 3, pressPercent: 60, misjudgePercent: 20, planPercent: 100);

        /// <summary>Quick and exact, but only as quick as a good player: a quarter of a second, and at most six orders a second.</summary>
        public static readonly BotSkill Strong = Env("STRONG") ?? new BotSkill("strong", thinkTicks: 6, reactionTicks: 8, commandGapTicks: 5, lastHitErrorHp: 10,
            aimErrorDegrees: 3, guardPercent: 75, guardErrorTicks: 1, pressPercent: 90, misjudgePercent: 8, planPercent: 100);

        private static BotSkill? Env(string who) { var t = System.Environment.GetEnvironmentVariable("SK_" + who); if (string.IsNullOrEmpty(t)) return null; var a = System.Array.ConvertAll(t.Split(','), int.Parse);
            return new BotSkill(who.ToLowerInvariant(), a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7], a[8], a[9], a[10], a[11], a[12], a[13], a[14], a[15], a[16], a[17]); }
        private BotSkill(string name, int thinkTicks, int reactionTicks, int commandGapTicks, int lastHitErrorHp, int aimErrorDegrees,
            int guardPercent, int guardErrorTicks, int pressPercent, int misjudgePercent, int planPercent,
            int slipPercent = 0, int fidgetPercent = 0, int noticeTicks = 0, int hesitateTicks = 0, int homePercent = BotState.RetreatPercent, int bravePercent = 0, int restTicks = 0, int latePlanPercent = 100)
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
            PlanPercent = planPercent;
            SlipPercent = slipPercent;
            FidgetPercent = fidgetPercent;
            NoticeTicks = noticeTicks;
            HesitateTicks = hesitateTicks;
            HomePercent = homePercent;
            BravePercent = bravePercent;
            RestTicks = restTicks;
            LatePlanPercent = latePlanPercent;
        }

        public string Name { get; }

        /// <summary>From one decision to the next. A multiple of <see cref="BotCrew.PeriodTicks"/>.</summary>
        public int ThinkTicks { get; }

        /// <summary>A foe or a cast is only noticed after it could be seen for this long. The shot belongs to the cast.</summary>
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

        /// <summary>
        /// How much of the time it thinks of the whole map: helps other lanes, moves together later in the match, saves gates and cores, walks around a block.
        /// The rest of the time it sees only what is in front of it. It changes every half minute.
        /// </summary>
        public int PlanPercent { get; }

        /// <summary>The same from <see cref="LateTick"/> on, when even people who play now and then go together to end it.</summary>
        public int LatePlanPercent { get; }

        /// <summary>9:00.</summary>
        public const int LateTick = 9 * 60 * Simulation.TicksPerSecond;

        /// <summary>
        /// How often a click on someone lands beside him, and the hero takes a step there instead. The hand of a person needs time and misses small things
        /// (Fitts). A bot names its target, so without this it never misses.
        /// </summary>
        public int SlipPercent { get; }

        /// <summary>How often it moves on a moment too early, and its own blow never lands.</summary>
        public int FidgetPercent { get; }

        /// <summary>Up to this long until it sees that a button is ready again.</summary>
        public int NoticeTicks { get; }

        /// <summary>From a foe in reach to the decision to fight. Being hit ends it.</summary>
        public int HesitateTicks { get; }

        /// <summary>Below this share of its HP it goes home. Who is greedy goes too late.</summary>
        public int HomePercent { get; }

        /// <summary>By how much it overrates itself in a fight, on top of <see cref="MisjudgePercent"/>.</summary>
        public int BravePercent { get; }

        /// <summary>
        /// After a button it needs this long until it thinks of the next one. Dota's easy bots rest for 6 seconds, the medium ones for 3
        /// (developer.valvesoftware.com, Dota Bot Scripting). Guards do not wait.
        /// </summary>
        public int RestTicks { get; }

        public static BotSkill? Find(string name)
        {
            foreach (var skill in new[] { Beginner, Regular, Strong })
                if (skill.Name == name) return skill;
            return null;
        }

        public override string ToString() => Name;
    }
}

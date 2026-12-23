namespace Relay.Sim
{
    /// <summary>
    /// How well a bot plays. Every strength has the same hero, the same gold and the same eyes. They differ in what separates people:
    /// how fast they react, how often they think again, how exactly they hit, how well they judge a fight and how far they plan.
    /// The shape is Dota's, whose easier bots wait longer, press less often and miss last hits by some tenths of a second.
    /// </summary>
    public sealed class BotSkill
    {
        // Who they stand for, and how they were set, is in docs/design/BOTS.md. A bot names its target and holds an order perfectly, so quick eyes alone
        // made even the slowest one better than people: three average ones of the playtest won 2 of 40. What makes the levels now is the hand.

        /// <summary>
        /// Somebody in his first ten matches. Knows what the buttons do, but presses one, looks what it did, and thinks of the next one much later. Clicks beside
        /// people, moves on before the blow has landed, thinks he is stronger than he is, goes home too late, and forgets the map. He never just stands there.
        /// </summary>
        public static readonly BotSkill Beginner = new BotSkill("beginner", thinkTicks: 24, reactionTicks: 24, commandGapTicks: 15, lastHitErrorHp: 130,
            aimErrorDegrees: 20, guardPercent: 10, guardErrorTicks: 8, pressPercent: 25, misjudgePercent: 40, planPercent: 5, latePlanPercent: 30, sensePercent: 5,
            slipPercent: 50, fidgetPercent: 45, noticeTicks: 150, hesitateTicks: 30, homePercent: 20, bravePercent: 20, restTicks: 180, smithPercent: 35, smithFromTicks: 240);

        /// <summary>Has played some twenty matches. Nearer to the beginner than to the regular one, and a fair fight for three average people (T-120).</summary>
        public static readonly BotSkill Casual = new BotSkill("casual", thinkTicks: 24, reactionTicks: 23, commandGapTicks: 14, lastHitErrorHp: 125,
            aimErrorDegrees: 19, guardPercent: 12, guardErrorTicks: 8, pressPercent: 26, misjudgePercent: 40, planPercent: 6, latePlanPercent: 43, sensePercent: 13,
            slipPercent: 48, fidgetPercent: 42, noticeTicks: 135, hesitateTicks: 28, homePercent: 21, bravePercent: 20, restTicks: 165, smithPercent: 42, smithFromTicks: 190);

        /// <summary>Plays now and then and knows the game. Does the same wrong things less often, and late in the match goes with the others to end it.</summary>
        public static readonly BotSkill Regular = new BotSkill("regular", thinkTicks: 18, reactionTicks: 20, commandGapTicks: 12, lastHitErrorHp: 110,
            aimErrorDegrees: 16, guardPercent: 20, guardErrorTicks: 6, pressPercent: 30, misjudgePercent: 40, planPercent: 10, latePlanPercent: 85, sensePercent: 40,
            slipPercent: 40, fidgetPercent: 30, noticeTicks: 90, hesitateTicks: 20, homePercent: 24, bravePercent: 20, restTicks: 120, smithPercent: 60, smithFromTicks: 0);

        /// <summary>Plays every evening. Still a person: misses three clicks in ten, rests between two buttons, and until 9:00 mostly thinks
        /// of his own lane. But he knows when a chase is lost, when a block is up and when to leave a gate.</summary>
        public static readonly BotSkill Strong = new BotSkill("strong", thinkTicks: 12, reactionTicks: 12, commandGapTicks: 10, lastHitErrorHp: 80,
            aimErrorDegrees: 12, guardPercent: 45, guardErrorTicks: 4, pressPercent: 40, misjudgePercent: 35, planPercent: 15, latePlanPercent: 100, sensePercent: 90,
            slipPercent: 30, fidgetPercent: 20, noticeTicks: 60, hesitateTicks: 12, homePercent: 28, bravePercent: 10, restTicks: 75, smithPercent: 85, smithFromTicks: -240);

        /// <summary>
        /// Nobody's opponent: eyes and orders of a good player and none of the mistakes of a hand. For tests of what a bot decides, and for comparing two sets of
        /// rules, where mistakes only blur the picture. Until T-097 this was the strong one.
        /// </summary>
        public static readonly BotSkill Exact = new BotSkill("exact", thinkTicks: 6, reactionTicks: 8, commandGapTicks: 5, lastHitErrorHp: 10,
            aimErrorDegrees: 3, guardPercent: 75, guardErrorTicks: 1, pressPercent: 90, misjudgePercent: 8, planPercent: 100, latePlanPercent: 100, sensePercent: 100,
            slipPercent: 0, fidgetPercent: 0, noticeTicks: 0, hesitateTicks: 0, homePercent: BotState.RetreatPercent, bravePercent: 0, restTicks: 0, smithPercent: 100, smithFromTicks: -300);

        private BotSkill(string name, int thinkTicks, int reactionTicks, int commandGapTicks, int lastHitErrorHp, int aimErrorDegrees,
            int guardPercent, int guardErrorTicks, int pressPercent, int misjudgePercent, int planPercent, int latePlanPercent, int sensePercent,
            int slipPercent, int fidgetPercent, int noticeTicks, int hesitateTicks, int homePercent, int bravePercent, int restTicks, int smithPercent, int smithFromTicks)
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
            SensePercent = sensePercent;
            SmithPercent = smithPercent;
            SmithFromTicks = smithFromTicks;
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
        /// How much of the time before <see cref="LateTick"/> it thinks of the whole map: helps other lanes, goes in with a wave, saves gates and cores, hits a gate
        /// that falls soon. The rest of the time it plays its own lane or its camps. It is thrown for every half minute.
        /// </summary>
        public int PlanPercent { get; }

        /// <summary>The same from <see cref="LateTick"/> on, when even people who play now and then go together to end it.</summary>
        public int LatePlanPercent { get; }

        /// <summary>
        /// How much of the time it knows better in a fight: gives up a chase that is lost, walks around a raised block, and leaves a gate while it can still survive
        /// the way out. Thrown for every ten seconds. It has nothing to do with the map, so it is not part of <see cref="PlanPercent"/>.
        /// </summary>
        public int SensePercent { get; }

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

        /// <summary>How often it has the Smith in mind at all, thrown for each of his visits, and how often it is ready for one of his strikes.</summary>
        public int SmithPercent { get; }

        /// <summary>When it sets out for him, counted from his coming. A beginner only when he has long been there, a good player before.</summary>
        public int SmithFromTicks { get; }

        public static BotSkill? Find(string name)
        {
            foreach (var skill in new[] { Beginner, Casual, Regular, Strong, Exact })
                if (skill.Name == name) return skill;
            return null;
        }

        public override string ToString() => Name;
    }
}

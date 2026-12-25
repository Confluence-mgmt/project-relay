namespace Relay.Sim
{
    /// <summary>
    /// The stages of one match. The real ones unless a test puts in others. The last six only run in a match with a <see cref="MatchField"/>.
    /// Never share one between two matches.
    /// </summary>
    public sealed class StageSet
    {
        public ICommandIntake Intake { get; set; } = new CommandIntake();
        public IMovementStage Movement { get; set; } = new MovementStage();
        public ICombatStage Combat { get; set; } = new CombatStage();
        public ICastingStage Casting { get; set; } = new CastingStage();
        public IProjectileStage Projectiles { get; set; } = new ProjectileStage();
        public IRecallStage Recall { get; set; } = new RecallStage();
        public ILaneStage Lanes { get; set; } = new LaneStage();
        public ICampStage Camps { get; set; } = new CampStage();
        public ISmithStage Smith { get; set; } = new SmithStage();
        public IEconomyStage Economy { get; set; } = new EconomyStage();
        public ISpecStage Specs { get; set; } = new SpecStage();
        public IEndingStage Ending { get; set; } = new EndingStage();
    }
}

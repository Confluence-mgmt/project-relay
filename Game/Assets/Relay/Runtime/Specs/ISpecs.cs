using Relay.Sim;

namespace Relay.Game
{
    /// <summary>Two ways to choose from, now.</summary>
    public readonly struct SpecOffer
    {
        /// <param name="left">What is taken when nobody chooses.</param>
        /// <param name="ticksLeft">Until everybody sees it and it begins.</param>
        /// <param name="picked">What the server has taken. Null as long as he has not chosen.</param>
        public SpecOffer(HeroSpec left, HeroSpec right, int ticksLeft, ChoiceSide? picked = null)
        {
            Left = left;
            Right = right;
            TicksLeft = ticksLeft;
            Picked = picked;
        }

        public HeroSpec Left { get; }
        public HeroSpec Right { get; }
        public int TicksLeft { get; }
        public ChoiceSide? Picked { get; }

        public HeroSpec Of(ChoiceSide side) => side == ChoiceSide.Left ? Left : Right;
    }

    /// <summary>
    /// All that the window for the specs knows, and the one thing that it can ask for. Everything in here is what the server said, never a guess. The window
    /// decides nothing: when one can choose, what is still secret and what happens without a choice are answered here.
    /// </summary>
    public interface ISpecs
    {
        /// <summary>Null while there is nothing to choose, from the deadline on, and once the match has a result.</summary>
        SpecOffer? Offer { get; }

        /// <summary>Whether the match has a result. Then the window is gone, whatever is offered: nothing may lie on the end of the match, and nothing is chosen any more.</summary>
        bool IsOver { get; }

        /// <summary>Whether he hit a hero or was hurt by one just now. Then the window makes itself small.</summary>
        bool IsFighting { get; }

        /// <summary>Then the seconds until he is back stand in the middle, and the cards leave room for them.</summary>
        bool IsDead { get; }

        /// <summary>
        /// Whether 1 and 2 mean something else just now: during the own claim at the Smith they send the rams up or down. A choice is for the whole match, so
        /// then only a click makes it. Whoever pressed 1 for the rams must not find himself with a spec.
        /// <para>It must be true from the moment on when he presses F for the claim, not only from the server's answer, and until the claim is over: in between lies
        /// a whole way to the server and back, in which he already presses 1 or 2 for the rams. If the claim is refused, it is false again. After each change
        /// the window is deaf for <see cref="SpecWindow.DeafSeconds"/>.</para>
        /// </summary>
        bool AreKeysTaken { get; }

        /// <summary>What this player may know of him (<see cref="SpecChoice.KnownTo"/>): the own team's at once, the enemy's from the deadline on. The plain hero for all else.
        /// Asked on every frame, so keep it: <see cref="SpecChoice.Of"/> and the constructor of <see cref="HeroSpec"/> make something new each time.</summary>
        HeroSpec Of(int seat);

        /// <summary>He wants this one. The answer is an offer with <see cref="SpecOffer.Picked"/>.</summary>
        void Pick(ChoiceSide side);
    }
}

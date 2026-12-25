using Relay.Sim;

namespace Relay.Client
{
    /// <summary>An order the player gave that the server has not answered yet.</summary>
    internal sealed class OwnOrder
    {
        public OwnOrder(Verb verb, int targetId, Vec2 aim)
        {
            Verb = verb;
            TargetId = targetId;
            Aim = aim;
        }

        public Verb Verb { get; }
        public int TargetId { get; }
        public Vec2 Aim { get; }

        /// <summary>Where the target was seen when it was given. Null for an order without one.</summary>
        public Vec2? TargetPlace { get; set; }

        /// <summary>The number it was sent with. 0 while it was not sent.</summary>
        public int Sequence { get; set; }

        /// <summary>The tick on which the client carries it out by itself.</summary>
        public int Tick { get; set; }

        /// <summary>When its tick began here, on the client's own clock in ticks. It goes out in the same moment. Null before that, and before the match runs.</summary>
        public double? SentAt { get; set; }

        /// <summary>The server has said no. So it never waits there.</summary>
        public bool IsRefused { get; set; }

        /// <summary>Carried out since the last snapshot was loaded.</summary>
        public bool IsDone { get; set; }
    }
}

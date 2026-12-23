using System;
using System.Collections.Generic;

namespace Relay.Client
{
    /// <summary>
    /// How far ahead of what it hears the client must live, so that an order is carried out here on the same tick as on the server.
    /// It runs evenly: a wrong guess is caught up slowly, and only a big one at once.
    /// <para>The server says no times. But it carries out an order on the first tick after it arrives, and every snapshot says which orders it has read, so
    /// each answer says between which two moments of the server the order came in. Several of them together leave little room.</para>
    /// <para><b>The aim is the middle of a tick.</b> An order that comes in right when the server's tick begins is carried out a tick earlier or later
    /// by the smallest accident, and then a dash is a whole step off (docs/design/PING.md).</para>
    /// </summary>
    internal sealed class LeadClock
    {
        private const int Snapshots = 9, Orders = 24;

        // Of so many answers one may be wrong: now and then a packet is lost, and an order comes with the next one.
        private const int AnswersForOneWrong = 9;

        // The answers that are kept in any case when they no longer fit together.
        private const int FewestOrders = 3;

        // The first guess is one packet each way. When that took longer than the first number, one was lost and sent again, and the
        // time says nothing. Then a usual one is the better guess, and a few orders later it is right anyway.
        private const double BelievedRoundTrip = 8, UsualRoundTrip = 3;
        private const double JumpTicks = 15;

        // Shares of the speed of time, for every tick it is off, and at most. A few percent nobody sees in a walk.
        private const double CatchUp = 0.05, MostCatchUp = 0.25;

        // How fast it learns how long a frame takes, and the longest that counts, in ticks.
        private const double FrameShare = 0.05, LongestFrame = 0.8;

        private readonly Queue<double> _snapshots = new Queue<double>();
        private readonly Queue<(double From, double To)> _orders = new Queue<(double, double)>();
        private readonly List<double> _sorted = new List<double>();
        private double _roundTrip, _frame;
        private bool _isRoundTripKnown;
        private double? _last;

        /// <summary>The moment that is drawn, in server ticks. In this time tick n is walked from n to n + 1.</summary>
        public double Now { get; private set; }

        public void HeardRoundTrip(double ticks)
        {
            _isRoundTripKnown = ticks <= BelievedRoundTrip;
            _roundTrip = _isRoundTripKnown ? ticks : UsualRoundTrip;
        }

        public void HeardSnapshot(double clock, int tick)
        {
            if (_snapshots.Count == Snapshots) _snapshots.Dequeue();
            _snapshots.Enqueue(tick - clock);
        }

        /// <summary>The server has carried out an order.</summary>
        /// <param name="sentAt">On the client's own clock, in ticks.</param>
        /// <param name="from">The first tick on which it can have done so.</param>
        /// <param name="to">The first tick on which it cannot any more.</param>
        public void HeardAnswer(double sentAt, int from, int to)
        {
            if (_orders.Count == Orders) _orders.Dequeue();
            _orders.Enqueue((from - sentAt, to - sentAt));
            // When they contradict each other the line has changed, and the old ones are about another one.
            while (_orders.Count > FewestOrders && Answered() is var (least, most) && least > most)
            {
                _orders.Dequeue();
                _isRoundTripKnown = false;
            }
        }

        public void Run(double clock, double limit)
        {
            double passed = clock - (_last ?? clock);
            _last = clock;
            if (passed > 0) _frame += (Math.Min(passed, LongestFrame) - _frame) * FrameShare;
            double next = Now + passed;
            double off = Wanted(clock) - next;
            double most = passed * Math.Min(MostCatchUp, Math.Max(CatchUp, Math.Abs(off) * CatchUp));
            next += Math.Max(-most, Math.Min(most, off));
            Now = Math.Max(Now, Math.Min(next, limit));
        }

        /// <summary>When it is too far off to catch up slowly. Only a snapshot can tell, so call it only with one.</summary>
        public void JumpIfFarOff(double clock, int newestTick, bool isForced)
        {
            _last = clock;
            double wanted = Math.Max(newestTick, Wanted(clock));
            if (isForced || Math.Abs(wanted - Now) > JumpTicks || Now < newestTick) Now = wanted;
        }

        /// <summary>
        /// An order goes out on the first frame after its tick has begun here, on average half a frame later. With this it comes in, on average, in the middle
        /// of the same tick there.
        /// </summary>
        private double Wanted(double clock)
        {
            double quickest = double.NegativeInfinity;
            foreach (double sample in _snapshots) quickest = Math.Max(quickest, sample);
            if (_snapshots.Count == 0) quickest = 0;
            // Never behind the quickest snapshot, or a snapshot would be from later than what is drawn.
            return clock + Math.Max(quickest, ArrivalOf(quickest) - 0.5 + _frame / 2);
        }

        /// <summary>The moment of the server, minus the clock here, at which something that is sent now comes in there.</summary>
        private double ArrivalOf(double quickest)
        {
            // The answer to the join waited there for the next tick, which is anything from nothing to a whole one, and here for the next frame.
            double to = quickest + _roundTrip - 0.75 * _frame, from = to - 1;
            if (_orders.Count > 0)
            {
                var (answeredFrom, answeredTo) = Answered();
                // The join narrows it down, as long as the line is still the same.
                bool fits = _isRoundTripKnown && Math.Max(from, answeredFrom) < Math.Min(to, answeredTo);
                (from, to) = fits ? (Math.Max(from, answeredFrom), Math.Min(to, answeredTo)) : (answeredFrom, answeredTo);
            }
            return (from + to) / 2;
        }

        /// <summary>What nearly all answers agree on. The first is larger than the second when they do not.</summary>
        private (double From, double To) Answered()
        {
            int skipped = _orders.Count / AnswersForOneWrong;
            return (At(_orders.Count - 1 - skipped, isFrom: true), At(skipped, isFrom: false));
        }

        /// <summary>One of the two ends of the answers, by its place in order.</summary>
        private double At(int place, bool isFrom)
        {
            _sorted.Clear();
            foreach (var order in _orders) _sorted.Add(isFrom ? order.From : order.To);
            _sorted.Sort();
            return _sorted[place];
        }
    }
}

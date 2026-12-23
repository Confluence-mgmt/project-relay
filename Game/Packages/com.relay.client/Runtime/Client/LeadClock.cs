using System;
using System.Collections.Generic;

namespace Relay.Client
{
    /// <summary>
    /// How far ahead of what it hears the client must live, so that an order is carried out here on the same tick as on the server.
    /// It runs evenly: a wrong guess is caught up slowly, and only a big one at once.
    /// <para>The server says no times, but every snapshot says which orders it has read. So each answered order tells on which
    /// tick it was carried out. Until a few are answered, the time the join took is the guess.</para>
    /// </summary>
    internal sealed class LeadClock
    {
        private const int Samples = 9;
        private const int EnoughOrders = 3;

        // The first guess is one packet each way. When that took longer than the first number, one was lost and sent again, and the
        // time says nothing. Then a usual one is the better guess, and a few orders later it is right anyway.
        private const double BelievedRoundTrip = 8, UsualRoundTrip = 3;
        private const double JumpTicks = 15;

        // Shares of the speed of time, for every tick it is off, and at most. A few percent nobody sees in a walk.
        private const double CatchUp = 0.05, MostCatchUp = 0.25;

        private readonly Queue<double> _snapshots = new Queue<double>();
        private readonly Queue<double> _orders = new Queue<double>();
        private double _roundTrip;
        private double? _last;

        /// <summary>The moment that is drawn, in server ticks. In this time tick n is walked from n to n + 1.</summary>
        public double Now { get; private set; }

        /// <summary>How far that is ahead of the client's own clock, which starts anywhere.</summary>
        public double Lead => Now - (_last ?? 0);

        public void HeardRoundTrip(double ticks) => _roundTrip = ticks > BelievedRoundTrip ? UsualRoundTrip : ticks;

        public void HeardSnapshot(double clock, int tick) => Add(_snapshots, tick - clock);

        /// <param name="lead">The <see cref="Lead"/> with which this order would have been carried out on the same tick here and there.</param>
        public void HeardAnswer(double lead) => Add(_orders, lead);

        public void Run(double clock, double limit)
        {
            double passed = clock - (_last ?? clock);
            _last = clock;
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

        // Never behind the quickest snapshot, or a snapshot would be from later than what is drawn.
        private double Wanted(double clock)
        {
            // On every frame, so without Linq: that makes a new object each time.
            double quickest = _snapshots.Count == 0 ? 0 : double.MinValue;
            foreach (double sample in _snapshots) quickest = Math.Max(quickest, sample);
            return clock + (_orders.Count >= EnoughOrders ? Math.Max(quickest, Usual(_orders)) : quickest + _roundTrip);
        }

        private static void Add(Queue<double> samples, double sample)
        {
            if (samples.Count == Samples) samples.Dequeue();
            samples.Enqueue(sample);
        }

        // The average without the highest and the lowest, because now and then a packet is lost and an order comes with the next one.
        private static double Usual(Queue<double> samples)
        {
            double sum = 0, most = double.MinValue, least = double.MaxValue;
            foreach (double sample in samples)
            {
                sum += sample;
                most = Math.Max(most, sample);
                least = Math.Min(least, sample);
            }
            return (sum - most - least) / (samples.Count - 2);
        }
    }
}

// Throwaway of T-077: bot duels with a different line for each player. One row per scenario. "a" is the player the scenario is about.
using System.Globalization;
using Relay.Client;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
using Relay.Tools;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
int duels = int.Parse(args[1]);
int offset = 0;
LabBot.Off = Environment.GetEnvironmentVariable("OFF") ?? "";
var all = Scenarios.Of(args[0]);
offset = args.Length > 4 ? int.Parse(args[4]) : 0;
int part = args.Length > 2 ? int.Parse(args[2]) : 0, parts = args.Length > 3 ? int.Parse(args[3]) : 1;
Console.WriteLine(Row.Header);
_ = MatchMaps.Crossroads;
for (int i = part; i < all.Count; i += parts)
{
    var s = all[i];
    var row = new Row(s.Name);
    var clock = System.Diagnostics.Stopwatch.StartNew();
    Parallel.For(0, duels, n => { var one = Duel.Play(s, (ulong)(n + 1 + offset), aIsBlue: n % 2 == 0); lock (row) row.Add(one); });
    if (Environment.GetEnvironmentVariable("SEEDS") == "1") Console.WriteLine("far wins: " + row.Winners());
    Console.WriteLine(row.Blue());
    Console.WriteLine(row + $" | {clock.Elapsed.TotalSeconds:0}s");
}

enum Hold { None, Up, Down, Both, Drop }
enum When { Every, OwnCast, FoeCast, FoeSkill }

sealed record Side(int Rtt, int Jitter, int Loss, Hold Hold = Hold.None, int HoldMs = 0, int EveryMs = 0, When When = When.Every, int UpMore = 0, int DownMore = 0, int IdeaWait = 0, int IdeaHold = 0, int? React = null, bool? Uneven = null, int Every = 4, int EveryTo = 4, int GuardWait = 0);
sealed record Scenario(string Name, Side A, Side B, int ReactionMs, int MoreForA = 0, bool Uneven = false);

static class Scenarios
{
    // Up to a tenth of the round trip extra on each way, and more loss the further away.
    public static Side Line(int rtt, int? loss = null, int? jitter = null) => new(rtt, jitter ?? Math.Max(2, rtt / 10), loss ?? (rtt <= 30 ? 0 : rtt <= 80 ? 10 : 20));

    public static List<Scenario> Of(string set)
    {
        var list = new List<Scenario>();
        int[] pings = { 10, 30, 50, 80, 100, 140, 200 };
        foreach (int r in set.EndsWith("0") ? new[] { 0 } : new[] { 250 })
        {
            if (set.StartsWith("equal")) foreach (int p in pings) list.Add(new($"{p}={p} r{r}", Line(p), Line(p), r));
            if (set.StartsWith("loss")) foreach (int p in new[] { 30, 80, 140 }) foreach (int l in new[] { 0, 10, 30 }) list.Add(new($"{p}={p} loss{l / 10}% r{r}", Line(p, l), Line(p, l), r));
            if (set.StartsWith("unequal"))
            {
                foreach (int p in new[] { 20, 50, 80, 100, 120, 140, 200 }) list.Add(new($"{p} vs 20 r{r}", Line(p, 0), Line(20, 0), r));
                list.Add(new($"80 vs 10 r{r}", Line(80, 0), Line(10, 0), r));
                list.Add(new($"120 vs 60 r{r}", Line(120, 0), Line(60, 0), r));
            }
            // What a slower hand costs on an equal line, to compare with what a longer line costs.
            if (set.StartsWith("hand")) foreach (int more in new[] { 0, 30, 60, 100, 180 }) list.Add(new($"20=20, a's hand +{more} r{r}", Line(20, 0), Line(20, 0), r, more));
            if (set.StartsWith("fine")) foreach (int p in new[] { 30, 40, 50, 60, 70, 80, 90, 100, 150 }) list.Add(new($"{p} vs 30 r{r}", Line(p, 0), Line(30, 0), r));
            if (set.StartsWith("drop")) foreach (int ms in new[] { 60, 100, 150, 250, 500 }) list.Add(new($"nothing gets through for {ms}ms every 2s r{r}", Line(30, 0) with { Hold = Hold.Drop, HoldMs = ms, EveryMs = 2000 }, Line(30, 0), r));
            if (set.StartsWith("react")) foreach (int p in new[] { 50, 80 }) foreach (int ms in new[] { 0, 60, 100, 150, 200, 300 }) list.Add(new($"{p} vs 20 r{ms}", Line(p, 0), Line(20, 0), ms));
            if (set.StartsWith("case")) foreach (int p in new[] { 20, 50 }) list.Add(new($"{p} vs 20 r{r} without {LabBot.Off}", Line(p, 0), Line(20, 0), r));
            if (set.StartsWith("sweep")) for (int p = 10; p <= 110; p += 5) list.Add(new($"{p} vs 20 r{r}", Line(p, 0), Line(20, 0), r));
            if (set.StartsWith("script"))
            {
                var person = Line(20, 0) with { React = 250, Uneven = true };
                foreach (int x in new[] { 20, 35, 45, 55, 65, 80, 120 }) list.Add(new($"machine at {x} vs person at 20", Line(x, 0), person, 0));
                foreach (int x in new[] { 1, 2, 3 }) list.Add(new($"machine at 20 that waits {x} vs person at 20", Line(20, 0) with { IdeaWait = x }, person, 0));
                foreach (int e in new[] { 1, 2, 3, 5, 6, 7 }) foreach (int x in new[] { 35, 55 }) list.Add(new($"{x} vs 20, an idea every {e} ticks", Line(x, 0) with { Every = e, EveryTo = e }, Line(20, 0) with { Every = e, EveryTo = e }, 0));
                foreach (int x in new[] { 20, 35, 45, 55, 65, 80, 120 }) list.Add(new($"{x} vs 20, an idea every 1 to 7 ticks", Line(x, 0) with { Every = 1, EveryTo = 7 }, Line(20, 0) with { Every = 1, EveryTo = 7 }, 0));
                list.Add(new("20 of every 4 vs 20 of 1 to 7", Line(20, 0), Line(20, 0) with { Every = 1, EveryTo = 7 }, 0));
                foreach (int x in new[] { 35, 55 }) list.Add(new($"{x} of every 4 vs 20 of 1 to 7", Line(x, 0), Line(20, 0) with { Every = 1, EveryTo = 7 }, 0));
                foreach (int x in new[] { 35, 55 }) list.Add(new($"{x} of 1 to 7 vs 20 of every 4", Line(x, 0) with { Every = 1, EveryTo = 7 }, Line(20, 0), 0));
            }
            if (set.StartsWith("base")) list.Add(new("20 of every 4 vs 20 of 1 to 7", Line(20, 0), Line(20, 0) with { Every = 1, EveryTo = 7 }, 0));
            if (set.StartsWith("pair")) foreach (int x in new[] { 20, 50 }) list.Add(new($"{x} vs 20", Line(x, 0), Line(20, 0), r));
            if (set.StartsWith("late")) foreach (int x in new[] { 0, 1, 2, 3, 4 }) list.Add(new($"20 = 20, a guards {x} ticks later", Line(20, 0) with { GuardWait = x }, Line(20, 0), r));
            if (set.StartsWith("why"))
            {
                var n = Line(20, 0);
                list.Add(new("same", n, n, r));
                foreach (int x in new[] { 45 }) { list.Add(new($"only up +{x}", n with { UpMore = x }, n, r)); list.Add(new($"only down +{x}", n with { DownMore = x }, n, r)); }
                foreach (int x in new[] { 1 }) { list.Add(new($"20 = 20, ideas {x} ticks later", n with { IdeaWait = x }, n, r)); list.Add(new($"20 = 20, ideas held {x} ticks and dropped at a threat", n with { IdeaHold = x }, n, r)); }
                list.Add(new("50 vs 20", Line(50, 0), n, r));
                foreach (int x in new int[0]) list.Add(new($"50 vs 20 that holds {x}", Line(50, 0), n with { IdeaHold = x }, r));
            }
            if (set.StartsWith("switch"))
            {
                var fair = Line(30, 0);
                list.Add(new($"no switch r{r}", fair, fair, r));
                foreach (var h in new[] { Hold.Up, Hold.Down, Hold.Both })
                {
                    list.Add(new($"{h} 300ms every 2s r{r}", fair with { Hold = h, HoldMs = 300, EveryMs = 2000 }, fair, r));
                    list.Add(new($"{h} 800ms every 4s r{r}", fair with { Hold = h, HoldMs = 800, EveryMs = 4000 }, fair, r));
                }
                foreach (var h in new[] { Hold.Up, Hold.Both })
                {
                    list.Add(new($"{h} 400ms on own Q/R r{r}", fair with { Hold = h, HoldMs = 400, When = When.OwnCast }, fair, r));
                    list.Add(new($"{h} 400ms on foe Q/R r{r}", fair with { Hold = h, HoldMs = 400, When = When.FoeCast }, fair, r));
                }
            }
        }
        if (set.EndsWith("h")) return list.Select(s => s with { Name = s.Name + " uneven", Uneven = true }).ToList();
        return list;
    }
}

/// <summary>The line of one player, which he or his line can hold shut for a while. What waited goes through at once afterwards.</summary>
sealed class HeldChannel(IChannel inner, Side side, int phase) : IChannel
{
    public readonly HashSet<int> Given = new();
    private readonly Queue<ChannelMessage> _late = new();
    private readonly Queue<(ChannelLane, byte[])> _waiting = new();
    private long _now, _until = -1;
    private bool IsHeld => side.Hold != Hold.None && (_now < _until || (side.When == When.Every && side.EveryMs > 0 && _now > 1000 && (_now + phase) % side.EveryMs < side.HoldMs));
    public void Shut() { if (_now >= _until + 600) _until = _now + side.HoldMs; }
    private readonly Queue<(long, ChannelLane, byte[])> _upLate = new();
    private readonly Queue<(long, ChannelMessage)> _downLate = new();
    public ChannelState State => inner.State;
    public ChannelCloseReason CloseReason => inner.CloseReason;
    public void Poll(long nowMs)
    {
        _now = nowMs;
        inner.Poll(nowMs);
        while (_upLate.TryPeek(out var u) && u.Item1 <= nowMs) { _upLate.Dequeue(); inner.Send(u.Item2, u.Item3); }
        if (IsHeld && side.Hold != Hold.Down) return;
        while (_waiting.TryDequeue(out var m)) inner.Send(m.Item1, m.Item2);
    }
    public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message)
    {
        if (lane == ChannelLane.Unreliable) Orders.Note(message, Given);
        if (side.UpMore > 0 && inner.State == ChannelState.Open) { _upLate.Enqueue((_now + side.UpMore, lane, message.ToArray())); return ChannelSendResult.Accepted; }
        if (IsHeld && side.Hold == Hold.Drop && lane == ChannelLane.Unreliable) return ChannelSendResult.Accepted;
        if (!(IsHeld && side.Hold != Hold.Down) || inner.State != ChannelState.Open) return inner.Send(lane, message);
        _waiting.Enqueue((lane, message.ToArray()));
        return ChannelSendResult.Accepted;
    }
    public bool TryReceive(out ChannelMessage message)
    {
        if (side.DownMore > 0)
        {
            while (inner.TryReceive(out var m)) _downLate.Enqueue((_now + side.DownMore, m));
            if (_downLate.TryPeek(out var d) && d.Item1 <= _now) { message = _downLate.Dequeue().Item2; return true; }
            message = default;
            return false;
        }
        if (IsHeld && side.Hold == Hold.Drop)
        {
            while (inner.TryReceive(out var m)) if (m.Lane == ChannelLane.Reliable) _late.Enqueue(m);
            message = default;
            return false;
        }
        if (IsHeld && side.Hold != Hold.Up) { message = default; return false; }
        if (_late.TryDequeue(out message)) return true;
        return inner.TryReceive(out message);
    }
    public void Close() => inner.Close();
    public void Dispose() => inner.Dispose();
}

static class Orders
{
    public static void Note(ReadOnlySpan<byte> bytes, HashSet<int> into)
    {
        if (MessageCodec.Decode(bytes, MessageSender.Client, out var message) == MessageRefusal.None && message is CommandMessage command)
            foreach (var c in command.Commands) into.Add(c.Sequence);
    }
}

/// <summary>The server's end, to count which orders came.</summary>
sealed class CountedChannel(IChannel inner) : IChannel
{
    public readonly HashSet<int> Got = new();
    public ChannelState State => inner.State;
    public ChannelCloseReason CloseReason => inner.CloseReason;
    public void Poll(long nowMs) => inner.Poll(nowMs);
    public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message) => inner.Send(lane, message);
    public bool TryReceive(out ChannelMessage message)
    {
        if (!inner.TryReceive(out message)) return false;
        if (message.Lane == ChannelLane.Unreliable) Orders.Note(message.Payload.Span, Got);
        return true;
    }
    public void Close() => inner.Close();
    public void Dispose() => inner.Dispose();
}

/// <summary>Like DuelPlayer, but what the other one does reaches the bot only after a human reaction time.</summary>
sealed class SlowPlayer
{
    private readonly LabBot _bot;
    public readonly HeldChannel Line;
    private readonly Random _random;
    private long _nowMs, _ownE = -9999, _ownQR = -9999, _foeE = -9999, _hit = -9999;
    public readonly int[] Causes = new int[5], Big = new int[4];
    private readonly Side _side;
    private readonly int _reactionMs;
    private long _lastDue, _nextThought, _threat = -9999;
    private readonly bool _uneven;
    private readonly Queue<(long, CombatEventMessage)> _noticed = new();
    public readonly MatchClient Client;
    public readonly List<int> Sizes = new();
    public int Snaps;
    public readonly List<CombatEventMessage> Log = new();

    public SlowPlayer(IChannel near, ulong match, int seat, OwnHeroRules rules, ulong seed, Side side, int reactionMs, bool uneven)
    {
        _random = new Random((int)seed * 10 + seat);
        Line = new HeldChannel(near, side, side.EveryMs == 0 ? 0 : _random.Next(side.EveryMs));
        (_side, _reactionMs, _uneven) = (side, reactionMs, uneven);
        Client = new MatchClient(Line, match, seat, rules);
        Client.Own!.Corrected += c => { Sizes.Add(c.SizeMm); if (c.IsSnap) { Snaps++; Big[c.SizeMm <= 700 ? 0 : c.SizeMm <= 1300 ? 1 : c.SizeMm <= 3000 ? 2 : 3]++; Causes[_nowMs - _ownE < 900 ? 0 : _nowMs - _hit < 500 ? 1 : _nowMs - _foeE < 700 ? 2 : _nowMs - _ownQR < 1800 ? 3 : 4]++; } };
        _bot = new LabBot(Client, seed) { IdeaWait = side.IdeaWait, IdeaHold = side.IdeaHold, GuardWait = side.GuardWait, Every = side.Every, EveryTo = side.EveryTo };
    }

    public void Update(long now)
    {
        _nowMs = now;
        if (Client.Own!.Cast is OwnCast own) { if (own.Slot == AbilitySlot.E) _ownE = now; else if (own.Slot != AbilitySlot.W) _ownQR = now; }
        Client.Update(now);
        while (Client.State.TryTakeEvent(out var e))
        {
            bool isOwn = e!.SourceId == Client.HeroId;
            Log.Add(e);
            if (e.Kind == SimEventKind.CastStarted && e.Amount == (int)AbilitySlot.E && !isOwn) _foeE = now;
            if (e.TargetId == Client.HeroId && e.Kind == SimEventKind.StatusApplied) _hit = now;
            if (e.Kind == SimEventKind.CastStarted && (e.Amount == (int)AbilitySlot.Q || e.Amount == (int)AbilitySlot.R) && _side.When == (isOwn ? When.OwnCast : When.FoeCast)) Line.Shut();
            if (isOwn || _reactionMs == 0) _bot.Hear(e);
            else _noticed.Enqueue((_lastDue = Math.Max(_lastDue, now + _reactionMs + _random.Next(-60, 61)), e));
        }
        while (_noticed.TryPeek(out var first) && first.Item1 <= now) { var e2 = _noticed.Dequeue().Item2; if (e2.Kind == SimEventKind.CastStarted) _threat = now; _bot.Hear(e2); }
        while (Client.State.TryTakeRefusal(out var refused)) _bot.Hear(refused!);
        // Uneven hands: between his own ideas a person lets 0 to 300 ms pass. Not while he waits to answer a skill, that is timed.
        if (_uneven && now - _threat > 2000)
        {
            if (now < _nextThought) return;
            _nextThought = now + _random.Next(0, 301);
        }
        _bot.Think();
    }
}

sealed class One
{
    public ulong Seed;
    public int First; public readonly int[] Lost = new int[2], Orders = new int[2]; public readonly int[][] Causes = new int[2][], Big = new int[2][];
    public int Ticks, WinnerIsA; // 1, -1, or 0 for a draw
    public double HpLeft;        // of a minus of b, share of full HP
    public readonly int[] Guards = new int[2], Blocks = new int[2], Damage = new int[2], Snaps = new int[2], Skills = new int[2], Step = new int[2];
    public readonly List<int>[] Sizes = { new(), new() };
    // For each Q: who, how many ticks after the last start of a Q of the other (99: more than 60), and what he dealt minus took in the next 60 ticks.
    public readonly Dictionary<string, (int N, int Sum)>[] By = { new(), new() };
    public readonly List<(int Who, bool Busy, bool NoW)> State = new();
    public readonly List<(int Who, int After, string How, bool Dashed, bool Won)> Kicks = new();
    public readonly List<(int Who, int After, int Net)> Fists = new();
}

static class Duel
{
    public static One Play(Scenario s, ulong seed, bool aIsBlue)
    {
        const int mostTicks = 120 * Simulation.TicksPerSecond;
        var settings = new MatchSettings { MatchId = 1, Seed = seed, PracticeKit = true, TickLimit = mostTicks };
        var host = new MatchHost(settings);
        var rules = new OwnHeroRules(settings.Heroes, settings.Map?.Map);
        int[] seats = aIsBlue ? new[] { 0, 3 } : new[] { 3, 0 };
        Side[] sides = { s.A, s.B };
        var players = new SlowPlayer[2];
        var counted = new CountedChannel[2];
        // A few milliseconds of difference from duel to duel, or everything would hang on how the packets fall between two ticks.
        var near8 = new Random((int)seed * 7 + 3);
        // Always blue first, so that only the line changes when the sides are swapped.
        foreach (int i in aIsBlue ? new[] { 0, 1 } : new[] { 1, 0 })
        {
            var (near, far) = MemoryChannel.CreatePair(new LinkConditions(Math.Max(1, sides[i].Rtt / 2 + near8.Next(-4, 5)), sides[i].Jitter, sides[i].Loss), seed * 100 + (ulong)seats[i]);
            counted[i] = new CountedChannel(far);
            host.Add(counted[i]);
            players[i] = new SlowPlayer(near, 1, seats[i], rules, seed, sides[i], sides[i].React ?? (s.ReactionMs + (i == 0 ? s.MoreForA : 0)), sides[i].Uneven ?? s.Uneven);
        }
        var order = aIsBlue ? new[] { players[0], players[1] } : new[] { players[1], players[0] };
        var one = new One { Seed = seed };
        var before = new Vec2[2];
        var hurt = new bool[2];
        int tick = -1;
        for (long now = 0; host.State != HostState.Done && now < 400_000; now += 5)
        {
            foreach (var p in order) p.Update(now);
            host.Advance(now);
            if (host.World.Tick == tick) continue;
            for (int i = 0; i < 2; i++)
            {
                var at = host.World.Heroes[seats[i]].Position;
                if (one.First == 0 && host.World.Heroes[seats[i]].Hp < host.World.Heroes[seats[i]].MaxHp) hurt[i] = true;
                if (tick >= 1 && host.World.Tick == tick + 1) one.Step[i] = Math.Max(one.Step[i], (int)(at - before[i]).Length);
                before[i] = at;
            }
            if (one.First == 0 && hurt[0] != hurt[1]) one.First = hurt[1] ? 1 : -1;
            if (hurt[0] || hurt[1]) one.First = one.First == 0 ? 2 : one.First;
            tick = host.World.Tick;
        }
        if (host.State != HostState.Done || host.Result!.Outcome == MatchOutcome.Void) throw new Exception($"{s.Name} seed {seed} did not end well");
        one.Ticks = host.World.Tick;
        one.WinnerIsA = host.Result.Outcome == MatchOutcome.Draw ? 0 : (host.Result.Outcome == MatchOutcome.BlueWins) == aIsBlue ? 1 : -1;
        double Hp(int i) => (double)host.World.Heroes[seats[i]].Hp / host.World.Heroes[seats[i]].MaxHp;
        one.HpLeft = Hp(0) - Hp(1);
        var log = players[1].Log;
        int Seat(int id) => id - 1 == seats[0] ? 0 : id - 1 == seats[1] ? 1 : -1;
        // Every hit by what it was and when: early means before both have lost their first 300 HP.
        var kinds = log.Where(e => e.Kind == SimEventKind.CastStarted).GroupBy(e => e.CastId).ToDictionary(g => g.Key, g => (Slot: ((AbilitySlot)g.First().Amount).ToString(), g.First().Tick));
        foreach (var e in log)
        {
            if (e.Kind != SimEventKind.Damage && e.Kind != SimEventKind.Executed && e.Kind != SimEventKind.Blocked && e.Kind != SimEventKind.Miss) continue;
            int who = Seat(e.SourceId);
            if (who < 0) continue;
            string kind = kinds.TryGetValue(e.CastId, out var k) ? k.Slot == "Q" ? e.Tick - k.Tick == 48 ? "cross" : "fist" : k.Slot : "basic";
            if (e.Kind == SimEventKind.Blocked) kind += "-blocked"; else if (e.Kind == SimEventKind.Miss) kind += "-miss";
            one.By[who].TryGetValue(kind, out var old);
            one.By[who][kind] = (old.N + 1, old.Sum + e.Amount);
        }
        foreach (int i in new[] { 0, 1 })
            foreach (var c in kinds.Values.GroupBy(k => k.Slot)) { }
        foreach (var e in log.Where(e => e.Kind == SimEventKind.CastStarted)) { int w = Seat(e.SourceId); if (w < 0) continue; string c = "cast" + (AbilitySlot)e.Amount; one.By[w].TryGetValue(c, out var o1); one.By[w][c] = (o1.N + 1, 0); }
        var starts = log.Where(e => e.Kind == SimEventKind.CastStarted && e.Amount == (int)AbilitySlot.Q).Select(e => (Who: Seat(e.SourceId), e.Tick)).ToList();
        var kicks = log.Where(e => e.Kind == SimEventKind.CastStarted && e.Amount == (int)AbilitySlot.R).Select(e => (Who: Seat(e.SourceId), e.Tick, e.CastId)).ToList();
        foreach (var q in kicks)
        {
            int after = 99;
            foreach (var o in kicks) if (o.Who != q.Who) after = q.Tick - o.Tick;
            var ends = log.Where(e => e.CastId == q.CastId).ToList();
            string how = ends.Any(e => e.Kind == SimEventKind.Damage || e.Kind == SimEventKind.Executed) ? "hit" : ends.Any(e => e.Kind == SimEventKind.Blocked) ? "blocked" : ends.Any(e => e.Kind == SimEventKind.CastReleased) ? "past" : "stopped";
            bool dashed = log.Any(e => e.Kind == SimEventKind.CastStarted && e.Amount == (int)AbilitySlot.E && Seat(e.SourceId) != q.Who && e.Tick > q.Tick && e.Tick < q.Tick + 40);
            var last = log.Where(e => e.Kind == SimEventKind.CastStarted && Seat(e.SourceId) == 1 - q.Who && e.Tick <= q.Tick).ToList();
            bool busy = last.Any(e => (AbilitySlot)e.Amount == AbilitySlot.Q && q.Tick + 5 - e.Tick < 57 || (AbilitySlot)e.Amount == AbilitySlot.R && q.Tick + 5 - e.Tick < 45);
            bool noW = last.Any(e => (AbilitySlot)e.Amount == AbilitySlot.W && q.Tick - e.Tick < 270);
            one.State.Add((q.Who, busy, noW));
            one.Kicks.Add((q.Who, after, how, dashed, one.WinnerIsA == (q.Who == 0 ? 1 : -1)));
        }
        if (Environment.GetEnvironmentVariable("TRACE") == seed.ToString())
            foreach (var e in log.Where(e => Seat(e.SourceId) >= 0).Take(400)) Console.WriteLine($"   {s.Name}: {e.Tick} {(Seat(e.SourceId) == 0 ? "far" : "near")} {e.Kind} {(e.Kind is SimEventKind.CastStarted or SimEventKind.CastReleased ? ((AbilitySlot)e.Amount).ToString() : e.Amount.ToString())} #{e.CastId} hp far {0}");
        foreach (var q in starts)
        {
            int after = 99;
            foreach (var o in starts) if (o.Who != q.Who && Math.Abs(q.Tick - o.Tick) <= 60 && Math.Abs(q.Tick - o.Tick) < Math.Abs(after)) after = q.Tick - o.Tick;
            int net = log.Where(e => (e.Kind == SimEventKind.Damage || e.Kind == SimEventKind.Executed) && e.Tick >= q.Tick && e.Tick < q.Tick + 60).Sum(e => Seat(e.SourceId) == q.Who ? e.Amount : -e.Amount);
            one.Fists.Add((q.Who, after, net));
        }
        for (int i = 0; i < 2; i++)
        {
            one.Guards[i] = host.Tally.Casts(seats[i], AbilitySlot.W);
            one.Blocks[i] = host.Tally.Blocks(seats[i]);
            one.Damage[i] = host.Tally.Damage(seats[i]);
            one.Skills[i] = host.Tally.Casts(seats[i], AbilitySlot.Q) + host.Tally.Casts(seats[i], AbilitySlot.R);
            one.Snaps[i] = players[i].Snaps;
            one.Causes[i] = players[i].Causes;
            one.Big[i] = players[i].Big;
            one.Orders[i] = players[i].Line.Given.Count;
            one.Lost[i] = players[i].Line.Given.Count(x => !counted[i].Got.Contains(x));
            one.Sizes[i].AddRange(players[i].Sizes);
        }
        return one;
    }
}

sealed class Row(string name)
{
    public const string Header = "scenario | duels | a wins % of decided (+-95%) | draws | hp a-b % (+-95%) | s/duel | for a and b: blocks/guards %, guards/min, damage/min, corrections/min, mm50, mm95, max, snaps/min";
    private readonly List<One> _all = new();
    public void Add(One one) => _all.Add(one);
    public string Blue() { int w = _all.Count(o => o.WinnerIsA == (o.Seed % 2 == 1 ? 1 : -1)), l = _all.Count(o => o.WinnerIsA == (o.Seed % 2 == 1 ? -1 : 1)); return $"blue wins {100.0 * w / (w + l):0.0}"; }
    public string Winners() => string.Join(",", _all.OrderBy(o => o.Seed).Take(40).Select(o => $"{o.Seed}:{o.WinnerIsA}"));

    public override string ToString()
    {
        int n = _all.Count, wins = _all.Count(o => o.WinnerIsA > 0), losses = _all.Count(o => o.WinnerIsA < 0), decided = Math.Max(1, wins + losses);
        double p = (double)wins / decided, hp = _all.Average(o => o.HpLeft);
        double sd = Math.Sqrt(_all.Sum(o => (o.HpLeft - hp) * (o.HpLeft - hp)) / Math.Max(1, n - 1));
        double minutes = _all.Sum(o => o.Ticks) / 1800.0;
        string K()
        {
            var all = _all.SelectMany(o => o.Kicks).ToArray();
            string G(string label, Func<int, bool> when) => label + ": " + string.Join(" v ", new[] { 0, 1 }.Select(i => { var k = all.Where(x => x.Who == i && when(x.After)).ToArray(); double m = Math.Max(1, k.Length); return $"{k.Length} hit {100 * k.Count(x => x.How == "hit") / m:0}% blocked {100 * k.Count(x => x.How == "blocked") / m:0}% past {100 * k.Count(x => x.How == "past") / m:0}% (foe dashed {100 * k.Count(x => x.Dashed) / m:0}%) won {100 * k.Count(x => x.Won) / m:0}%"; }));
            string S(int i) { var k = _all.SelectMany(o => o.State).Where(x => x.Who == i).ToArray(); double m = Math.Max(1, k.Length); return $"{100 * k.Count(x => x.Busy) / m:0}% into a foe held by his own Q or R, {100 * k.Count(x => x.NoW) / m:0}% into one without a guard"; }
            return $"\n   KICK a {S(0)}; b {S(1)}\n   KICK " + string.Join("\n   KICK ", G("same tick", x => x == 0), G("first by 1-3", x => x is < 0 and >= -3), G("first by 4-45", x => x is < -3 and >= -45), G("first by 46+", x => x < -45), G("second by 1-3", x => x is > 0 and <= 3), G("second by 4-45", x => x is > 3 and <= 45), G("second by 46+", x => x is > 45 and < 99), G("only one", x => x == 99)) + "\n";
        }
        string Kinds() => string.Join("; ", _all.SelectMany(o => o.By[0].Keys.Concat(o.By[1].Keys)).Distinct().OrderBy(k => k).Select(k =>
            k + " " + string.Join(" v ", new[] { 0, 1 }.Select(i => { var v = _all.Select(o => o.By[i].TryGetValue(k, out var x) ? x : default).ToArray(); return $"{(double)v.Sum(x => x.N) / n:0.00}/{(double)v.Sum(x => x.Sum) / n:0}"; }))));
        string F(int who, Func<int, bool> when) { var f = _all.SelectMany(o => o.Fists).Where(x => x.Who == who && when(x.After)).ToArray(); return f.Length == 0 ? "0" : $"{f.Length}x{f.Average(x => x.Net):+0;-0}"; }
        string Of(int i)
        {
            var sizes = _all.SelectMany(o => o.Sizes[i]).OrderBy(x => x).ToArray();
            int At(int percent) => sizes.Length == 0 ? 0 : sizes[Math.Min(sizes.Length - 1, sizes.Length * percent / 100)];
            int guards = _all.Sum(o => o.Guards[i]);
            return $"{100.0 * _all.Sum(o => o.Blocks[i]) / Math.Max(1, guards):0}% {guards / minutes:0.0} {_all.Sum(o => o.Damage[i]) / minutes:0} {sizes.Length / minutes:0.0} {At(50)} {At(95)} {At(100)} {_all.Sum(o => o.Snaps[i]) / minutes:0.00} lost {100.0 * _all.Sum(o => o.Lost[i]) / Math.Max(1, _all.Sum(o => o.Orders[i])):0.00}% snaps by ownE/stun/foeE/ownQR/other {string.Join("/", Enumerable.Range(0, 5).Select(k => _all.Sum(o => o.Causes[i][k])))} snaps to 0.7/1.3/3/more m {string.Join("/", Enumerable.Range(0, 4).Select(k => _all.Sum(o => o.Big[i][k])))}";
        }
        return $"{name} | {n} | {100 * p:0.0} +-{196 * Math.Sqrt(p * (1 - p) / decided):0.0} | {n - wins - losses} | {100 * hp:0.0} +-{196 * sd / Math.Sqrt(n):0.0} | first hit a {_all.Count(o => o.First == 1)} b {_all.Count(o => o.First == -1)}, first hitter wins {100.0 * _all.Count(o => o.First is 1 or -1 && o.First == o.WinnerIsA) / Math.Max(1, _all.Count(o => o.First is 1 or -1 && o.WinnerIsA != 0)):0}% {Kinds()} {K()} | fists alone a {F(0, x => x == 99)} b {F(1, x => x == 99)} | a first by 1-10 {F(0, x => x is < 0 and >= -10)} a second by 1-10 {F(0, x => x is > 0 and <= 10)} same tick {F(0, x => x == 0)} | {_all.Average(o => o.Ticks) / 30:0} | a {Of(0)} | b {Of(1)}";
    }
}

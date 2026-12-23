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
    Console.WriteLine(row + $" | {clock.Elapsed.TotalSeconds:0}s");
}

enum Hold { None, Up, Down, Both, Drop }
enum When { Every, OwnCast, FoeCast, FoeSkill }

sealed record Side(int Rtt, int Jitter, int Loss, Hold Hold = Hold.None, int HoldMs = 0, int EveryMs = 0, When When = When.Every);
sealed record Scenario(string Name, Side A, Side B, int ReactionMs, int MoreForA = 0, bool Uneven = false, int Mode = 0, int Wobble = 0, bool ModeOnlyA = false);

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
            if (set.StartsWith("x"))
            {
                void Add(string n, Side a, Side b, int re = 0, int mode = 0, int wob = 0, bool un = false, bool only = false) => list.Add(new(n, a, b, re, 0, un, mode, wob, only));
                Side L(int p) => Line(p, 0);
                if (set == "xkey")
                {
                    Add("120v20 uneven", L(120), L(20), 250, un: true); Add("120v20 even", L(120), L(20), 250);
                    Add("120 loss2 v 20 clean uneven", Line(120, 20), L(20), 250, un: true); Add("80 loss1 v 20 uneven", Line(80, 10), L(20), 250, un: true); Add("120 loss5 jit60 v 20 uneven", Line(120, 50, 60), L(20), 250, un: true);
                    Add("20 loss3 v 20 uneven", Line(20, 30), L(20), 250, un: true);
                }
                if (set == "xcurve") foreach (int p in new[] { 20, 25, 30, 35, 40, 45, 50, 55, 60, 65, 70, 80, 100, 120, 150 }) Add($"{p}v20 r0", L(p), L(20));
                if (set == "xmode") foreach (var (n, m) in new[] { ("all", 0), ("noBasicGuard", 1), ("noQ", 2), ("noW", 4), ("noE", 8), ("noR", 16), ("noRun", 32), ("noDodge", 64), ("onlyPunch", 2+4+8+16+32), ("noWnoE", 12), ("punch+Q", 4+8+16+32), ("punch+W", 2+8+16+32), ("punch+E", 2+4+16+32), ("punch+R", 2+4+8+32) }) Add($"50v20 r0 {n}", L(50), L(20), mode: m);
                if (set == "xk")
                {
                    const int pw = 2+8+16+32;
                    Add("PW 20v20", L(20), L(20), mode: pw); Add("PW 50v20", L(50), L(20), mode: pw);
                    foreach (int k in new[] { 0, 1, 2, 4, 5 }) Add($"full 20v20 only a K{k}", L(20), L(20), mode: 256 + (k << 9), only: true);
                    foreach (int k in new[] { 1, 2, 4, 5 }) Add($"full 50v20 both K{k}", L(50), L(20), mode: 256 + (k << 9));
                }
                if (set == "xwob") foreach (int w in new[] { 10, 33, 66, 100, 200 }) { Add($"50v20 r0 wobble{w}", L(50), L(20), wob: w); }
                if (set == "xone") foreach (var (n, m) in new[] { ("noBasicGuard", 1), ("noW", 4), ("noRun", 32), ("noDodge", 64), ("noE", 8) }) Add($"20v20 r0 only a: {n}", L(20), L(20), mode: m, only: true);
            }
            if (set.StartsWith("react")) foreach (int p in new[] { 50, 80 }) foreach (int ms in new[] { 0, 60, 100, 150, 200, 300 }) list.Add(new($"{p} vs 20 r{ms}", Line(p, 0), Line(20, 0), ms));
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
    public ChannelState State => inner.State;
    public ChannelCloseReason CloseReason => inner.CloseReason;
    public void Poll(long nowMs)
    {
        _now = nowMs;
        inner.Poll(nowMs);
        if (IsHeld && side.Hold != Hold.Down) return;
        while (_waiting.TryDequeue(out var m)) inner.Send(m.Item1, m.Item2);
    }
    public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> message)
    {
        if (lane == ChannelLane.Unreliable) Orders.Note(message, Given);
        if (IsHeld && side.Hold == Hold.Drop && lane == ChannelLane.Unreliable) return ChannelSendResult.Accepted;
        if (!(IsHeld && side.Hold != Hold.Down) || inner.State != ChannelState.Open) return inner.Send(lane, message);
        _waiting.Enqueue((lane, message.ToArray()));
        return ChannelSendResult.Accepted;
    }
    public bool TryReceive(out ChannelMessage message)
    {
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
    private readonly DuelBot _bot;
    public readonly HeldChannel Line;
    private readonly Random _random;
    private long _nowMs, _ownE = -9999, _ownQR = -9999, _foeE = -9999, _hit = -9999;
    public readonly int[] Causes = new int[5], Big = new int[4];
    private readonly Side _side;
    private readonly int _reactionMs;
    private long _lastDue, _nextThought, _threat = -9999;
    private readonly bool _uneven; private readonly int _wobble; private long _nextW;
    private readonly Queue<(long, CombatEventMessage)> _noticed = new();
    public readonly MatchClient Client;
    public readonly List<int> Sizes = new();
    public int Snaps;

    public SlowPlayer(IChannel near, ulong match, int seat, OwnHeroRules rules, ulong seed, Side side, int reactionMs, bool uneven, int mode, int wobble)
    {
        _random = new Random((int)seed * 10 + seat);
        Line = new HeldChannel(near, side, side.EveryMs == 0 ? 0 : _random.Next(side.EveryMs));
        (_side, _reactionMs, _uneven) = (side, reactionMs, uneven);
        Client = new MatchClient(Line, match, seat, rules);
        Client.Own!.Corrected += c => { Sizes.Add(c.SizeMm); if (c.IsSnap) { Snaps++; Big[c.SizeMm <= 700 ? 0 : c.SizeMm <= 1300 ? 1 : c.SizeMm <= 3000 ? 2 : 3]++; Causes[_nowMs - _ownE < 900 ? 0 : _nowMs - _hit < 500 ? 1 : _nowMs - _foeE < 700 ? 2 : _nowMs - _ownQR < 1800 ? 3 : 4]++; } };
        _bot = new DuelBot(Client, seed) { Mode = mode }; _wobble = wobble;
    }

    public void Update(long now)
    {
        _nowMs = now;
        if (Client.Own!.Cast is OwnCast own) { if (own.Slot == AbilitySlot.E) _ownE = now; else if (own.Slot != AbilitySlot.W) _ownQR = now; }
        Client.Update(now);
        while (Client.State.TryTakeEvent(out var e))
        {
            bool isOwn = e!.SourceId == Client.HeroId;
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
        if (_wobble > 0) { if (now < _nextW) return; _nextW = now + _random.Next(0, _wobble + 1); }
        _bot.Think();
    }
}

sealed class One
{
    public int First; public readonly int[] Lost = new int[2], Orders = new int[2]; public readonly int[][] Causes = new int[2][], Big = new int[2][];
    public int Ticks, WinnerIsA; // 1, -1, or 0 for a draw
    public readonly int[] Seen = new int[2]; public readonly int[][] Off = { new int[9], new int[9] }; public double HpLeft;        // of a minus of b, share of full HP
    public readonly int[] Guards = new int[2], Blocks = new int[2], Damage = new int[2], Snaps = new int[2], Skills = new int[2], Step = new int[2];
    public readonly List<int>[] Sizes = { new(), new() };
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
            players[i] = new SlowPlayer(near, 1, seats[i], rules, seed, sides[i], s.ReactionMs + (i == 0 ? s.MoreForA : 0), s.Uneven, s.ModeOnlyA && i == 1 ? 0 : s.Mode, s.Wobble);
        }
        var order = aIsBlue ? new[] { players[0], players[1] } : new[] { players[1], players[0] };
        var one = new One();
        var before = new Vec2[2];
        var hurt = new bool[2];
        int tick = -1; var wasW = new AttackWindup?[2]; var wasG = new GuardWindow?[2];
        for (long now = 0; host.State != HostState.Done && now < 400_000; now += 5)
        {
            foreach (var p in order) p.Update(now);
            host.Advance(now);
            if (host.World.Tick == tick) continue;
            for (int i = 0; i < 2; i++)
            {
                var casts = host.Tally.Casts(seats[i], AbilitySlot.W);
                if (casts > one.Seen[i]) { one.Seen[i] = casts; int t = host.World.Tick - 1; int o = wasW[1 - i] is AttackWindup w ? w.StartTick + 6 - t : 7; one.Off[i][o < 0 ? 8 : Math.Min(o, 7)]++; }
            }
            for (int i = 0; i < 2; i++) wasW[i] = host.World.Heroes[seats[i]].Windup;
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

    public override string ToString()
    {
        int n = _all.Count, wins = _all.Count(o => o.WinnerIsA > 0), losses = _all.Count(o => o.WinnerIsA < 0), decided = Math.Max(1, wins + losses);
        double p = (double)wins / decided, hp = _all.Average(o => o.HpLeft);
        double sd = Math.Sqrt(_all.Sum(o => (o.HpLeft - hp) * (o.HpLeft - hp)) / Math.Max(1, n - 1));
        double minutes = _all.Sum(o => o.Ticks) / 1800.0;
        string Of(int i)
        {
            var sizes = _all.SelectMany(o => o.Sizes[i]).OrderBy(x => x).ToArray();
            int At(int percent) => sizes.Length == 0 ? 0 : sizes[Math.Min(sizes.Length - 1, sizes.Length * percent / 100)];
            int guards = _all.Sum(o => o.Guards[i]);
            return $"{100.0 * _all.Sum(o => o.Blocks[i]) / Math.Max(1, guards):0}% {guards / minutes:0.0} {_all.Sum(o => o.Damage[i]) / minutes:0} {sizes.Length / minutes:0.0} {At(50)} {At(95)} {At(100)} {_all.Sum(o => o.Snaps[i]) / minutes:0.00} lost {100.0 * _all.Sum(o => o.Lost[i]) / Math.Max(1, _all.Sum(o => o.Orders[i])):0.00}% snaps by ownE/stun/foeE/ownQR/other {string.Join("/", Enumerable.Range(0, 5).Select(k => _all.Sum(o => o.Causes[i][k])))} snaps to 0.7/1.3/3/more m {string.Join("/", Enumerable.Range(0, 4).Select(k => _all.Sum(o => o.Big[i][k])))}";
        }
        return $"{name} OFF a {string.Join("/", Enumerable.Range(0, 9).Select(k => _all.Sum(o => o.Off[0][k])))} b {string.Join("/", Enumerable.Range(0, 9).Select(k => _all.Sum(o => o.Off[1][k])))} | {n} | {100 * p:0.0} +-{196 * Math.Sqrt(p * (1 - p) / decided):0.0} | {n - wins - losses} | {100 * hp:0.0} +-{196 * sd / Math.Sqrt(n):0.0} | first hit a {_all.Count(o => o.First == 1)} b {_all.Count(o => o.First == -1)}, first hitter wins {100.0 * _all.Count(o => o.First is 1 or -1 && o.First == o.WinnerIsA) / Math.Max(1, _all.Count(o => o.First is 1 or -1 && o.WinnerIsA != 0)):0}% | {_all.Average(o => o.Ticks) / 30:0} | a {Of(0)} | b {Of(1)}";
    }
}

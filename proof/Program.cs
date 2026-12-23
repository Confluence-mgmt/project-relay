// Evidence for T-016. Not part of the game.
//   client <port> <seat> <seed> <file>   plays like duel-client and writes down every HP value it was shown: tick, id, HP
//   states <replay> <file>               plays the replay on this machine and writes down every checksum it works out, tick by tick
//   hp <replay> <blue file> <red file>   compares what the two clients saw with each other and with the replay
using System.Diagnostics;
using Relay.Client; using Relay.Content; using Relay.Protocol; using Relay.Server; using Relay.Sim; using Relay.Tools;
return args[0] switch { "client" => Client(int.Parse(args[1]), int.Parse(args[2]), ulong.Parse(args[3]), args[4]), "states" => States(args[1], args[2]), "hp" => Hp(args[1], args[2], args[3]), _ => 2 };

static int Client(int port, int seat, ulong seed, string file)
{
    using var channel = LocalNetwork.Connect(port);
    using var log = new StreamWriter(file) { NewLine = "\n" };
    var client = new MatchClient(channel, 1, seat);
    var player = new DuelPlayer(client, seed);
    var clock = Stopwatch.StartNew();
    int seen = 0;
    while (client.Status < ClientStatus.Finished) { player.Update(clock.ElapsedMilliseconds); Note(); Thread.Sleep(5); }
    Note();
    var status = client.Status;
    client.Close();
    for (long end = clock.ElapsedMilliseconds + 3000; channel.State != ChannelState.Closed && clock.ElapsedMilliseconds < end; Thread.Sleep(5)) client.Update(clock.ElapsedMilliseconds);
    Console.WriteLine(status == ClientStatus.Finished ? $"seat {seat}: {client.State.Result.Outcome} {client.State.Result.Reason}, last tick {client.State.Newest.Tick}" : $"seat {seat}: no result, {status}");
    return status == ClientStatus.Finished ? 0 : 1;
    void Note()
    {
        foreach (var s in client.State.Recent)
        {
            if (s.Tick <= seen) continue;
            seen = s.Tick;
            foreach (var h in s.Heroes) log.WriteLine($"{s.Tick} {h.EntityId} {h.Hp}");
            if (s.Match != null)
                // Each team has its own numbers for minions, so that a gap tells nothing. They cannot be compared by number.
                foreach (var u in s.Match.Units) if (!EntityIds.IsMinion(u.Id)) log.WriteLine($"{s.Tick} {u.Id} {u.Hp}");
        }
    }
}

static MatchReplay Load(string path) => ReplayLoader.TryLoad(path, out var replay, out var problem) == ReplayReadStatus.Ok ? replay : throw new Exception(problem);

static int States(string path, string file)
{
    var replay = Load(path);
    var player = new ReplayPlayer(replay, MatchMaps.Find(replay.MapName));
    using var log = new StreamWriter(file) { NewLine = "\n" };
    int bad = 0; ulong last = 0;
    for (int i = 0; ; )
    {
        last = Sum(player.World);
        log.WriteLine($"{player.World.Tick} {last:x16}");
        if (i < replay.Checksums.Count && replay.CheckpointTick(i) == player.World.Tick && replay.Checksums[i++] != last) bad++;
        if (player.IsAtEnd) break;
        player.Step();
    }
    Console.WriteLine($"{Path.GetFileName(path)}: rules {replay.RulesVersion}, seed {replay.Seed}, map {replay.MapName}, {replay.FinalTick} ticks, {replay.Commands.Count} orders, {replay.Checksums.Count} checksums in the file, {bad} of them different here, last {last:x16}, HP {string.Join(',', player.World.Heroes.Select(h => h.Hp))}");
    return bad == 0 ? 0 : 1;
}

static ulong Sum(WorldState world) { var h = new StateHasher(); world.WriteTo(h); return h.Checksum; }

static int Hp(string path, string blueFile, string redFile)
{
    var blue = Read(blueFile); var red = Read(redFile);
    var both = blue.Keys.Intersect(red.Keys).ToArray();
    int apart = both.Count(k => blue[k] != red[k]);
    var replay = Load(path);
    var player = new ReplayPlayer(replay, MatchMaps.Find(replay.MapName));
    int compared = 0, wrong = 0, gone = 0;
    var byTick = blue.Concat(red).ToLookup(e => e.Key.Item1);
    while (!player.IsAtEnd)
    {
        player.Step();
        foreach (var e in byTick[player.World.Tick])
        {
            compared++;
            if (!player.World.TryFind(e.Key.Item2, out var unit)) { gone++; continue; }
            if (unit.Hp != e.Value) { if (wrong++ < 5) Console.WriteLine($"tick {e.Key.Item1} id {e.Key.Item2}: shown {e.Value}, truth {unit.Hp}"); }
        }
    }
    int Heroes(Dictionary<(int, int), int> d) => d.Keys.Count(k => k.Item2 <= 6);
    Console.WriteLine($"blue saw {blue.Count} HP values ({Heroes(blue)} of heroes), red {red.Count} ({Heroes(red)}), over {blue.Keys.Select(k => k.Item1).Distinct().Count()} and {red.Keys.Select(k => k.Item1).Distinct().Count()} of {replay.FinalTick} ticks");
    Console.WriteLine($"both saw {both.Length} of the same ({both.Count(k => k.Item2 <= 6)} of heroes): {apart} differ. Against the server's replay: {compared} compared, {wrong} differ, {gone} of camps or gates that the replay no longer has");
    return apart == 0 && wrong == 0 && compared == blue.Count + red.Count && both.Length > 0 ? 0 : 1;
}

static Dictionary<(int, int), int> Read(string file) => File.ReadLines(file).Select(l => l.Split(' ')).ToDictionary(p => (int.Parse(p[0]), int.Parse(p[1])), p => int.Parse(p[2]));

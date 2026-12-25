using System.Collections.Concurrent;
using System.Diagnostics;
using Relay.Client;
using Relay.Client.Rooms;
using Relay.Protocol;
using Relay.Service;
using Relay.Steam.Server;
using Xunit.Abstractions;
namespace Relay.Steam.Tests
{
    public class Probe146(ITestOutputHelper o)
    {
        static async Task<(SteamFriend, SteamFriend, MatchSeat[])> Door(SteamRooms rooms)
        {
            var (mia, tom) = (new SteamFriend(rooms, 1, "Mia"), new SteamFriend(rooms, 2, "Tom")); var both = new[] { mia, tom };
            await mia.DoneAsync(mia.Client.Open()); await tom.DoneAsync(tom.Client.Join(mia.Client.Room!.Code)); await SteamFriend.UntilAsync(both, () => mia.Client.Room!.Seats[1].Kind == SeatKind.Player, "Tom");
            await mia.DoAsync(RoomAction.FillWithBots); await mia.DoAsync(RoomAction.StartCheck); await SteamFriend.UntilAsync(both, () => tom.Client.Room!.Phase == RoomPhase.ReadyCheck, "c"); await tom.DoAsync(RoomAction.Accept);
            await SteamFriend.UntilAsync(both, () => both.All(f => f.Client.Room!.Phase == RoomPhase.Picking), "p"); await mia.DoAsync(RoomAction.LockHero, "kite"); await tom.DoAsync(RoomAction.LockHero, "braum");
            await SteamFriend.UntilAsync(both, () => both.All(f => f.Client.Room!.MatchId != null), "m"); var asked = both.Select(f => f.Client.AskForSeat(f.Client.Room!.MatchId!.Value)).ToArray(); await SteamFriend.UntilAsync(both, () => asked.All(a => a.IsDone), "w"); return (mia, tom, asked.Select(a => a.Seat!).ToArray());
        }
        sealed class Odd(ISteamTickets inner) : ISteamTickets
        {
            public int Throw; public bool IsReady => inner.IsReady; public SteamTicketStart Begin(byte[] t, ulong s) => inner.Begin(t, s); public bool TryNextVerdict(out ulong s, out bool g) => inner.TryNextVerdict(out s, out g); public void Pump() => inner.Pump();
            public void End(ulong s) { inner.End(s); if (Throw-- > 0) throw new InvalidOperationException("End"); }
        }
        static string Proof(PretendSteam.Side s) { s.RequestTicket(out byte[] t); return SteamProofText.Write(s.Me, t, s.Name); }
        static async Task<string> How(Task<Identity?> t, int ms) { if (await Task.WhenAny(t, Task.Delay(ms)) != t) return $"NO ANSWER in {ms / 1000} s"; try { return (await t)?.Name ?? "no"; } catch (Exception e) { return e.GetType().Name; } }
        [Fact] public async Task T1_EndThrows()
        {
            foreach (bool late in new[] { false, true })
            {
                var steam = new PretendSteam(); var side = steam.Open(9); side.IsSilent = late; var odd = new Odd(side) { Throw = 1 }; using var id = new SteamIdentity(odd);
                var first = id.CheckAsync(Proof(steam.Open(PretendSteam.Player(1), "Mia")), default); string a = await How(first, 9_000); side.IsSilent = false; string b = await How(id.CheckAsync(Proof(steam.Open(PretendSteam.Player(2), "Tom")), default), 9_000); o.WriteLine($"End throws {(late ? "after no word from Steam" : "after a good word")}: she gets {a}; the next one gets {b}");
            }
            var s2 = new PretendSteam(); var o2 = new Odd(s2.Open(9)) { Throw = 100_000 }; using var id2 = new SteamIdentity(o2); var many = Enumerable.Range(10, 256).Select(i => id2.CheckAsync(Proof(s2.Open(PretendSteam.Player((uint)i))), default)).ToArray(); await Task.Delay(7_000); o2.Throw = 0; o.WriteLine($"End throws always, 256 sign-ins: {many.Count(t => !t.IsCompleted)} still hang after 7 s; then Steam is well again and the next one gets {await How(id2.CheckAsync(Proof(s2.Open(PretendSteam.Player(5), "Zoe")), default), 6_000)}");
        }
        [Fact] public async Task T2_CutsAndFlood()
        {
            await using var rooms = await SteamRooms.OpenAsync(ticks: 1800); var (mia, tom, seats) = await Door(rooms); var both = new[] { mia, tom }; mia.Enter(seats[0]); tom.Enter(seats[1]); await SteamFriend.UntilAsync(both, () => both.All(f => f.Match!.State.Newest?.Tick > 5), "play");
            for (int i = 0; i < 6; i++) { mia.Steam.Cut(); await SteamFriend.UntilAsync(both, () => mia.Match!.Status == ClientStatus.Disconnected, "loss"); var again = (await mia.DoneAsync(mia.Client.AskForSeat(seats[0].MatchId))).Seat!; var w = Stopwatch.StartNew(); mia.Enter(again); await SteamFriend.UntilAsync(both, () => mia.Match!.Status is ClientStatus.Playing or ClientStatus.Refused or ClientStatus.Disconnected, "back"); o.WriteLine($"cut {i + 1}: {mia.Match!.Status} {mia.Match.State.JoinRefusal} after {w.ElapsedMilliseconds} ms, tom {tom.Match!.Status}"); }
            // strangers and Tom shout at the door while they play
            var steamId = seats[0].SteamId; var evil = Enumerable.Range(50, 20).Select(i => rooms.Steam.Open(PretendSteam.Player((uint)i))).ToArray(); long shouted = 0; bool stop = false; int t0 = tom.Match!.State.Newest!.Tick; var clock = Stopwatch.StartNew();
            var flood = Task.Run(async () => { while (!stop) { foreach (var e in evil) { uint line = e.Connect(steamId, 1); shouted++; try { e.Close(line, false); } catch (InvalidOperationException) { } } await Task.Delay(1); } }); 
            var hub = new SteamHub(tom.Steam); 
            await SteamFriend.UntilAsync(both, () => clock.ElapsedMilliseconds > 6_000, "flood"); stop = true; await flood; double pace = (tom.Match.State.Newest!.Tick - t0) * 1000.0 / clock.ElapsedMilliseconds; o.WriteLine($"{shouted} knocks of 20 strangers in 6 s: {pace:0.0} ticks a second, both {mia.Match!.Status} {tom.Match.Status}, lines at the server {rooms.LastServer!.Lines}");
            // Steam of the match server loses its log-on in the middle
            rooms.LastServer.IsReady = false; t0 = tom.Match.State.Newest.Tick; clock.Restart(); await SteamFriend.UntilAsync(both, () => clock.ElapsedMilliseconds > 3_000, "x"); o.WriteLine($"match server logged off from Steam: {(tom.Match.State.Newest.Tick - t0) / 3.0:0} ticks a second"); mia.Steam.Cut(); await SteamFriend.UntilAsync(both, () => mia.Match.Status == ClientStatus.Disconnected, "loss"); var s2 = (await mia.DoneAsync(mia.Client.AskForSeat(seats[0].MatchId))).Seat!; mia.Enter(s2); await SteamFriend.UntilAsync(both, () => mia.Match!.Status != ClientStatus.Connecting && mia.Match.Status != ClientStatus.Joining, "back"); o.WriteLine($"  and back in: {mia.Match!.Status}");
            // Steam breaks in the match server
            rooms.LastServer.Fault = new InvalidOperationException("Steam broke, player 76561197960265729"); await SteamFriend.UntilAsync(both, () => both.All(f => f.Client.Room!.Phase == RoomPhase.Open), "that they are back in the room"); o.WriteLine($"Steam throws in the match server: room {mia.Client.Room!.Phase} {mia.Client.Room.Note}, result {(await mia.DoneAsync(mia.Client.AskForResult(seats[0].MatchId))).Outcome}"); o.WriteLine("log:\n" + string.Join('\n', rooms.Log)); 
            Assert.DoesNotContain(rooms.Log, l => l.Contains(mia.Steam.Me.ToString()) || l.Contains(tom.Steam.Me.ToString()) || l.Contains("7656119")); mia.Dispose(); tom.Dispose();
        }
        [Fact] public async Task T3_TokenOfAnother()
        {
            await using var rooms = await SteamRooms.OpenAsync(ticks: 900); var (mia, tom, seats) = await Door(rooms); var both = new[] { mia, tom }; int refused = 0;
            for (int i = 0; i < 25; i++) { tom.Enter(seats[0]); await SteamFriend.UntilAsync(both, () => tom.Match!.Status is ClientStatus.Refused or ClientStatus.Disconnected or ClientStatus.Playing, "no"); if (tom.Match!.Status == ClientStatus.Playing) o.WriteLine("TOM IS IN"); refused++; }
            var w = Stopwatch.StartNew(); mia.Enter(seats[0]); await SteamFriend.UntilAsync(both, () => mia.Match!.State.Seat != null || mia.Match.Status is ClientStatus.Refused or ClientStatus.Disconnected, "mia"); o.WriteLine($"Tom tried Mia's token {refused} times; Mia: seat {mia.Match!.State.Seat} after {w.ElapsedMilliseconds} ms");
            for (int i = 0; i < 40; i++) { tom.Enter(seats[1]); await SteamFriend.UntilAsync(both, () => tom.Match!.State.Seat != null || tom.Match.Status is ClientStatus.Refused or ClientStatus.Disconnected, "tom"); if (tom.Match!.State.Seat != null) { o.WriteLine($"Tom with his own token at try {i + 1}, {w.ElapsedMilliseconds} ms: seat {tom.Match.State.Seat}"); break; } await Task.Delay(200); }
            tom.Enter(seats[0]); await SteamFriend.UntilAsync(both, () => tom.Match!.Status is ClientStatus.Refused or ClientStatus.Disconnected or ClientStatus.Playing, "used"); o.WriteLine($"Mia's token once more, now used: {tom.Match!.Status} {tom.Match.State.JoinRefusal}; Mia {mia.Match.Status}"); mia.Dispose(); tom.Dispose();
        }
        [Fact] public async Task T4_NeverANumber()
        {
            SteamRooms? rooms = null; uint n = 0; int over = 0; var servers = new ThreadServers(() => { var s = rooms!.Steam.Open(SteamRooms.ServerId(100 + ++n)); s.IsReady = false; return new Watch(new SteamDoor(s), () => Interlocked.Increment(ref over)); });
            rooms = await SteamRooms.OpenAsync(300, servers); await using var _ = rooms; using var mia = new SteamFriend(rooms, 1, "Mia"); await mia.DoneAsync(mia.Client.Open()); await mia.DoAsync(RoomAction.FillWithBots); await mia.DoAsync(RoomAction.StartCheck); await mia.DoAsync(RoomAction.LockHero, "kite"); var w = Stopwatch.StartNew(); await SteamFriend.UntilAsync(new[] { mia }, () => mia.Client.Room!.Phase == RoomPhase.Open, "back"); o.WriteLine($"no number: room open again after {w.ElapsedMilliseconds} ms, {mia.Client.Room!.Note}"); await Task.Delay(1000); o.WriteLine($"doors closed {over} of {n}; {string.Join(" / ", rooms.Log)}");
        }
        sealed class Watch(IMatchDoor d, Action over) : IMatchDoor { public bool IsOpen => d.IsOpen; public int Port => d.Port; public ulong Steam => d.Steam; public Func<ulong, bool>? MayCome { set => d.MayCome = value; } public bool TryAccept([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out IChannel? c, out ulong s) => d.TryAccept(out c, out s); public void Dispose() { d.Dispose(); over(); } }
    }
}

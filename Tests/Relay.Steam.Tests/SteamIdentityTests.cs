using System.Collections.Concurrent;
using System.Net;
using Relay.Service;
using Relay.Steam.Server;

namespace Relay.Steam.Tests
{
    public class SteamIdentityTests
    {
        private static readonly ulong Mia = PretendSteam.Player(1), Tom = PretendSteam.Player(2);

        private sealed class HandTime : TimeProvider
        {
            private long _ms = 1_000_000;
            public override long TimestampFrequency => 1000;
            public override long GetTimestamp() => Interlocked.Read(ref _ms);
            public void Pass(int seconds) => Interlocked.Add(ref _ms, seconds * 1000);
        }

        private static string Proof(PretendSteam.Side who, string? name = null)
        {
            who.RequestTicket(out byte[] ticket);
            return SteamProofText.Write(who.Me, ticket, name ?? who.Name);
        }

        private static Task<Identity?> Ask(SteamIdentity identity, string proof) => identity.CheckAsync(proof, default).WaitAsync(TimeSpan.FromSeconds(20));

        [Fact]
        public async Task A_ticket_says_who_he_is_once()
        {
            var steam = new PretendSteam();
            var (server, mia, tom) = (steam.Open(9), steam.Open(Mia, "Mia"), steam.Open(Tom, "Tom"));
            using var identity = new SteamIdentity(server);
            string first = Proof(mia);
            Assert.Equal(new Identity($"steam:{Mia}", "Mia", Mia), await Ask(identity, first));
            Assert.Null(await Ask(identity, first)); // somebody has listened
            Assert.Equal($"steam:{Mia}", (await Ask(identity, Proof(mia)))!.Subject);

            // Tom's ticket with Mia's number, a changed one, one that was cancelled.
            tom.RequestTicket(out byte[] ticket);
            Assert.Null(await Ask(identity, SteamProofText.Write(Mia, ticket, "Mia")));
            Assert.Equal("steam:" + Tom, (await Ask(identity, SteamProofText.Write(Tom, ticket, "Mia")))!.Subject); // the name proves nothing
            tom.RequestTicket(out ticket);
            ticket[100] ^= 1;
            Assert.Null(await Ask(identity, SteamProofText.Write(Tom, ticket, "Tom")));
            uint number = tom.RequestTicket(out ticket);
            tom.CancelTicket(number);
            Assert.Null(await Ask(identity, SteamProofText.Write(Tom, ticket, "Tom")));
            Assert.Equal(4, server.Ended); // each one that Steam was asked about, and no other
        }

        [Fact]
        public async Task Nonsense_never_reaches_Steam()
        {
            var steam = new PretendSteam();
            var server = steam.Open(9);
            using var identity = new SteamIdentity(server);
            string good = Proof(steam.Open(Mia, "Mia"));
            string[] p = good.Split('.');
            foreach (string bad in new[]
            {
                "", "Mia", "...", "steam1", $"steam2.{p[1]}.{p[2]}.{p[3]}", $"steam1.{p[1]}.{p[2]}", good + ".", $"steam1.-1.{p[2]}.{p[3]}", $"steam1.0.{p[2]}.{p[3]}", $"steam1. {p[1]}.{p[2]}.{p[3]}",
                $"steam1.{0x0140000100000009}.{p[2]}.{p[3]}", $"steam1.99999999999999999999999.{p[2]}.{p[3]}", $"steam1.{p[1]}..{p[3]}", $"steam1.{p[1]}.!!!!.{p[3]}", $"steam1.{p[1]}.{p[2]}.%%%",
                $"steam1.{p[1]}.{new string('A', 1400)}.{p[3]}", $"steam1.{p[1]}.{p[2]}.{new string('A', 200)}",
            }) Assert.Null(await Ask(identity, bad));
            Assert.Empty(server.Begun);
        }

        /// <summary>Nobody knows then. That is not a "no": the client would never try again.</summary>
        [Fact]
        public async Task When_Steam_is_silent()
        {
            var time = new HandTime();
            var steam = new PretendSteam();
            var (server, mia) = (steam.Open(9), steam.Open(Mia, "Mia"));
            using var identity = new SteamIdentity(server, time);
            server.IsReady = false;
            var early = Ask(identity, Proof(mia));
            await Task.Delay(200);
            Assert.False(early.IsCompleted);
            server.IsReady = true;
            Assert.NotNull(await early);

            // Not logged on, for longer than anybody waits.
            server.IsReady = false;
            var never = Ask(identity, Proof(mia));
            await Task.Delay(200);
            time.Pass(5);
            await SilentAsync(never);
            Assert.Single(server.Begun);
            server.IsReady = true;

            server.IsSilent = true;
            var asked = Ask(identity, Proof(mia));
            for (int i = 0; i < 200 && server.Begun.Count < 2; i++) await Task.Delay(10);
            time.Pass(5);
            await SilentAsync(asked);

            // The word about the old ticket comes after all. It must not let in whoever comes with a new one.
            server.IsSilent = false;
            var next = Ask(identity, Proof(mia));
            server.Say(Mia, true);
            await Task.Delay(300);
            Assert.False(next.IsCompleted);
            Assert.Equal(2, server.Begun.Count);
            time.Pass(5);
            await SilentAsync(next);
            time.Pass(25);
            Assert.NotNull(await Ask(identity, Proof(mia)));
        }

        /// <summary>By its own words, and not by the patience of this test.</summary>
        private static async Task SilentAsync(Task<Identity?> asked) => Assert.Equal("Steam did not answer.", (await Assert.ThrowsAsync<TimeoutException>(() => asked)).Message);

        /// <summary>A machine that has been on for months counts very large numbers.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(107)]
        [InlineData(100_000)]
        public async Task A_machine_that_is_never_switched_off(int days)
        {
            var steam = new PretendSteam();
            using var identity = new SteamIdentity(steam.Open(9), new Uptime(days));
            Assert.NotNull(await Ask(identity, Proof(steam.Open(Mia, "Mia"))));
        }

        private sealed class Uptime(int days) : TimeProvider
        {
            public override long TimestampFrequency => 1_000_000_000;
            public override long GetTimestamp() => days * 86_400L * TimestampFrequency;
        }

        /// <summary>Everybody gets an answer, whatever happens to Steam or to the service.</summary>
        [Fact]
        public async Task When_Steam_breaks()
        {
            var time = new HandTime();
            var steam = new PretendSteam();
            var (server, mia, tom) = (steam.Open(9), steam.Open(Mia, "Mia"), steam.Open(Tom, "Tom"));
            var identity = new SteamIdentity(server, time);
            server.IsSilent = true;
            var asked = Ask(identity, Proof(mia));
            for (int i = 0; i < 200 && server.Begun.Count < 1; i++) await Task.Delay(10);
            server.Fault = new InvalidOperationException("a secret");
            foreach (var one in new[] { asked, Ask(identity, Proof(tom)) })
                Assert.Equal("Steam failed: InvalidOperationException", (await Assert.ThrowsAsync<InvalidOperationException>(() => one)).Message);
            Assert.Equal(1, server.Ended);
            (server.Fault, server.IsSilent) = (null, false);
            Assert.NotNull(await Ask(identity, Proof(tom)));

            identity.Dispose();
            await Task.Delay(200);
            await Assert.ThrowsAsync<ObjectDisposedException>(() => Ask(identity, Proof(tom)));
        }

        /// <summary>It fails when a check is over: with a yes, with a no, after silence, and in the middle of another fault.</summary>
        [Fact]
        public async Task When_Steam_breaks_at_the_end_of_a_check()
        {
            var time = new HandTime();
            var steam = new PretendSteam();
            var (server, mia, tom) = (steam.Open(9), steam.Open(Mia, "Mia"), steam.Open(Tom, "Tom"));
            using var identity = new SteamIdentity(server, time);
            server.EndFault = new InvalidOperationException();
            Assert.Equal($"steam:{Mia}", (await Ask(identity, Proof(mia)))!.Subject);
            uint number = tom.RequestTicket(out byte[] ticket);
            tom.CancelTicket(number);
            Assert.Null(await Ask(identity, SteamProofText.Write(Tom, ticket, "Tom")));

            server.IsSilent = true;
            var late = Ask(identity, Proof(mia));
            await BegunAsync(3);
            time.Pass(5);
            await SilentAsync(late);
            var broken = Ask(identity, Proof(tom));
            await BegunAsync(4);
            server.Fault = new InvalidOperationException();
            Assert.StartsWith("Steam failed", (await Assert.ThrowsAsync<InvalidOperationException>(() => broken)).Message);
            Assert.Equal(4, server.Ended);

            // And then it goes on. Mia rests after the silence, so it is somebody new.
            (server.Fault, server.EndFault, server.IsSilent) = (null, null, false);
            Assert.NotNull(await Ask(identity, Proof(steam.Open(PretendSteam.Player(3), "Ali"))));

            async Task BegunAsync(int many) { for (int i = 0; i < 500 && server.Begun.Count < many; i++) await Task.Delay(10); }
        }

        [Fact]
        public async Task Many_at_once()
        {
            var steam = new PretendSteam();
            var server = steam.Open(9);
            using var identity = new SteamIdentity(server);
            // Two windows of one person take turns, and fifty people do not wait for each other.
            var mia = steam.Open(Mia, "Mia");
            var all = Enumerable.Range(10, 50).Select(i => steam.Open(PretendSteam.Player((uint)i), $"P{i}")).Append(mia).Append(mia).ToArray();
            var answers = await Task.WhenAll(all.Select(who => Ask(identity, Proof(who))));
            Assert.Equal(all.Select(who => $"steam:{who.Me}"), answers.Select(a => a!.Subject));

            // More than it can hold: refused at once, and those before are still served.
            server.IsReady = false;
            var crowd = Enumerable.Range(1000, 300).Select(i => Ask(identity, Proof(steam.Open(PretendSteam.Player((uint)i))))).ToArray();
            Assert.Equal(44, crowd.Count(t => t.IsFaulted));
            server.IsReady = true;
            Assert.Equal(256, (await Task.WhenAll(crowd.Where(t => !t.IsFaulted))).Count(a => a != null));

            server.IsReady = false;
            var last = Ask(identity, Proof(mia));
            await Task.Delay(100);
            identity.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => last);
        }

        /// <summary>The whole evening, with a pretended Steam: sign in with a ticket at the real room service, and a real match over the channel.</summary>
        [Fact]
        public async Task The_trial()
        {
            var steam = new PretendSteam { Lost = 3, Late = 5 };
            var (server, mia) = (steam.Open(SteamRooms.ServerId(0)), steam.Open(Mia, "Mia"));
            var servers = new ThreadServers(() => new SteamDoor(steam.Open(SteamRooms.ServerId(1))));
            var log = new ConcurrentQueue<string>();
            var ready = new TaskCompletionSource<Uri>();
            var done = new TaskCompletionSource();
            using var stop = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            var host = Trial.HostAsync(server, (settings, identity) => ServiceHost.StartAsync(settings, identity, servers, log.Enqueue, 0, null), ready.SetResult, 150, () => done.Task, stop.Token);
            bool isFine = await Trial.PlayAsync(mia, mia, await ready.Task.WaitAsync(TimeSpan.FromSeconds(60)), log.Enqueue, null, stop.Token);
            done.SetResult();
            await host;
            Assert.True(isFine, string.Join('\n', log));
            // Neither the ticket nor the proof is in what was said.
            Assert.All(server.Begun, t => Assert.DoesNotContain(t[..40], string.Join('\n', log), StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain("steam1.", string.Join('\n', log));
            // Whoever sends us the output does not send us who he is.
            Assert.All(log, line => Assert.DoesNotContain(Mia.ToString(), line));
        }

        [Fact]
        public async Task The_proof_of_a_player()
        {
            var steam = new PretendSteam();
            var mia = steam.Open(Mia, "Mia \U0001F600" + new string('ü', 200));
            using var proof = new SteamProof(mia);
            var first = proof.GetAsync();
            Assert.False(first.IsCompleted);
            proof.Update(1000);
            Assert.True(SteamProofText.TryRead(await first, out ulong id, out byte[] ticket, out string name));
            Assert.Equal((Mia, 240), (id, ticket.Length));
            Assert.StartsWith("Mia \U0001F600ü", name);

            // The next one ends the one before, and after a minute it is over by itself.
            var second = proof.GetAsync();
            Assert.Single(mia.Cancelled);
            proof.Update(2000);
            Assert.NotEqual(await first, await second);
            proof.Update(61_999);
            Assert.Single(mia.Cancelled);
            proof.Update(62_000);
            Assert.Equal(2, mia.Cancelled.Count);

            // No answer, a no, and the end of the program.
            mia.IsSilent = true;
            var never = proof.GetAsync();
            proof.Update(70_000);
            Assert.False(never.IsCompleted);
            proof.Update(80_000);
            await Assert.ThrowsAsync<InvalidOperationException>(() => never);
            var refused = proof.GetAsync();
            mia.Refuse(uint.MaxValue); // somebody else's
            proof.Update(80_001);
            Assert.False(refused.IsCompleted);
            proof.Dispose();
            await Assert.ThrowsAsync<InvalidOperationException>(() => refused);
            Assert.Equal(4, mia.Cancelled.Count);
        }

        /// <summary>The longest that there can be still fits into a request (2 KB).</summary>
        [Fact]
        public void The_longest_proof_fits() =>
            Assert.InRange(SteamProofText.Write(Mia, new byte[SteamProofText.MostTicketBytes], new string('ü', 500)).Length, 1500, 1800);

        /// <summary>Must-hold 4: the repo is public, and Valve's files are not ours to hand out. The package that carries them is only for the PC.</summary>
        [Fact]
        public void Nothing_of_Valve_is_in_here()
        {
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(root!.FullName, "Relay.slnx"))) root = root.Parent;
            string[] theirs = { "steam_api*", "libsteam_api*", "steam_appid.txt", "steamclient*", "sdkencryptedappticket*", "isteam*.h", "steamnetworking*.h" };
            // Not ours, and not in git: what a build or Unity makes. On the PC Valve's library may be in there.
            string[] made = { ".git", "bin", "obj", "Library", "Temp", "Builds", "artifacts" };
            var places = new Queue<DirectoryInfo>(new[] { root });
            int seen = 0;
            while (places.TryDequeue(out var place))
            {
                seen++;
                foreach (string name in theirs) Assert.Empty(place.EnumerateFiles(name));
                foreach (var next in place.EnumerateDirectories().Where(d => !made.Contains(d.Name))) places.Enqueue(next);
            }
            Assert.True(seen > 100, "It has not looked anywhere.");
            Assert.DoesNotContain("AnyCPU", File.ReadAllText(Path.Combine(root.FullName, "Server/Relay.Steam/packages.lock.json")));
        }

        /// <summary>Without Steam's library there is a sentence and no crash.</summary>
        [Fact]
        public void Without_the_library()
        {
            foreach (var start in new Action[] { () => new SteamServerApi("0"), () => new SteamUserApi() })
                Assert.Contains("try-on-pc.ps1", Assert.Throws<SteamMissingException>(start).Message);
        }
    }
}

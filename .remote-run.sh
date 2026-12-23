cat > Tests/Relay.Steam.Tests/ReviewTests.cs <<"X"
using System; using System.Threading.Tasks; using Relay.Steam.Server; using Relay.Service; using Relay.Protocol;
namespace Relay.Steam.Tests
{
    public class ReviewTests
    {
        sealed class Up : TimeProvider { public long T; public override long TimestampFrequency => 1_000_000_000; public override long GetTimestamp() => T; }
        static string Proof(PretendSteam.Side who) { who.RequestTicket(out byte[] t); return SteamProofText.Write(who.Me, t, "x"); }
        [Theory] [InlineData(1)] [InlineData(106)] [InlineData(107)]
        public async Task Uptime(int days)
        {
            var steam = new PretendSteam(); var server = steam.Open(9); var mia = steam.Open(PretendSteam.Player(1));
            using var id = new SteamIdentity(server, new Up { T = days * 86_400L * 1_000_000_000 });
            Assert.NotNull(await id.CheckAsync(Proof(mia), default).WaitAsync(TimeSpan.FromSeconds(5)));
        }
        sealed class Broken(bool pump, bool end) : ISteamTickets
        {
            ulong _who; bool _said;
            public bool IsReady => true;
            public SteamTicketStart Begin(byte[] t, ulong s) { _who = s; return SteamTicketStart.Asked; }
            public bool TryNextVerdict(out ulong s, out bool g) { s = _who; g = true; bool x = _who != 0 && !_said; if (x) _said = true; return x; }
            public void End(ulong s) { if (end) throw new InvalidOperationException(); }
            public void Pump() { if (pump) throw new InvalidOperationException(); }
        }
        [Theory] [InlineData(true)] [InlineData(false)]
        public async Task Throws(bool inPump)
        {
            using var id = new SteamIdentity(new Broken(inPump, !inPump)); var steam = new PretendSteam();
            var e = await Record.ExceptionAsync(() => id.CheckAsync(Proof(steam.Open(PretendSteam.Player(1))), default).WaitAsync(TimeSpan.FromSeconds(12)));
            Assert.False(e is TimeoutException, "nobody answered");
        }
        [Fact] public async Task After_dispose()
        {
            var steam = new PretendSteam(); var id = new SteamIdentity(steam.Open(9)); id.Dispose(); await Task.Delay(300);
            await Assert.ThrowsAsync<ObjectDisposedException>(() => id.CheckAsync(Proof(steam.Open(PretendSteam.Player(1))), default).WaitAsync(TimeSpan.FromSeconds(12)));
        }
    }
}
X
dotnet test Tests/Relay.Steam.Tests --nologo --filter "FullyQualifiedName~ReviewTests" 2>&1 | grep -E "error |^  Failed|nobody|Exception|Passed!|Failed!" | cut -c1-200; rm Tests/Relay.Steam.Tests/ReviewTests.cs
python3 - <<"X"
import subprocess
I='Server/Relay.Steam/SteamIdentity.cs';G='Game/Packages/com.relay.steam/Runtime/Steam/';C=G+'SteamChannel.cs'
M=[('BASE',I,'Rest =','Rest  ='),
('waits without steam forever',I,'if (request.GiveUpAt <= now) request','if (request.GiveUpAt < 0) request'),
('no patience once asked',I,'r.GiveUpAt <= now).ToArray','r.GiveUpAt < 0).ToArray'),
('dispose race',I,'if (_stop.IsCancellationRequested) request','if (request.GiveUpAt < 0) request'),
('step throws ends loop',I,'catch (Exception e) { GiveUp','catch (FormatException e) { GiveUp'),
('no answer at the end',I,'GiveUp(() => new ObjectDisposedException(nameof(SteamIdentity)));',''),
('old clock',I,'(long)_time.GetElapsedTime(_began).TotalMilliseconds','checked(_time.GetTimestamp() * 1000) / _time.TimestampFrequency'),
('other id ok',C,' || change.Other != Other',''),('empty ok',C,'message.Payload.Length == 0 || ',''),
('unread no cap',C,'if (State == ChannelState.Open) Read(MostAtOnce, MostUnread);','if (State == ChannelState.Open) Read(MostAtOnce, int.MaxValue);'),
('junk not counted',C,'i < most && _unread.Count < room && _hub','_unread.Count < room && _hub'),('last words lost',C,'if (State == ChannelState.Open) Read(MostAtTheEnd, int.MaxValue);',''),
('number in output','Server/Relay.Steam/Trial.cs','say("a player is connected over Steam")','say($"a player is connected over Steam {channel.Other}")'),]
for n,f,a,b in M:
    s=open(f).read()
    if a not in s: print('MUT',n,'NOT APPLIED',flush=True); continue
    open(f,'w').write(s.replace(a,b,1))
    o=subprocess.run(['timeout','200','dotnet','test','Tests/Relay.Steam.Tests','--nologo'],capture_output=True,text=True).stdout
    e=[l for l in o.splitlines() if 'error ' in l]; x=[l.split('Failed ')[1].split(' [')[0].split('.')[-1] for l in o.splitlines() if l.startswith('  Failed ')]
    print('MUT',n,'COMPILE '+e[0][-140:] if e else 'CAUGHT' if x else 'SURVIVED' if 'Passed!' in o else 'TIMEOUT',x[:3],flush=True); open(f,'w').write(s)
X

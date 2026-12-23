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
        sealed class Broken : ISteamTickets { public bool IsReady => true; public SteamTicketStart Begin(byte[] t, ulong s) => SteamTicketStart.Bad; public bool TryNextVerdict(out ulong s, out bool g) { s = 0; g = false; return false; } public void End(ulong s) { } public void Pump() => throw new InvalidOperationException(); }
        [Fact] public async Task Pump_throws()
        {
            using var id = new SteamIdentity(new Broken()); var steam = new PretendSteam();
            var e = await Record.ExceptionAsync(() => id.CheckAsync(Proof(steam.Open(PretendSteam.Player(1))), default).WaitAsync(TimeSpan.FromSeconds(12)));
            Assert.StartsWith("Steam failed", e!.Message);
        }
        [Fact] public async Task After_dispose()
        {
            var steam = new PretendSteam(); var id = new SteamIdentity(steam.Open(9)); id.Dispose(); await Task.Delay(300);
            await Assert.ThrowsAsync<ObjectDisposedException>(() => id.CheckAsync(Proof(steam.Open(PretendSteam.Player(1))), default).WaitAsync(TimeSpan.FromSeconds(12)));
        }
    }
}
X
dotnet test Tests/Relay.Steam.Tests --nologo --filter "FullyQualifiedName~ReviewTests" 2>&1 | grep -E "error |^  Failed|Message|Exception|Passed!|Failed!" | cut -c1-200; rm Tests/Relay.Steam.Tests/ReviewTests.cs
python3 - <<"X"
import subprocess
I='Server/Relay.Steam/SteamIdentity.cs';G='Game/Packages/com.relay.steam/Runtime/Steam/';C=G+'SteamChannel.cs';H=G+'SteamHub.cs';P=G+'SteamProof.cs'
M=[('BASE',I,'Rest =','Rest  ='),
('ticket twice',I,'_used.Contains(hash) ?','false ?'),('never ends',I,'                _tickets.End(steamId);\n                request','                request'),('late never ends',I,'                _tickets.End(late.SteamId);\n',''),
('no rest',I,'                _resting[late.SteamId] = now + (long)Rest.TotalMilliseconds;\n',''),('bad verdict ok',I,'isGood ? new Identity','true ? new Identity'),('no crowd limit',I,'> MostAtOnce','> 1000000'),
('waits without steam forever',I,'if (request.GiveUpAt <= now) request','if (request.GiveUpAt < 0) request'),
('unsafe ok',C,'!change.IsSafe || ',''),('other id ok',C,' || change.Other != Other',''),('late unreliable',C,'if (message.Number <= _newestUnreliable) continue;',''),('oversize ok',C,'message.Payload.Length > ChannelLimits.MaxBytes(lane)','false'),('empty ok',C,'message.Payload.Length == 0 || ',''),
('unread no cap',C,'if (State == ChannelState.Open) Read(MostUnread);','if (State == ChannelState.Open) Read(int.MaxValue);'),('last words lost',C,'if (State == ChannelState.Open) Read(int.MaxValue);',''),('close at once',C,'_hub.Network.BytesWaiting(Line) == 0 || nowMs >= _closeAt','true'),
('servers may come',H,'SteamId.IsPlayer(change.Other) && ',''),('no waiting cap',H,'< MostWaiting','< 100000'),('no per-player cap',H,'< MostOfOne','< 100000'),('refused not closed',H,'                _network.Close(change.Line, isGentle: false);\n',''),('forget not',H,'_channels.Remove(channel.Line)','_ = channel'),
('wrong number ticket',P,'number != _number || ',''),('ticket not cancelled',P,'if (_number is uint number) _user.CancelTicket(number);',''),('any id',P,' || !SteamId.IsPlayer(steamId)',''),]
for n,f,a,b in M:
    s=open(f).read()
    if a not in s: print('MUT',n,'NOT APPLIED',flush=True); continue
    open(f,'w').write(s.replace(a,b,1))
    o=subprocess.run(['timeout','200','dotnet','test','Tests/Relay.Steam.Tests','--nologo','--filter','FullyQualifiedName!~ReviewTests'],capture_output=True,text=True).stdout
    e=[l for l in o.splitlines() if 'error ' in l]; x=[l.split('Failed ')[1].split(' [')[0].split('.')[-1] for l in o.splitlines() if l.startswith('  Failed ')]
    print('MUT',n,'COMPILE '+e[0][-140:] if e else 'CAUGHT' if x else 'SURVIVED' if 'Passed!' in o else 'TIMEOUT',x[:3],flush=True); open(f,'w').write(s)

X

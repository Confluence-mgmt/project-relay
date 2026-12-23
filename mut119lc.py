import subprocess
H='Server/Relay.Server/MatchHost.cs';T='Tests/Relay.Tools.Tests/Duel/LostClaimTests.cs'
def run(n):
    r=subprocess.run(['dotnet','test','Tests/Relay.Tools.Tests','-p:Optimize=true','--nologo','-v','n','--filter','LostClaimTests'],capture_output=True,text=True);o=r.stdout+r.stderr
    print(n,'->','BUILD '+[l for l in o.splitlines() if 'error' in l][0][:300] if 'error CS' in o else 'ok' if r.returncode==0 else 'FAILS',sorted({l.split('LostClaimTests.')[1].split(' [')[0] for l in o.splitlines() if '[FAIL]' in l}),flush=True)
    return o
base=open(H).read();t=open(T).read()
for n,a,b in [('nothing done','            LetGoForTheLost(arrived);\n',''),('numbers not moved','if (held != null) held.FirstSequence++;',''),('only gone connections','_beat - held.Heard < SilentTicks','true'),('only silent ones','held != null ? _beat - held.Heard < SilentTicks : BotSeats[seat]','held == null || _beat - held.Heard < SilentTicks'),
 ('hasty: 5 ticks','TicksPerSecond / 2;\n\n        private readonly MatchSettings','5;\n\n        private readonly MatchSettings'),('two seconds','SilentTicks = Simulation.TicksPerSecond / 2','SilentTicks = 2 * Simulation.TicksPerSecond'),('never heard','                from.Heard = _beat;\n','')]:
    if n.startswith('hasty'): a,b='SilentTicks = Simulation.TicksPerSecond / 2','SilentTicks = 5'
    assert base.count(a)==1,n
    open(H,'w').write(base.replace(a,b)); o=run(n)
    if n=='nothing done': print('\n'.join(l for l in o.splitlines() if any(x in l for x in('Assert.','Expected','Actual','Collection:')))[:3000])
open(H,'w').write(base)
u=t.replace('''                var (near, far) = MemoryChannel.CreatePair(link ?? LinkConditions.Perfect, (ulong)seat + 1);
                host.Add(far);
''','''                _listener ??= new UdpDevListener(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, 0));
                IChannel near = UdpDevChannel.Connect(_listener.LocalEndPoint);
''').replace("            public Wire Wire { get; }","            public static UdpDevListener? _listener;\n            public Wire Wire { get; }",1).replace("                    Host.Advance(_now);","                    System.Threading.Thread.Sleep(_now > 150_000 ? 1 : 0); while (Player._listener!.TryAccept(out var far)) Host.Add(far);\n                    Host.Advance(_now);")
assert u!=t
open(T,'w').write(u);o=run('real UDP sockets');print('\n'.join(o.splitlines()[-25:]) if 'FAIL' in o else '');open(T,'w').write(t)

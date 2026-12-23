cat > /tmp/mut091.py <<'XEOF'
import os,subprocess,shutil,concurrent.futures as cf,re,sys
P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/';H='Server/Relay.Server/MatchHost.cs';C='Game/Packages/com.relay.client/Runtime/Client/';S='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/MatchBots.cs';D='Game/Assets/Relay/Runtime/'
M=[('markup',P+'LineUp.cs',"c != '<' && ",''),('bidi',P+'LineUp.cs'," && !(c >= '\\u2028' && c <= '\\u202F')",''),('longname',P+'LineUp.cs','name.Length <= MaxLength && ',''),
('holder',P+'LineUp.cs','if (seat.Holder > SeatHolder.Bot) return MessageRefusal.UnknownEnum;',''),('contradiction',P+'LineUp.cs','if ((seat.Holder == SeatHolder.Player) == (seat.Name.Length == 0)) return MessageRefusal.Contradiction;',''),
('joincheck',P+'JoinMessage.cs','PlayerName.IsFine(Name) ? MessageRefusal.None : MessageRefusal.OutOfRange','MessageRefusal.None'),
('logname',H,'_log($"{from.Name} takes seat {seat}");','_log($"{from.Name} takes seat {seat} {join.Name}");'),
('nochange',H,'if (State == HostState.Waiting || State == HostState.Playing) TellWhoIsWho();',''),
('toldalways',H,'if (to == null || to.Told!.IsSame(now)) continue;','if (to == null) continue;'),
('ownteam',H,'if (to == null || to.Told!.IsSame(now)) continue;','if (to == null || to.Seat > 2 || to.Told!.IsSame(now)) continue;'),
('practice',H,'HeroKinds.DefOf(kind, false) != h.Def);','false);'),
('keepname',H,'_names[seat] = join.Name.Length > 0 ? join.Name : $"Player {seat + 1}";','_names[seat] ??= join.Name.Length > 0 ? join.Name : $"Player {seat + 1}";'),
('kits',C+'MatchClient.cs','if (_rules != null && _rules.IsNamedByServer) Own!.Play(Heroes!);',''),
('unknown',C+'MatchClient.cs','State.GiveUpSeat(unknown);\n                        return false;','break;'),
('heroes',C+'ClientState.cs',' || !LineUp.HasSameHeroes(change.LineUp)',''),
('lineupseat',P+'LineUp.cs','seat < WorldState.SeatCount / 2 ? Team.Blue','seat < WorldState.SeatCount / 2 - 1 ? Team.Blue'),
('bots',S,'failed(bot, e);','failed(bot, e); break;'),
('warm','Server/Relay.Server/DevServer.cs','int warm = WarmStart.Play(settings);','int warm = 0;'),
('warmseed','Server/Relay.Server/WarmStart.cs','Map = like.Map, Heroes = like.Heroes, Bots = like.Bots','Map = like.Map'),
('guard',D+'Draw/DuelPainter.cs','int window','int window2'),
('brace',D+'Draw/DuelPainter.cs','guard.BracesOn((int)tick) ? 0.45f : 0.2f','false ? 0.45f : 0.2f'),
('standin',D+'Draw/DuelPainter.cs','standIns[(int)HeroKit.KindOf(casts.KitOf(hero.EntityId))]','standIns[1]'),
('news',D+'Duel/WhoIsWho.cs','if (before == null) continue;',''),
('panelkit',D+'Duel/DuelSession.cs','new OwnPanel(() => HeroKit.Of(client, client.HeroId))','new OwnPanel()'),
('waitkit',D+'Duel/DuelSession.cs','new WaitingSkill(() => HeroKit.Of(client, client.HeroId))','new WaitingSkill()'),
('hopeless',D+'Duel/DuelSession.cs','IsHopeless = Client.State.UnknownHero != null || why','IsHopeless = why'),
]
M=[m for m in M if m[0]!='guard']
root=os.getcwd()
if len(sys.argv)<2:
    for n,f,a,b in M:
        c=open(f).read().count(a)
        if c!=1: print(n,c)
    sys.exit()
def run(m):
    n,f,a,b=m; d=f'/tmp/T-091-review/m/{n}'
    shutil.copytree(root,d,ignore=shutil.ignore_patterns('.git','bin','obj'))
    s=open(f'{d}/{f}').read(); open(f'{d}/{f}','w').write(s.replace(a,b,1)); out=''
    for t,flt in (('Tests/Relay.Protocol.Tests','FullyQualifiedName~Tests'),('Tests/Relay.Client.Tests','FullyQualifiedName~LineUp'),('Tests/Relay.Server.Tests','FullyQualifiedName~BotSeat|FullyQualifiedName~MatchHost'),('Tests/Unity/Relay.Game.CloudTests','FullyQualifiedName~Tests'),('Tests/Relay.Client.Tests','FullyQualifiedName~ReviewLine')):
        try: r=subprocess.run(['dotnet','test',t,'--filter',flt],cwd=d,capture_output=True,text=True,timeout=900)
        except subprocess.TimeoutExpired: out+=f'\n   {t[-12:]} HANGS'; continue
        o=r.stdout
        if ' error CS' in o: out+='\n   '+t+' NO BUILD '+re.search(r'error CS.*',o)[0][:160]; continue
        out+=f'\n   {t[-14:]} {flt[-10:]}: '+(', '.join(sorted(set(x.split('(')[0].split('.')[-1] for x in re.findall(r'^  Failed (\S+)',o,re.M)))) or 'ALL PASS '+str(r.returncode))
    shutil.rmtree(d); return n+out
with cf.ThreadPoolExecutor(3) as e:
    for r in e.map(run,([('none','scripts/server.sh','set -euo','set -euo')] if sys.argv[1]=='0' else [])+M[int(sys.argv[1])::2]): print(r,flush=True)
XEOF
mkdir -p /tmp/T-091-review/m; python3 /tmp/mut091.py 1

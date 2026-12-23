cat > /tmp/mut080.py <<'XEOF'
import os,subprocess,shutil,concurrent.futures as cf,re,sys
V='Server/Relay.Server/TeamView.cs';H='Server/Relay.Server/MatchHost.cs';N='Server/Relay.Server/UnitNames.cs';B='Server/Relay.Server/Baselines.cs';K='Server/Relay.Server/MatchBooks.cs'
P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'
M=[('ticks149', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs', '5 * Simulation.TicksPerSecond;', '5 * Simulation.TicksPerSecond - 1;'),
('noteleport', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs', 'tick.Teleport(hero, Crossroads.SpawnOf(hero.Seat));', 'hero.Position = Crossroads.SpawnOf(hero.Seat);'),
('facing', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs', 'hero.Facing = Crossroads.StartFacingOf(hero.Seat);', ''),
('shield', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs', ' || done.Kind == SimEventKind.ShieldDamaged', ''),
('executed', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs', ' || done.Kind == SimEventKind.Executed', ''),
('stun', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs', '!hero.IsAlive || hero.Has(StatusKind.Stun)', '!hero.IsAlive'),
('dead', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs', '!hero.IsAlive || hero.Has(StatusKind.Stun)', 'hero.Has(StatusKind.Stun)'),
('replaced', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs', 'if (!IsReplaced(tick.Commands, i)) TryStart', 'TryStart'),
('buffer', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs', 'hero.BufferedCast = null;', ''),
('lost', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs', 'hero.LostTargetId = EntityIds.None;', ''),
('hascast', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs', 'hero.Cast.HasValue || HasCast(tick, hero)', 'hero.Cast.HasValue'),
('laterCast', 'Game/Packages/com.relay.core/Runtime/Sim/Loop/Stages/Recall/RecallStage.cs', 'if (hero.RecallStartTick.HasValue && HasCast(tick, hero)) Stop(world, tick, hero);', '_ = hero;'),
('neworder', 'Game/Packages/com.relay.core/Runtime/Sim/Combat/CombatStage.cs', ' && stamped.Command.Verb != Verb.Recall', ''),
('hash', 'Game/Packages/com.relay.core/Runtime/Sim/World/HeroState.cs', 'if (RecallStartTick.HasValue) hasher.Add(RecallStartTick.Value);', ''),
('intake', 'Game/Packages/com.relay.core/Runtime/Sim/Intake/CommandIntake.cs', 'tick.Field == null ? RejectReason.UnknownVerb : (RejectReason?)null', '(RejectReason?)null'),
('castkeep', 'Game/Packages/com.relay.core/Runtime/Sim/Casting/CastingStage.cs', ' || command.Verb == Verb.Recall) continue;', ') continue;'),
('endsees', 'Server/Relay.Server/TeamView.cs', 'e.Amount == 1 ? _seenBefore.Contains(e.UnitId) || IsOwnHero(e.UnitId) : Sees(e.UnitId)', 'Sees(e.UnitId)'),
('endafter', 'Server/Relay.Server/TeamView.cs', '_seenBefore.Contains(e.UnitId) || IsOwnHero(e.UnitId)', '_seenBefore.Contains(e.UnitId) || Sees(e.UnitId)'),
('endown', 'Server/Relay.Server/TeamView.cs', '_seenBefore.Contains(e.UnitId) || IsOwnHero(e.UnitId)', '_seenBefore.Contains(e.UnitId)'),
('endall', 'Server/Relay.Server/TeamView.cs', 'IsOwnHero(e.UnitId) : Sees(e.UnitId)', 'IsOwnHero(e.UnitId) : true'),
('startall', 'Server/Relay.Server/TeamView.cs', 'case MatchEventKind.RecallStarted: return Sees(e.UnitId);', 'case MatchEventKind.RecallStarted: return true;'),
('beforestale', 'Server/Relay.Server/TeamView.cs', '_seenBefore.Clear();', ''),
('endname', 'Server/Relay.Server/TeamView.cs', ' || e.Kind == MatchEventKind.RecallEnded ? e.UnitId', ' ? e.UnitId'),
('clienthome', 'Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs', ' || isBackToLife || isHome)', ' || isBackToLife)'),
('clientload', 'Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs', 'hero.RecallStartTick = seen.RecallStartTick;', ''),
('proto', 'Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/SnapshotMessage.cs', 'RecallStartTick < 0 || RecallStartTick > tick', 'RecallStartTick < 0')]
root=os.getcwd()
def run(m):
    n,f,a,b=m; d=f'/tmp/T-080-review/m/{n}'
    shutil.copytree(root,d,ignore=shutil.ignore_patterns('.git','bin','obj'))
    s=open(f'{d}/{f}').read()
    if s.count(a)<1: return f'{n}: NOT APPLIED'
    open(f'{d}/{f}','w').write(s.replace(a,b,1))
    out=''; T=subprocess.TimeoutExpired
    for t,flt in (('Relay.Protocol.Tests','FullyQualifiedName~Tests'),('Relay.Sim.Tests','FullyQualifiedName~Recall|FullyQualifiedName~Loop|FullyQualifiedName~Intake|FullyQualifiedName~World|FullyQualifiedName~Combat|FullyQualifiedName~Casting'),('Relay.Client.Tests','FullyQualifiedName!~Review'),('Relay.Server.Tests','FullyQualifiedName~Server.Tests.Recall|FullyQualifiedName~HackerProbe|FullyQualifiedName~Announcement'),('Relay.Server.Tests','FullyQualifiedName~ReviewProbe')):
        try: r=subprocess.run(['dotnet','test',f'Tests/{t}','--filter',flt],cwd=d,capture_output=True,text=True,env={**os.environ,'SEEDS':'80'},timeout=700)
        except T: out+='\n   '+t+' '+flt[-12:]+': HANGS'; continue
        o=r.stdout
        if ' error CS' in o: return f'{n}: DOES NOT BUILD '+re.search(r'error CS.*',o)[0][:200]
        out+=f'\n   {t} {flt[-12:]}: '+(', '.join(sorted(set(x.split('(')[0].split('.')[-1] for x in re.findall(r'^  Failed (\S+)',o,re.M)))) or 'ALL PASS '+str(r.returncode))
    shutil.rmtree(d); return n+out
part=int(sys.argv[1]);of=int(sys.argv[2])
with cf.ThreadPoolExecutor(3) as e:
    for r in e.map(run,M[part::of]): print(r,flush=True)
XEOF
mkdir -p /tmp/T-080-review/m; python3 /tmp/mut080.py 0 2

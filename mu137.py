import subprocess
C='Game/Packages/com.relay.core/Runtime/Sim/';T='Server/Relay.Server/TeamView.cs';K=C+'Bots/Whole/BotKit.cs';S=C+'Bots/Whole/BotScene.cs';D='Game/Assets/Relay/Runtime/Draw/DuelPainter.cs'
sv=('Tests/Relay.Server.Tests','VisibilityTests');vx=('Tests/Relay.Sim.Tests','VexTests');bt=('Tests/Relay.Sim.Tests','BotHandsTests');ar=('Tests/Relay.Sim.Tests','AttackReachTests');ui=('Tests/Unity/Relay.Game.CloudTests','StripViewTests')
M=[('leap sees into brush',C+'Casting/Leaps.cs','IsSeen(world, tick, hero, target)','target.IsAlive',vx),
('no middle of the strip',T,'\n            || SeesPlace(world, new Vec2((strip.From.X + strip.To.X) / 2, (strip.From.Y + strip.To.Y) / 2), true)','',sv),
('mark told to all',T,'seesTarget = Sees(e.TargetId);','seesTarget = Sees(e.TargetId) || e.Kind == SimEventKind.Marked;',sv),
('mark names the unseen',T,'CastName(e.CastId, !seesSource), Name(e.SourceId)','CastName(e.CastId, !seesSource), e.Kind == SimEventKind.Marked ? e.SourceId : Name(e.SourceId)',sv),
('no chain at all',K,'isOnlySecond && (scene.Tick','isOnlySecond && (true || scene.Tick',bt),
('chain for every button',K,' || isOnlySecond && !IsSecond(scene, ability)) continue',') continue',bt),
('chain at once',K,'scene.Tick < scene.Memory.NextChainTick || ','',bt),
('strike after a dash never',K,'scene.Memory.StrikeUntil = scene.Tick + StrikeAfterDashTicks;','',bt),
('440 to 432',C+'Combat/CombatStage.cs','HeroReleaseGraceMm = 440','HeroReleaseGraceMm = 432',ar),
('own strip red too',D,'bool isDanger = strips[i].Team != mine;','bool isDanger = strips[i].Team != mine || true;',ui),('no edge',D,'if (!isDanger) continue;','continue;',ui)]
for n,f,a,b,(p,flt) in M:
    s=open(f).read()
    if s.count(a)!=1: print('MUT',n,'BAD',s.count(a),flush=True); continue
    open(f,'w').write(s.replace(a,b))
    r=subprocess.run(['dotnet','test',p,'-p:Optimize=true','--nologo','-v','n','-p:TreatWarningsAsErrors=false','--filter','FullyQualifiedName~'+flt],capture_output=True,text=True);o=r.stdout+r.stderr
    e=[l for l in o.splitlines() if 'error CS' in l]
    print('MUT',n,'BUILD '+e[0][-160:] if e else 'green' if r.returncode==0 else 'RED',sorted({l.strip().split('Failed ')[1].split(' [')[0][-80:] for l in o.splitlines() if l.strip().startswith('Failed ') and 'load' not in l})[:4],flush=True)
    open(f,'w').write(s)

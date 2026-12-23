cat > /tmp/m.py <<'P'
import subprocess,re
S='Game/Packages/com.relay.core/Runtime/Sim/'; C='Game/Packages/com.relay.client/Runtime/Client/'
T,L,M,K,H,R=S+'World/TickData.cs',S+'Loop/Simulation.cs',S+'Movement/MovementStage.cs',S+'World/KeptArrays.cs',S+'World/HeroState.cs',S+'Navigation/RampartTerrain.cs'
O,U=C+'OwnHero.cs',C+'ShownUnits.cs'
G='FullyQualifiedName~QuietGuess'; W='FullyQualifiedName~ReusedTick'
A=[('none',T,'','',G),('none',T,'','',W),
('a new tick each time',O,' { IsTickReused = true }','',G),
('a list in movement',M,'            var living = _workLiving;','            var living = new List<HeroState>();',G),
('a lambda in movement',M,'            _workLandings.Resolve(','            int now = world.Tick; if (living.Exists(h => h.Hp == -now)) return;\n            _workLandings.Resolve(',G),
('a new route',M,'            var route = _workRoutes.For(hero, 1);','            var route = new Vec2[1];',G),
('a new array of minions',U,'_shown.Count <= MostMinions ? _minionArrays[_shown.Count] : ','',G),
('a new list of statuses',O,'Of(_statuses, own.Statuses.Count)','new Status[own.Statuses.Count]',G),
('a lambda in Take',O,'            DropFinishedSlides();\n            if (_isOver','            DropFinishedSlides(); Safely(() => _nowMs = nowMs);\n            if (_isOver',G),
('one list keeps the last tick',T,'            CastRefusals.Clear();\n','',W),
('landings kept',T,'            Landing.Clear();\n','',W),
('start places kept',T,'StartPositions[i] = world.Heroes[i].Position;','_ = i;',W),
('routes shared by two matches',K,'if (_owners[hero.Seat] != hero)','if (_owners[hero.Seat] == null)',W),
('count of an earlier tick',M,'            Array.Clear(before, 0, before.Length);\n','',W),
('a status too long',H,'if (one.EndTick > tick) left++;','if (one.EndTick >= tick) left++;',W)]
for name,f,a,b,t in A:
    src=open(f).read()
    if a and src.count(a)!=1: print('BAD',name,src.count(a),flush=True); continue
    open(f,'w').write(src.replace(a,b) if a else src)
    p=subprocess.run(f'dotnet test {"Tests/Relay.Client.Tests" if t==G else "Tests/Relay.Sim.Tests"} --nologo --filter "{t}"',shell=True,capture_output=True,text=True); r=p.stdout+p.stderr
    print(name,'->',sorted(set(re.findall(r'^\s+Failed [\w.]*\.(\w+)',r,re.M))) or re.findall(r'error \w+\d+[^\n]{0,110}',r)[:1] or ('SURVIVED' if p.returncode==0 else r[-200:]),flush=True)
    open(f,'w').write(src)
P
python3 -I /tmp/m.py

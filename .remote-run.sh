cat > /tmp/m.py <<'P'
import subprocess,re
S='Game/Assets/Relay/Runtime/Sound/SoundSigns.cs';B='Game/Assets/Relay/Runtime/Sound/SoundBook.cs';Y='Game/Assets/Relay/Runtime/Sound/SoundPlayer.cs'
M=[
('no wall between',S,'return book.FreeWay(from, way, (int)(along * 1000f)) >= along - BodyMetres;','return true;'),
('no leap',S,' + (ability.Dash?.DistanceMm ?? 0)',''),
('no worse',S,'CanBeWorse = 1.5f','CanBeWorse = 1f'),
('no execute',S,' + most * (shot.ExecuteBelowBp / 10_000f)',''),
('shields not counted',S,'health += newest.Own.Shields[i].Amount;',';'),
('own seams',S,'seam.Team == me.Team || ',''),
('late seams',S,'newest.Tick > seam.RiseTick || ',''),
('seam length ignored',S,' - seam.LengthMm / 2000f)',')'),
('gate forgets nothing',S,'ForgetsTicks = 60','ForgetsTicks = 0'),
('gate keeps after another',S,'                    last = -ForgetsTicks;\n                    continue;','                    continue;'),
('dead gate',S,' || unit.Hp <= 0',''),
('gate deadly at one shot',S,'GateShots = 2f','GateShots = 1f'),
('dead men warned',S,' && own.Hp > 0',''),
('after the end',S,' || session.Client.State.Result != null',''),
('unseen recall',S,'                else if (!isMine) continue;\n',''),
('stale recall',S,' || said.Tick < newestTick - SoundBook.StaleTicks',''),
('recall not stopped',S,'if (!isStart) player.Stop(OwnerOf(said.UnitId));',''),
('foes pings',S,' && LineUp.TeamOf(seat) == mine',''),
('any shot is an ultimate',S,' || !IsUltimate(book, shot)',''),
('late cast',S,' || session.Picture.Now >= cast.StartTick + shot.ReleaseTick',''),
('behind him',S,'along < 0f || ',''),
('told again',S,'            Note(castId);\n',''),
('told seams again',S,'                Note(name);\n',''),
('friends ultimate',S,' || foe.Team == me.Team',''),
('friends shot',S,' || LineUp.TeamOf(shot.SourceId - EntityIds.FirstHero) == me.Team',''),
('old rams horn',S,'Math.Max(before, newest.Tick - StartTicks)','before'),
('smith rams forgotten',S,'smithRams = Math.Max(smithRams, Math.Max(newest.Smith','_ = Math.Max(smithRams, Math.Max(newest.Smith'),
('signs of old match',B,'            signs.Forget();\n',''),
('worked unseen',B,'if (heroes != null && Interpolation.TryFind(heroes, heroId, out HeroPose hero)) Play','HeroPose hero = default; if (heroes != null && (Interpolation.TryFind(heroes, heroId, out hero) || true)) Play'),
('crit of another',B,'crits[i].HeroId == hit.HeroId && ',''),
('danger ducked',Y,'def.Ducks || def.Rank == 0 || ','def.Ducks || '),
('facing not final','x','',''),
]
def t():
    p=subprocess.run('timeout 280 dotnet test Tests/Unity/Relay.Game.CloudTests --nologo -v q --filter "FullyQualifiedName~SoundTests"',shell=True,capture_output=True,text=True)
    o=p.stdout+p.stderr
    if ': error' in o: return 'BUILD '+re.search(r'error .*',o).group(0)[:140]
    return 'SURVIVED' if p.returncode==0 else 'killed '+' '.join(sorted(set(re.findall(r'^\s+Failed (\w+)',o,re.M)))[:3])
print('base',t(),flush=True)
for n,f,a,b in M:
    if f=='x': continue
    s=open(f).read()
    if s.count(a)<1: print(n,'NOT FOUND'); continue
    open(f,'w').write(s.replace(a,b,1)); print(n,'->',t(),flush=True); open(f,'w').write(s)
P
python3 /tmp/m.py

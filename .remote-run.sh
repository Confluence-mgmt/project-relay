cat > /tmp/m.py <<'P'
import subprocess,re,sys
R='Game/Assets/Relay/Runtime/'; S,P,B,K=[R+'Smith/'+x for x in('SmithShow.cs','SmithPainter.cs','SmithBar.cs','ClaimKey.cs')]
W,V,T,M,D=R+'Ramparts/RampartPainter.cs',R+'Match/MatchView.cs',R+'Match/MatchText.cs',R+'Draw/Minimap.cs',R+'Duel/DuelControls.cs'
A=[('none',S,'',''),
('seam after rise',W,'now <= one.RiseTick','now <= one.RiseTick + 20'),
('wall too long there',W,'now >= one.EndTick','now >= one.EndTick + 9000'),
('danger for friends',W,'one.Team != mine','true'),
('danger zone too small',W,'width + 2f * def','width + 1f * def'),
('seam along the aim',W,'along = new MapPoint(across.Y, -across.X);\n            float length = one.LengthMm / 1000f, width = one.WidthMm / 1000f, done','along = across;\n            float length = one.LengthMm / 1000f, width = one.WidthMm / 1000f, done'),
('wall along the aim',W,'LookRotation(new Vector3(across.X, 0f, across.Y)','LookRotation(new Vector3(along.X, 0f, along.Y)'),
('one post for both',W,'one.Team == Team.Blue ? round : square','round'),
('light does not run out',W,'length * part','length'),
('wall sinks away',W,'Lowest = 0.6f','Lowest = 0f'),
('line locked too early',S,'lockedOn >= windupFrom','true'),
('line does not fill',S,'Part(now - windupFrom, SmithClock.WindupTicks)','0f'),
('line through walls',P,'freeWay(default, aim, SmithWaves.Strike.RangeMm)','SmithWaves.Strike.RangeMm / 1000f'),
('line too thin',P,'float wide = SmithWaves.Strike.WidthMm / 1000f;','float wide = SmithWaves.Strike.WidthMm / 2000f;'),
('seals swapped',P,'i >= smith.Now.BrokenSeals','i < smith.Now.BrokenSeals'),
('seals while kneeling',P,'if (!smith.IsKneeling) DrawSeals','DrawSeals'),
('strike goes on after a hit',S,'Strike = wave.EndedAt(tick);','return;')]
C=[('none',S,'',''),
('return: no edges for whom it hurts',P,'if (team != mine) Edges','if (team == mine) Edges'),
('return wave of the wrong team',P,'thrown.Team != mine','false'),
('red claim whole',P,'if (team == Team.Red && k % 3 == 2) continue;',''),
('arcs on one another',P,'0.45f * i','0f * i'),
('claim does not grow',S,'Part(now - claim.StartTick, SmithClock.ClaimTicks)','1f'),
('never lets go',K,'client.LetGo();',''),
('lane without a claim',K,' && smith.ClaimOf(client.HeroId).HasValue',''),
('old press not told',K,'pressedAt + AnswerSeconds','pressedAt + 9999'),
('key when dead',B,' || !own.IsAlive',''),
('key from far away',B,' || own.Position.Length > Near',''),
('closer never told',S,'place.Length <= SmithState.ClaimReachMm / 1000f','true'),
('key over the console',B,'at.y = Mathf.Min(','at.y = Mathf.Max('),
('key among the names',B,'-Below','Below'),
('lanes swapped',B,'n / 100_000 % 10 == 1','n / 100_000 % 10 == 2'),
('only the blue rams',B,'if (smith.RedRams is SmithRamsSnapshot red)','if (!isBoth && smith.RedRams is SmithRamsSnapshot red)'),
('map: road swapped',V,'road.Y >= 0f','road.Y < 0f')]
E=[('none',S,'',''),
('keys swapped',D,'wasPressedThisFrame ? Relay.Sim.SmithLane.Upper : isLower ? Relay.Sim.SmithLane.Lower','wasPressedThisFrame ? Relay.Sim.SmithLane.Lower : isLower ? Relay.Sim.SmithLane.Upper'),
('late one not told he comes',S,'if (!hasLooked && newest.Match != null)','if (hasLooked && newest.Match == null)'),
('late one not told he goes',S,'if (IsHere && GoesOn == null)','if (IsHere && GoesOn == 1)'),
('late one sees no line',S,'!isKnown ? 1f','!isKnown ? 0f'),
('next match keeps him',V,'            Smith.Forget();\n',''),
('own end not told',V,'said.HeroId == client.HeroId) claimEnd','said.HeroId != client.HeroId) claimEnd'),
('not on the small map',M,'if (smith.IsHere)','if (false && smith.IsHere)'.replace('false && ','smith.IsKneeling && ')),
('walls only in a match',V,'if (newest != null) ramparts','if (newest != null && Panel.IsMatch) ramparts'),
('F in a duel',K,'if (client.State.Newest?.Match == null) return;',''),
('smith has no name',T,'if (id == EntityIds.Smith) return "the Smith";',''),
('news without the taker',T,'took','felled'),
('new on a frame: smith',P,'float near = SmithState','var _ = new int[20]; float near = SmithState'),
('new on a frame: wall',W,'float grown =','var _ = new int[20]; float grown ='),
('line under the clock hidden in overtime',V,'isOvertime ? 36f : 0f','0f')]
for name,f,a,b in [m for m in A+C[1:]+E[1:]+[('never full on the map',M,'if (!smith.IsKneeling) Dot','Dot')] if m[0] in ['none', 'wall too long there', 'line through walls', 'red claim whole', 'arcs on one another', 'not on the small map', 'F in a duel', 'line under the clock hidden in overtime', 'never full on the map']]:
    src=open(f).read()
    if a and src.count(a)<1: print('BAD',name,src.count(a),flush=True); continue
    open(f,'w').write(src.replace(a,b) if a else src)
    p=subprocess.run('dotnet test Tests/Unity/Relay.Game.CloudTests --nologo --logger "console;verbosity=normal" --filter "FullyQualifiedName~SmithViewTests|FullyQualifiedName~RampartViewTests|FullyQualifiedName~MatchTextTests"',shell=True,capture_output=True,text=True); r=p.stdout+p.stderr
    print(name,'->',sorted(set(re.findall(r'^\s+Failed (\w+)',r,re.M))) or re.findall(r'error CS\d+[^\n]{0,90}',r)[:1] or ('SURVIVED' if p.returncode==0 else r[-200:]),flush=True)
    open(f,'w').write(src)
P
sed -i "1i PART='PP'" /tmp/m.py
python3 -I /tmp/m.py

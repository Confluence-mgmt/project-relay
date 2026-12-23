cat > /tmp/m.py <<'P'
import subprocess,re,sys
R='Game/Assets/Relay/Runtime/'; S,P,B,K=[R+'Smith/'+x for x in('SmithShow.cs','SmithPainter.cs','SmithBar.cs','ClaimKey.cs')]
W,V,T,M,D=R+'Ramparts/RampartPainter.cs',R+'Match/MatchView.cs',R+'Match/MatchText.cs',R+'Draw/Minimap.cs',R+'Duel/DuelControls.cs'
L=[('none',S,'',''),
('band with the thickness',W,'float reach = 2f * def.HurtsWithinMm / 1000f','float reach = width + 2f * def.HurtsWithinMm / 1000f'),
('foe broken claim told as mine',V,' && said.HeroId == client.HeroId) claimEnd',') claimEnd'),
('held F kept in a new match',V,'            claimKey.Forget();\n',''),
('sides swapped',B,'n >= 3_000 ? "red" : "blue"','n >= 3_000 ? "blue" : "red"'),
('side of a bot told twice',B,'name.StartsWith(DuelText.NameOf(team), System.StringComparison.Ordinal) ? 0 : ',''),
('lets go never',K,'client.LetGo();','')]
for name,f,a,b in L:
    src=open(f).read()
    if a and src.count(a)<1: print('BAD',name,src.count(a),flush=True); continue
    open(f,'w').write(src.replace(a,b) if a else src)
    p=subprocess.run('dotnet test Tests/Unity/Relay.Game.CloudTests --nologo --logger "console;verbosity=normal" --filter "FullyQualifiedName~SmithViewTests|FullyQualifiedName~RampartViewTests|FullyQualifiedName~MatchTextTests"',shell=True,capture_output=True,text=True); r=p.stdout+p.stderr
    print(name,'->',sorted(set(re.findall(r'^\s+Failed (\w+)',r,re.M))) or re.findall(r'error CS\d+[^\n]{0,90}',r)[:1] or ('SURVIVED' if p.returncode==0 else r[-200:]),flush=True)
    open(f,'w').write(src)
P
sed -i "1i PART='PP'" /tmp/m.py
python3 -I /tmp/m.py

cat > /tmp/mm.py <<'X'
import subprocess,re
R='Game/Assets/Relay/Runtime/'; D=R+'Duel/DuelScreen.cs'; C=R+'Duel/DuelControls.cs'; S=R+'Settings/SettingsScreen.cs'
L=[(None,D,'',''),
('shop silent',D,'            shop.Window.Heard = sound => Sounds?.Click(sound);\n',''),
('last row',R+'Settings/SettingsWindow.cs','while (SettingsPlaces.IsRight(ActionInfo.All[last].Group) != isRight) last--;','')]
for n,f,a,b in L:
    o=open(f).read()
    if n:
        if o.count(a)!=1: print('MUT',n,'NOT APPLIED',o.count(a),flush=True); continue
        open(f,'w').write(o.replace(a,b))
    t=subprocess.run(['timeout','300','dotnet','test','Tests/Unity/Relay.Game.CloudTests'],capture_output=True,text=True).stdout
    e=re.findall(r'error \w+: .{0,80}',t)[:1]; r=sorted(set(re.findall(r'^  Failed (\w+)',t,re.M)))
    print('MUT',n,e or ('CAUGHT' if r else 'SURVIVED'),r[:4],flush=True); open(f,'w').write(o)
X
python3 /tmp/mm.py

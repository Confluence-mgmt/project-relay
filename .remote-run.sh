cat > /tmp/m.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/Shop/'; W,P,S=[R+x for x in('ShopWindow.cs','ShopPainter.cs','ShopScreen.cs')]
M=[('none',W,'',''),
('enter goes on',W,'pressed.Again = false;',''),
('seat goes on',W,'pressed.Seat = null;',''),
('left click goes on',W,'pressed.RightClick = pressed.LeftClick = false;','pressed.RightClick = false;'),
('right click goes on',W,'pressed.RightClick = pressed.LeftClick = false;','pressed.LeftClick = false;'),
('closing click goes on',W,'wasShown = IsShown && !IsAside;','wasShown = false;'),
('keys while typing',W,'if (IsTyping) pressed = new','if (false) pressed = new'),
('takes clicks while aside',W,'if (IsAside)\n','if (false)\n'),
('eats while aside',W,'!wasShown && !IsShown || IsAside','!wasShown && !IsShown'),
('drawn while aside',P,'if (state.IsShown && !state.IsAside)','if (state.IsShown)'),
('never aside',S,'Window.IsAside = DuelControls.IsTableHeld();',''),
('stays aside when closed',W,'IsShown = IsTyping = IsAside = false;','IsShown = IsTyping = false;')]
for name,f,a,b in M:
    src=open(f).read()
    if a and src.count(a)!=1: print('BAD',name,src.count(a),flush=True); continue
    open(f,'w').write(src.replace(a,b) if a else src)
    p=subprocess.run('dotnet test Tests/Unity/Relay.Game.CloudTests --nologo --logger "console;verbosity=normal" --filter FullyQualifiedName~ShopWindowTests',shell=True,capture_output=True,text=True); r=p.stdout+p.stderr
    print(name,'->',sorted(set(re.findall(r'^\s+Failed (\w+)',r,re.M))) or re.findall(r'error CS\d+[^\n]{0,90}',r)[:1] or ('SURVIVED' if p.returncode==0 else r[-200:]),flush=True)
    open(f,'w').write(src)
P
python3 -I /tmp/m.py

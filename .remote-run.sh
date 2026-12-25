cat > /tmp/mm.py <<'X'
import subprocess,re
R='Game/Assets/Relay/Runtime/'; C=R+'Duel/DuelControls.cs'
KB='keys != null && keys.%sKey.wasPressedThisFrame'
L=[(None,C,'',''),
('claim fixed',C,'pressed.Claim = IsPressed(GameAction.Interact)','pressed.Claim = '+KB%'f'),
('claim held fixed',C,'pressed.HoldsClaim = Reader.IsHeld(GameAction.Interact)','pressed.HoldsClaim = keys != null && keys.fKey.isPressed'),
('table fixed',C,'KeyReader.IsDown(Keys, GameAction.Table, IsTyping)','Keyboard.current.tabKey.isPressed'),
('stop fixed',C,'pressed.Stop = IsPressed(GameAction.Stop)','pressed.Stop = '+KB%'s'),
('hold fixed',C,'pressed.Hold = IsPressed(GameAction.Hold)','pressed.Hold = '+KB%'h'),
('recall fixed',C,'pressed.Recall = IsPressed(GameAction.Recall)','pressed.Recall = '+KB%'b'),
('focus fixed',C,'&& Reader.IsHeld(GameAction.Move)','&& mouse.rightButton.isPressed'),
('table letter',C,'GameAction.Table, IsTyping)','GameAction.Table, false)'),
('letters are keys',C,'Reader.Read(Keys, IsTyping)','Reader.Read(Keys)'),
('mouse over shop',R+'Shop/ShopWindow.cs','                DuelControls.DropMouse(ref pressed);\n',''),
('escape and Q in a room',R+'Lobby/LobbyWindow.cs','orders = new DuelButtons(); // also','orders.HasKeys = false; // also'),
('deaf',R+'Shop/ShopScreen.cs','Window.IsTyping || Window.IsDeaf','Window.IsTyping'),
('aside under a window',R+'Shop/ShopScreen.cs','pressed.HasKeys && DuelControls.IsTableHeld()','DuelControls.IsTableHeld()'),
('no word',R+'Settings/SettingsText.cs','if (!keys.HasKey(action.Action) && keys','if (false && keys')]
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

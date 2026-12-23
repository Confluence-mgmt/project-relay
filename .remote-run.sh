cat > /tmp/mm.py <<'X'
import subprocess,re
R='Game/Assets/Relay/Runtime/'; D=R+'Duel/DuelScreen.cs'; C=R+'Duel/DuelControls.cs'; S=R+'Settings/SettingsScreen.cs'
L=[(None,D,'',''),
('orders pass through',S,'if (Window.TakesInput) pressed = new DuelButtons();',''),
('closing press is an order',S,'if (Window.TakesInput)','if (Window.IsShown)'),
('opener ignores others',S,'!pressed.HasKeys || !screen.read.Escape','!screen.read.Escape'),
('opener passes on',S,'                screen.Window.Open();\n                pressed = new DuelButtons();','                screen.Window.Open();'),
('window above ignored',S,'            if (!pressed.HasKeys) read = new SettingsButtons { Mouse = read.Mouse };\n',''),
('keys of the start',D,'            DuelControls.Keys = Settings.Keys;\n',''),
('table shines',D,'(hasKeys && DuelControls.IsTableHeld()','(DuelControls.IsTableHeld()'),
('target shines',D,'isFree: !settings.Window.TakesInput','isFree: true'),
('shop above settings',D,'            Windows.Add(settings);\n','            Windows.Insert(1, settings);\n'),
('two owners',D,'            Windows.Remove(settings.Opener);\n            Windows.Remove(settings);\n',''),
('not saved at the end',D,'            settings?.Window.SaveNow();\n',''),
('choice not taken',R+'Specs/SpecWindow.cs','                pressed.Choice = null;\n',''),
('shop leaves choice',R+'Shop/ShopWindow.cs','            pressed.Choice = null;\n',''),
('lane on old keys',C,'pressed.Choice is ChoiceSide side','pressed.Seat is int && pressed.Choice is ChoiceSide side'),
('caps stay',R+'Settings/KeyCaps.cs','namesOf == keys && version == keys.Version','namesOf == keys'),
('caps after focus',C,'                KeyCaps.Forget();\n',''),
('shop right click',R+'Shop/ShopControls.cs',' || left.HasKeys && DuelControls.Keys.ActionOf(GameKey.MouseRight) != GameAction.Move',''),
('spec silent',R+'Specs/SpecWindow.cs','Heard?.Invoke(Sound.Choose);',''),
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

cat > /tmp/m.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/Shop/'; W,P,S=[R+x for x in('ShopWindow.cs','ShopPainter.cs','ShopScreen.cs')]
Q,C,G=R+'IShop.cs',R+'ShopControls.cs','Game/Assets/Relay/Runtime/Duel/DuelControls.cs'
M=[('none',W,'',''),
('taken after the match',W,'wasShown = hasSeen = false;','hasSeen = false;'),
('both guards for no shop',S,'if (shop == null) return;\n            Window.IsAside','if (shop == null) { Window.Filter(ref pressed, view); return; }\n            Window.IsAside'),
('keys under a window',C,'if (!left.HasKeys)','if (!left.HasKeys && read.Enter && read.Escape)'),
('enter under a window',C,'read.Enter &= left.Again;',''),
('click under a window',C,'read.Click &= left.LeftClick;',''),
('right click under a window',C,'read.RightClick &= left.RightClick;',''),
('keys left for those below',W,'pressed.Again = pressed.HasKeys = false;','pressed.Again = false;'),
('buys do not wait',W,'item == ItemId.None || IsWaiting(now)','item == ItemId.None'),
('sales do not wait',W,'slot < 0 || IsWaiting(now)','slot < 0'),
('undo does not wait',W,'            if (IsWaiting(now)) return;\n',''),
('a sale is not waited for',W,'                waitsUntil = now + AnswerSeconds;\n                shop.Sell(slot);','                shop.Sell(slot);'),
('an undo is not waited for',W,'                waitsUntil = now + AnswerSeconds;\n                shop.Undo();','                shop.Undo();'),
('any version is an answer',W,'if (slots[slot] != before[slot]) waitsUntil','waitsUntil'),
('no answer but the time',W,'if (slots[slot] != before[slot]) waitsUntil = -10f;',''),
('waits after a refusal',W,'            waitsUntil = -10f;\n            Say(','            Say('),
('waits in the next match',W,'waitsUntil = deafUntil = -10f;','deafUntil = -10f;'),
('waits too short',W,'AnswerSeconds = 1f','AnswerSeconds = 0.5f'),
('waits for ever',W,'AnswerSeconds = 1f','AnswerSeconds = 100f'),
('letters go on when he is hurt',W,'if (IsTyping) deafUntil = now + DeafSeconds;',''),
('p opens it again',W,'!IsTyping && now >= deafUntil','!IsTyping'),
('deaf without typing',W,'if (IsTyping) deafUntil','deafUntil'),
('deaf for the mouse',W,'if (last < deafUntil) pressed = MouseOf(pressed);','if (last < deafUntil) pressed = new DuelButtons();'),
('deaf too long',W,'DeafSeconds = 0.5f','DeafSeconds = 5f'),
('attacks without the cap',R+'ShopText.cs','StatFormulas.BasicHundredths(sheet.Hero.BasicHundredths, sheet[stat])','(sheet.Hero.BasicHundredths * 10000.0 / (10000 + sheet[stat]))')]
for name,f,a,b in M:
    src=open(f).read()
    if a and src.count(a)!=1: print('BAD',name,src.count(a),flush=True); continue
    open(f,'w').write(src.replace(a,b) if a else src)
    p=subprocess.run('dotnet test Tests/Unity/Relay.Game.CloudTests --nologo --logger "console;verbosity=normal" --filter FullyQualifiedName~ShopWindowTests',shell=True,capture_output=True,text=True); r=p.stdout+p.stderr
    print(name,'->',sorted(set(re.findall(r'^\s+Failed (\w+)',r,re.M))) or re.findall(r'error CS\d+[^\n]{0,90}',r)[:1] or ('SURVIVED' if p.returncode==0 else r[-200:]),flush=True)
    open(f,'w').write(src)
P
python3 -I /tmp/m.py

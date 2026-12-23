cat > /tmp/m.py <<'P'
import subprocess,re
R='Game/Assets/Relay/Runtime/Shop/'; W,P,T,L,C=[R+x for x in('ShopWindow.cs','ShopPainter.cs','ShopText.cs','ShopPlaces.cs','ShopControls.cs')]
M=[('none',W,'',''),
('stays open when he walks off',W,'wasOpenHere && !shop.IsOpen || ',''),
('stays open when hurt',W,' || shop.LastHurtTick != hurtTick',''),
('asks without gold',W,'if (why == ShopRefusal.None) shop.Buy(item);','if (why != ShopRefusal.NotAtHome) shop.Buy(item);'),
('sells far away',W,'if (!shop.IsOpen) Say(ShopText.Of(ShopRefusal.NotAtHome, 0), now);\n            else shop.Sell(slot);','shop.Sell(slot);'),
('right click goes through',W,'pressed.RightClick = false;',''),
('casts while typing',W,'if (IsTyping) pressed.Stop','if (false && IsTyping) pressed.Stop'),
('V while typing',W,'if (!IsTyping)\n            {','if (IsShown || !IsTyping)\n            {'),
('double click never ends',W,'now < clickedAt + DoubleClickSeconds','now >= clickedAt'),
('parts not taken out of the sheet',P,'foreach (ItemId part in item.Parts) bag.Remove(part);',''),
('old price',P,'int price = shop.PriceNow(item.Id);\n                prices','int price = item.Price;\n                prices'),
('gold not read again',P,'var key = (shop.Gold,','var key = (0,'),
('spec ignored',P,'shop.AddOtherStats(stacks);',''),
('cut is what is left',T,'StatTable.FullBp - StatTable.HealingCutBp','StatTable.HealingCutBp'),
('listens for ever',C,'if (heard != null) heard.onTextInput -= Hear;',''),
('level ignored',P,'new StatSheet(shop.Hero, shop.Level, stacks)','new StatSheet(shop.Hero, 1, stacks)'),
('never see-through',W,'(shop.IsWalking ? -passed : passed)','passed'),
('signs stay solid',P,'Plate(pen, where, Palette.Faint(Look.Hollow, light));','pen.Round(where, Palette.Faint(Look.Hollow, light), Look.Corner);'),
('dear is gold in the list',P,'isMine || !isDear[(int)item.Id] ? Look.Brass : Look.Ash','Look.Brass'),
('only the wide one',L,'Below.UnitOf(view) > Beside.UnitOf(view) ? Below : Beside','Beside'),
('covers the buttons',L,'(area.height - Console * scale) / (Height','area.height / (Height'),
('saying over the buttons',P,'Mathf.Min(window.yMax + 6f * unit, console - 44f * unit)','window.yMax + 6f * unit'),
('new on a frame',W,'            if (Saying != null && now >','            var _ = new int[2]; if (Saying != null && now >')]
for name,f,a,b in M[12:]:
    src=open(f).read()
    if a and src.count(a)!=1: print('BAD',name,src.count(a),flush=True); continue
    open(f,'w').write(src.replace(a,b) if a else src)
    p=subprocess.run('dotnet test Tests/Unity/Relay.Game.CloudTests --nologo --logger "console;verbosity=normal" --filter FullyQualifiedName~ShopWindowTests',shell=True,capture_output=True,text=True); r=p.stdout+p.stderr
    print(name,'->',sorted(set(re.findall(r'^\s+Failed (\w+)',r,re.M))) or re.findall(r'error CS\d+[^\n]{0,90}',r)[:1] or ('SURVIVED' if p.returncode==0 else r[-200:]),flush=True)
    open(f,'w').write(src)
P
python3 -I /tmp/m.py

cat > /tmp/b.py <<'E'
import subprocess
D='Game/Assets/Relay/Runtime/'
B=[
('block holds',D+'Duel/OwnPanel.cs','ability.Guard?.IsHeld == true || ',''),
('perfect block holds',D+'Duel/OwnPanel.cs',' || cast.DashStopped && !ability.Dash.HasValue',''),
('stopped dash frees',D+'Duel/OwnPanel.cs','cast.DashStopped && !ability.Dash.HasValue','cast.DashStopped'),
('every cast frees',D+'Duel/OwnPanel.cs','(!isRunning && IsHolding(kit, own.Cast))','false'),
('lowest window first',D+'Duel/DuelScreen.cs','for (int i = Windows.Count - 1; i >= 0; i--) Windows[i].Filter','for (int i = 0; i < Windows.Count; i++) Windows[i].Filter'),
('again by key behind',D+'Duel/DuelScreen.cs','=> pressed.Again','=> DuelControls.Read(picture).Again'),
('again by click behind',D+'Duel/DuelScreen.cs','pressed.LeftClick &&','DuelControls.Read(picture).LeftClick &&'),
('title behind',D+'Duel/DuelScreen.cs','pressed.Seat is int seat','DuelControls.Read(picture).Seat is int seat'),
('no flash',D+'Interface/FightConsole.cs','if (wasWaiting[slot] && !isWaiting) readyAt[slot] = Time.unscaledTime;',''),
('flash always',D+'Interface/FightConsole.cs','if (wasWaiting[slot] && !isWaiting)','if (!isWaiting)'),
('forgets no press',D+'Interface/FightConsole.cs','pressedAt[i] = castAt[i] =','castAt[i] ='),
('forgets no cast',D+'Interface/FightConsole.cs','pressedAt[i] = castAt[i] =','pressedAt[i] ='),
('forgets no wait',D+'Interface/FightConsole.cs','wasWaiting[i] = false;',''),
('hud forgets no console',D+'Draw/DuelHud.cs','Console.Forget();',''),
('console floor',D+'Draw/HudPen.cs','Scale = FightScaleOf(view);','Scale = ScaleOf(view);'),
('map floor',D+'Draw/Minimap.cs','HudPen.FightScaleOf(view)','HudPen.ScaleOf(view)'),
('long line small',D+'Interface/FightConsole.cs','ShortBelow = 0.66f','ShortBelow = 0f'),
]
for n,f,a,b in B:
    s=open(f,newline='').read()
    if s.count(a)!=1: print('BREAK',n,'NOT APPLIED',s.count(a),flush=True); continue
    open(f,'w',newline='').write(s.replace(a,b))
    p=subprocess.run(['dotnet','test','Tests/Unity/Relay.Game.CloudTests','--filter','ScreenLookTests|ResultScreenTests'],capture_output=True,text=True)
    open(f,'w',newline='').write(s)
    o=p.stdout
    k=[l.strip()[7:80] for l in o.splitlines() if l.startswith('  Failed ')]
    print('BREAK',n,'caught' if k else ('BUILD ERROR' if 'error CS' in o else 'SURVIVED'),k,flush=True)
E
python3 -I /tmp/b.py

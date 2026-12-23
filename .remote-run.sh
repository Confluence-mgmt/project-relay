cat > /tmp/b.py <<'E'
import subprocess,sys
def sh(c):
    p=subprocess.run(c,shell=True,stdin=subprocess.DEVNULL,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True); return p.returncode,p.stdout
G='Game/Assets/Relay/Runtime/'; P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; C='Game/Packages/com.relay.client/Runtime/Client/'; S='Server/Relay.Server/'
U='Tests/Unity/Relay.Game.CloudTests'; SV='Tests/Relay.Server.Tests'; CL='Tests/Relay.Client.Tests'; PR='Tests/Relay.Protocol.Tests'
SF='--filter "FullyQualifiedName~ScoresTests|FullyQualifiedName~BountySecretTests"'
B=[
("cover of the wrong height",G+'Interface/FightConsole.cs',"box.yMax - box.height * button.WaitPart, box.width, box.height * button.WaitPart","box.yMax - box.height * button.WaitPart, box.width, box.height",U,''),
("held looks ready",G+'Interface/FightConsole.cs',"bool isUsable = button.IsReady && !button.IsHeld && !button.IsMissing","bool isUsable = button.IsReady && !button.IsMissing",U,''),
("no line through the letter",G+'Interface/FightConsole.cs',"if (button.IsReady && button.IsHeld && !button.IsMissing) pen.Fill","if (false) pen.Fill",U,''),
("portrait covers the middle",G+'Interface/FightConsole.cs',"Life = 34f","Life = 130f",U,''),
("own return in the middle",G+'Draw/MatchHud.cs',"190f, 116f, 380f, 64f","190f, 216f, 380f, 64f",U,''),
("recall bar in the middle",G+'Draw/MatchHud.cs',"FightConsole.Height + 64f","FightConsole.Height + 104f",U,''),
("two clocks",G+'Draw/DuelHud.cs',"            // One quiet line over the console","            Pen.Write(area, MatchText.Clock(client.State.Newest?.Tick ?? 0), Look.Body, Look.Parchment);\n            // One quiet line over the console",U,''),
("corrections for all",G+'Draw/DuelHud.cs',"if (isTesting && Corrections","if (Corrections",U,''),
("test option not read",G+'Boot/LaunchOptions.cs',"options.IsTesting = Array.IndexOf(arguments, TestArgument) >= 0;","",U,''),
("Unity's letters",G+'Draw/HudPen.cs',"            text.font = Look.FontOf(how.Face);\n            text.alignment = side;","            text.alignment = side;",U,''),
("new effect text on a frame",G+'Duel/OwnPanel.cs',"effects.Add(kept.Of(","effects.Add(new KeptText().Of(",U,''),
("hint does not fade",G+'Draw/DuelHud.cs',"Palette.Faint(Look.Parchment, (HintTicks - client.State.Newest.Tick) / (float)FadeTicks)","Look.Parchment",U,''),
("message louder than health",G+'Draw/DuelHud.cs',"message, Look.Body, Look.Parchment","message, Look.Key, Look.Parchment",U,''),
("news not cut",G+'Draw/MatchHud.cs',"news[i].Of(pen, panel.News[i].Text, Look.Body, NewsWidth)","panel.News[i].Text",U,''),
("window drawn below",G+'Duel/DuelScreen.cs',"            DrawGame();\n            if (!hud.Pen.Prepare(picture)) return;\n            for (int i = 0; i < Windows.Count; i++) Windows[i].Draw(hud.Pen, picture);","            if (!hud.Pen.Prepare(picture)) return;\n            for (int i = 0; i < Windows.Count; i++) Windows[i].Draw(hud.Pen, picture);\n            DrawGame();",U,''),
("window not asked",G+'Duel/DuelScreen.cs',"Windows[i].Filter(ref pressed, picture);",";",U,''),
("a dead one at the wrong place",G+'Interface/ScoreBar.cs',"back = panel.BackIn(id);","back = panel.BackIn((id + 2) % 6 + 1);",U,''),
("taker not named",G+'Match/MatchText.cs',"case MatchEventKind.HeroFell when EntityIds.IsHero(told.OtherId):","case MatchEventKind.HeroFell when told.OtherId < 0:",U,''),
("wrong part of the rank",G+'Match/MatchPanel.cs',"(float)(match.Gold - from) / (NextRankGold - from)","(float)match.Gold / NextRankGold",U,''),
]
import re
part=int(sys.argv[1])
rc,o=sh("dotnet build Relay.slnx"); assert rc==0,o[-3000:]
for i,(n,f,a,b,t,fl) in enumerate(B):
    if i%3!=part: continue
    s=open(f).read()
    if s.count(a)!=1: print("BAD PATCH",n,s.count(a)); continue
    open(f,'w').write(s.replace(a,b))
    rc,o=sh("dotnet test "+t+" "+fl)
    open(f,'w').write(s)
    fails=re.findall(r"^\s+Failed (\S+)",o,re.M)
    print("caught " if fails else ("NO BUILD" if "error CS" in o else "MISSED "),n,"|",", ".join(x.split('.')[-1] for x in fails)[:150]); 
    if not fails: print(o[-700:])
E
for p in 1; do python3 /tmp/b.py $p; done

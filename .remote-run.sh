cat > /tmp/b.py <<'E'
import subprocess,sys
def sh(c):
    p=subprocess.run(c,shell=True,stdin=subprocess.DEVNULL,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True); return p.returncode,p.stdout
G='Game/Assets/Relay/Runtime/'; P='Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/'; C='Game/Packages/com.relay.client/Runtime/Client/'; S='Server/Relay.Server/'
U='Tests/Unity/Relay.Game.CloudTests'; SV='Tests/Relay.Server.Tests'; CL='Tests/Relay.Client.Tests'; PR='Tests/Relay.Protocol.Tests'
SF='--filter "FullyQualifiedName~ScoresTests|FullyQualifiedName~BountySecretTests"'
B=[
("foe last hits told",S+'ScoreSheet.cs',"LineUp.TeamOf(seat) == team ? _lastHits[seat] : (int?)null","_lastHits[seat]",SV,SF),
("both teams told of a change",S+'MatchHost.cs',"if (!now.IsSame(_scoresNow[team])) _scoresNow[team] = now;","if (!_scores.For(Team.Blue).IsSame(_scoresNow[0]) || !_scores.For(Team.Red).IsSame(_scoresNow[1]) || !now.IsSame(_scoresNow[team])) _scoresNow[team] = now;",SV,SF),
("told on every beat",S+'MatchHost.cs',"if (to.ToldScores == now) continue;","",SV,SF),
("late one not told",S+'MatchHost.cs',"if (to.ToldScores == now) continue;","if (to.ToldScores == now || to.ToldScores == null && State == HostState.Playing) { to.ToldScores = now; continue; }",SV,SF),
("final after result",S+'MatchHost.cs',"            if (_hasUnits && TryEncode(_scores.Final(World), out int all)) SendToSeated(ChannelLane.Reliable, all);\n            if (TryEncode(Result, out int length)) SendToSeated(ChannelLane.Reliable, length);","            if (TryEncode(Result, out int length)) SendToSeated(ChannelLane.Reliable, length);\n            if (_hasUnits && TryEncode(_scores.Final(World), out int all)) SendToSeated(ChannelLane.Reliable, all);",SV,SF),
("a duel gets a table",S+'MatchHost.cs',"            if (!_hasUnits) return;\n            foreach (var to in _seats)","            foreach (var to in _seats)",SV,SF),
("helper gets takedown",S+'ScoreSheet.cs',"(paidFor == said.OtherId ? _assists : _takedowns)","(paidFor == said.OtherId ? _takedowns : _takedowns)",SV,SF),
("damage to minions counts",S+'ScoreSheet.cs',"isDamage && world.FindHero(e.SourceId) is HeroState source && world.FindHero(e.TargetId) is HeroState target && source.Team != target.Team) _damage[source.Seat]","isDamage && world.FindHero(e.SourceId) is HeroState source) _damage[source.Seat]",SV,SF),
("passive gold left out",S+'ScoreSheet.cs',"                _gold[SeatOf(said.UnitId)] += said.Amount;\n                if (!EntityIds.IsHero(said.OtherId)) continue;","                if (!EntityIds.IsHero(said.OtherId)) continue;\n                _gold[SeatOf(said.UnitId)] += said.Amount;",SV,SF),
("final numbers may come early",P+'ScoresMessage.cs',"seat.Final.HasValue != IsFinal || IsFinal && !seat.LastHits.HasValue","IsFinal && !seat.LastHits.HasValue",PR,''),
("limits not checked",P+'ScoresMessage.cs',"number >= 0 && number <= ushort.MaxValue","number >= 0",PR,''),
("offset not cut",C+'OwnHero.cs',"if (squared <= (long)HopMm * HopMm) return sum;","if (squared >= 0) return sum;",CL,'--filter "FullyQualifiedName~PredictionTests"'),
("finished slides stay",C+'OwnHero.cs',"            DropFinishedSlides();\n","",CL,'--filter "FullyQualifiedName~PredictionTests"'),
("aims from guess after fault",C+'OwnHero.cs',"internal Vec2 TruePlace => _isPaused ? Told.Position : Exact();","internal Vec2 TruePlace => Exact();",CL,'--filter "FullyQualifiedName~PredictionTests"'),
("aims from the picture",C+'MatchClient.cs',"Own.TruePlace","Own.Position",U,''),
("Tab table stays",G+'Duel/DuelScreen.cs',"(DuelControls.IsTableHeld() || state.Newest.Tick == 0)","(DuelControls.IsTableHeld() || state.Newest.Tick >= 0)",U,''),
("not at the start",G+'Duel/DuelScreen.cs',"(DuelControls.IsTableHeld() || state.Newest.Tick == 0)","DuelControls.IsTableHeld()",U,''),
("new text on every frame",G+'Interface/ScoreTable.cs','kept.Of(number ?? -1, n => n < 0 ? "–"','new KeptText().Of(number ?? -1, n => n < 0 ? "–"',U,''),
("rows swapped",G+'Interface/ScoreTable.cs',"ScoreLine line = panel.Scores.Of(seat);","ScoreLine line = panel.Scores.Of((seat + 3) % 6);",U,''),
("loser sees victory",G+'Duel/DuelText.cs','MatchOutcome.BlueWins => own == Team.Blue ? "VICTORY" : "DEFEAT"','MatchOutcome.BlueWins => "VICTORY"',U,''),
("unknown is nought",G+'Interface/ScoreTable.cs','kept.Of(number ?? -1,','kept.Of(number ?? 0,',U,''),
("old numbers kept",G+'Match/MatchScores.cs',"System.Array.Clear(lines, 0, lines.Length);","",U,''),
("button dead",G+'Duel/DuelScreen.cs',"MatchScreens.IsOnButton(picture","!MatchScreens.IsOnButton(picture",U,''),
("click plays again in the match",G+'Interface/MatchScreens.cs',"Mathf.Min(HudPen.ScaleOf(view), area.width / FitWidth)","HudPen.ScaleOf(view)",U,''),
("connection left open",G+'Duel/DuelScreen.cs',"            Session?.Dispose();\n            match?.Destroy();","            match?.Destroy();",U,''),
("news under the table",G+'Match/MatchView.cs',"session.Who, !hasTable)","session.Who, true)",U,''),
("too wide",G+'Interface/ScoreTable.cs',"Row = 88f, Portrait = 64f, NameWidth = 176f","Row = 88f, Portrait = 64f, NameWidth = 176f + 0f * 1f",U,''),
]
B=B[:-1]+[("out of the window",G+'Interface/MatchScreens.cs',"float before = pen.Fit(FitWidth, area)","float before = pen.Fit(FitWidth * 0.8f, new Rect(area.x, area.y, area.width * 1.2f, area.height))",U,'')]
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
for p in 0; do python3 /tmp/b.py $p; done

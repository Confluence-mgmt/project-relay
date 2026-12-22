#!/usr/bin/env bash
if command -v pwsh >/dev/null; then pwsh -NoProfile -Command '
foreach ($f in "play-duel.ps1","unity-setup.ps1") { $e=$null; $t=$null; [void][Management.Automation.Language.Parser]::ParseFile((Resolve-Path "scripts/$f"),[ref]$t,[ref]$e); "PARSE $f errors: $($e.Count) $e" }
$code=[regex]::Match([IO.File]::ReadAllText("scripts/play-duel.ps1"),"(?s)@.\r?\n(using System;.*?)\r?\n.@").Groups[1].Value; Add-Type -TypeDefinition $code; "JOB CODE compiles: $([RelayGroup].FullName)"
$x=[RelayGroup].GetNestedType("Extended","NonPublic"); "SIZE of limits: $([Runtime.InteropServices.Marshal]::SizeOf([type]$x))"
if ("12|638000000000000000|dotnet" -notmatch "^(\d{1,9})\|(\d{1,18})\|(.+)$") {"no"}; $n,$t,$m=[int]$Matches[1],[long]$Matches[2],$Matches[3]; "LINE $n $($n.GetType().Name) $t $($t.GetType().Name) $m"
'; else echo "no pwsh"; fi
mkdir -p /tmp/rev049x; cat > /tmp/rev049x/breaks.py <<'PYEND'
import subprocess,re,os,sys
R=os.getcwd()+'/';D='Game/Assets/Relay/Runtime/'
P='scripts/play-duel.ps1'
M=[
("1 cooldown ready by local clock",D+'Duel/OwnPanel.cs','bool isReady = tick >= until;','bool isReady = Math.Max(now, tick) >= until;'),
("2 pale arc also on cooldown",D+'Duel/DuelScreen.cs',' && Session.Own.Buttons[(int)AbilitySlot.W].IsReady',''),
("3 own death from old snapshot",D+'Duel/DrawnHeroes.cs','bool isAlive = Interpolation.TryFind(client.State.Newest, behind.EntityId, out var newest) && newest.Hp > 0;','bool isAlive = behind.IsAlive;'),
("4 rules always practice",D+'Duel/DuelRules.cs','isPractice ? JinwooKit.Practice : JinwooKit.Hero','JinwooKit.Practice'),
("5 rules without map",D+'Duel/DuelRules.cs','MatchMaps.Crossroads.Map','null'),
("6 screen ignores kit option",D+'Duel/DuelScreen.cs','DuelRules.Of(options.IsPractice)','DuelRules.Of(false)'),
("7 waiting skill survives play again",D+'Duel/DuelSession.cs','Waiting = new WaitingSkill();','Waiting ??= new WaitingSkill();'),
("8 hidden hero keeps cast",D+'Duel/CastBook.cs','casts.RemoveAll(c => newest.Tick > c.StartTick && !IsIn(newest, c.SourceId));',''),
("9 hidden hero keeps windup",D+'Duel/CastBook.cs','windups.RemoveAll(w => newest.Tick > w.StartTick && !IsIn(newest, w.SourceId));',''),
("10 own dash drawn by old clock",D+'Draw/DuelPainter.cs','cast.IsOwn ? time : clock.Shown','clock.Shown'),
("11 same-cast window 0",D+'Duel/CastBook.cs','SameTicks = 8','SameTicks = 0'),
("12 second Phantom Step taken for the first",D+'Duel/CastBook.cs','SameTicks = 8','SameTicks = 30'),
("13 refused cast stays",D+'Duel/CastBook.cs','DropUnfinishedCast(ownNow);',''),
("14 NEXT shown for running skill",D+'Duel/DuelSession.cs','Client.Own?.Cast?.Slot == Waiting.Slot ? null : Waiting.Slot','Waiting.Slot'),
("15 aim from server place",D+'Duel/DuelInput.cs','client.Own?.Position ?? me.Position','me.Position'),
("16 cancelled own windup punches",D+'Duel/CastBook.cs','if (ownNow >= ownWindup.Value.ReleaseTick - 1) lastPunch','if (true) lastPunch'),
("17 HUD not cleared for new match",D+'Duel/DuelScreen.cs','            hud.Forget();\n',''),
("18 LocalNet without RELAY_DEV",'Game/Assets/Relay/LocalNet/Relay.Game.LocalNet.asmdef','"RELAY_DEV"',''),
("19 asmdef loses Unity.InputSystem",'Game/Assets/Relay/Runtime/Relay.Game.asmdef','"Relay.Sim",\n        "Unity.InputSystem"','"Relay.Sim"'),
("20 Editor script broken",'Game/Assets/Relay/Editor/RelaySetup.cs','AddComponent<RelayCamera>()','AddComponent<RelayCameraGone>()'),
("21 net10-only API in an edit test",'Game/Assets/Relay/Tests/EditMode/SessionTests.cs','const int me = 4, foe = 1;','const int me = 4, foe = 1; ArgumentNullException.ThrowIfNull(session); _ = servers.MaxBy(s => 1);'),
("22 broken code under UNITY_STANDALONE_WIN",D+'Boot/WindowPlace.cs','using UnityEngine;\n','using UnityEngine;\n#if UNITY_STANDALONE_WIN\nusing Not.There;\n#endif\n'),
("23 start script kills by number only",P,"$process.ProcessName -eq $name -and [Math]::Abs($process.StartTime.ToUniversalTime().Ticks - $time) -lt 10000000","$true"),
("24 start script without kill-on-close",P,'0x2000 | 0x0800','0x0800'),
("25 start script syntax error",P,'function Test-PortTaken {','function Test-PortTaken {{'),
("26 stun not shown as holding",D+'Duel/OwnPanel.cs','!isAlive || isStunned ||','!isAlive ||'),
("27 own blow swung twice",D+'Duel/CastBook.cs','if (IsFollowed(e) && Kit.Ability((AbilitySlot)e.Amount).Strikes.HasValue) return;',''),
("28 snapshot property renamed in Protocol only",'Game/Packages/com.relay.protocol/Runtime/Protocol/Messages/OwnSnapshot.cs','DamageBuff? DamageBuff','DamageBuff? Bonus'),
]
sel=sys.argv[1:]
env=dict(os.environ)
def run(p):
  r=subprocess.run(['dotnet','test',p,'--nologo'],cwd=R,env=env,capture_output=True,text=True,timeout=400)
  return r.returncode,r.stdout+r.stderr
c,o=run('Tests/Unity/Relay.Game.EditModeTests'); print('baseline',c,re.findall(r'Passed: +\d+',o),flush=True)
for n,f,a,b in M:
  if sel and n.split()[0] not in sel: continue
  s=open(R+f).read()
  if a not in s: print(n,'NOT APPLIED',flush=True);continue
  open(R+f,'w').write(s.replace(a,b))
  try:
    fails=[]
    for p in ['Tests/Unity/Relay.Game.EditModeTests']+(['Tests/Relay.Architecture.Tests'] if 'asmdef' in f or 'Editor/' in f else []):
      c,o=run(p)
      if c: fails+=sorted(set(re.findall(r'^\s+Failed (\S+)',o,re.M)+re.findall(r'error (\w+: .{0,70})',o)))[:5] or [o[-300:]]
    print(n,'caught '+str(fails) if fails else 'SURVIVED',flush=True)
  finally: open(R+f,'w').write(s)
PYEND
python3 /tmp/rev049x/breaks.py

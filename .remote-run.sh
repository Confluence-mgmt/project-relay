mkdir -p /tmp/rev049x; cat > /tmp/rev049x/b.py <<'PYEND'
import subprocess,re,os,sys
R=os.getcwd()+'/';D='Game/Assets/Relay/Runtime/'
P='scripts/play-duel.ps1'
M=[
("2 pale arc also on cooldown",D+'Duel/DuelScreen.cs',' && Session.Own.Buttons[(int)AbilitySlot.W].IsReady',''),
("6 screen ignores kit option",D+'Duel/DuelScreen.cs','DuelRules.Of(options.IsPractice)','DuelRules.Of(false)'),
("9 hidden hero keeps windup",D+'Duel/CastBook.cs','windups.RemoveAll(w => newest.Tick > w.StartTick && !IsIn(newest, w.SourceId));',''),
("10 own dash drawn by old clock",D+'Draw/DuelPainter.cs','cast.IsOwn ? time : shown','shown'),
("12 second Phantom Step taken for the first",D+'Duel/CastBook.cs','SameTicks = 8','SameTicks = 30'),
("14 NEXT shown for running skill",D+'Duel/DuelSession.cs','Client.Own?.Cast?.Slot == Waiting.Slot ? null : Waiting.Slot','Waiting.Slot'),
("15 aim from server place",D+'Duel/DuelInput.cs','client.Own?.Position ?? me.Position','me.Position'),
("18 LocalNet without RELAY_DEV",'Game/Assets/Relay/LocalNet/Relay.Game.LocalNet.asmdef','"RELAY_DEV"',''),
("19 asmdef loses Unity.InputSystem",'Game/Assets/Relay/Runtime/Relay.Game.asmdef','"Relay.Sim",\n        "Unity.InputSystem"','"Relay.Sim"'),
("20 Editor script broken",'Game/Assets/Relay/Editor/RelaySetup.cs','AddComponent<RelayCamera>()','AddComponent<RelayCameraGone>()'),
("22 broken code under UNITY_STANDALONE_WIN",D+'Boot/WindowPlace.cs','using UnityEngine;\n','using UnityEngine;\n#if UNITY_STANDALONE_WIN\nusing Not.There;\n#endif\n'),
("24 start script without kill-on-close",P,'0x2000 | 0x0800','0x0800'),
("25 start script syntax error",P,'function Test-PortTaken {','function Test-PortTaken {{'),
("16 cancelled own windup punches",D+'Duel/CastBook.cs','if (ownNow >= ownWindup.Value.ReleaseTick - 1) lastPunch','if (ownNow >= -1) lastPunch'),
("21 net10-only API in an edit test",'Game/Assets/Relay/Tests/EditMode/SessionTests.cs','const int me = 4, foe = 1;','const int me = 4, foe = 1; System.ArgumentNullException.ThrowIfNull(session);'),
("23 start script kills by number only",P,"$process.ProcessName -eq $name -and [Math]::Abs($process.StartTime.ToUniversalTime().Ticks - $time) -lt 10000000","$true"),
("29 own picture stops with the clock",D+'Duel/CastBook.cs','ownNow = ownClock.Now;','ownNow = own.Tick;'),
("30 screen draws by the server clock",D+'Duel/DuelScreen.cs','Session.Casts.Update(newest, Session.Picture.Now);','Session.Casts.Update(newest, Session.Clock.Now);'),
("31 picture clock never returns",D+'Duel/PictureClock.cs','tick != source ? tick :','tick != source && Now == 0 ? tick :'),
("32 NEXT for anything",D+'Duel/WaitingSkill.cs','IsKept(slot, newest, own) ? slot','true ? slot'),
("33 guessed cast ignored for NEXT",D+'Duel/WaitingSkill.cs','if (own?.Cast is OwnCast guessed) free = Math.Max(free, EndOf(guessed.Slot, guessed.StartTick));',''),
("34 stun it was pressed in takes it away",D+'Duel/WaitingSkill.cs','Math.Max(newest.Tick, stunnedUntil)','newest.Tick'),
("35 DevNet without RELAY_DEV",'Game/Packages/com.relay.devnet/Runtime/DevNet/Relay.DevNet.asmdef','"RELAY_DEV"',''),
("36 picture survives play again",D+'Duel/DuelSession.cs','Picture = new PictureClock();','Picture ??= new PictureClock();'),
("37 PowerShell 7 syntax",P,"$botProcess = $null","$botProcess = $null ?? $null"),
]
sel=sys.argv[1:]
env=dict(os.environ)
def run(p):
  r=subprocess.run(['dotnet','build' if p.endswith('EditModeTests') else 'test',p,'--nologo'],cwd=R,env=env,capture_output=True,text=True,timeout=400)
  return r.returncode,r.stdout+r.stderr
c,o=run('Tests/Unity/Relay.Game.CloudTests'); print('baseline',c,re.findall(r'Passed: +\d+',o),flush=True)
for n,f,a,b in M:
  if sel and n.split()[0] not in sel: continue
  s=open(R+f).read()
  if a not in s: print(n,'NOT APPLIED',flush=True);continue
  open(R+f,'w').write(s.replace(a,b))
  try:
    fails=[]
    for p in ['Tests/Unity/Relay.Game.EditModeTests','Tests/Unity/Relay.Game.CloudTests']+(['Tests/Relay.Architecture.Tests'] if 'asmdef' in f or 'Editor/' in f else []):
      c,o=run(p)
      if c: fails+=sorted(set(re.findall(r'^\s+Failed (\S+)',o,re.M)+re.findall(r'error (\w+: .{0,70})',o)))[:5] or [o[-300:]]
    print(n,'caught '+str(fails) if fails else 'SURVIVED',flush=True)
  finally: open(R+f,'w').write(s)

PYEND
python3 /tmp/rev049x/b.py

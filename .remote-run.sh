rm -f Tests/Relay.Sim.Tests/Bots/RevTests.cs Tests/Relay.Sim.Tests/Bots/React.cs Tests/Relay.Tools.Tests/Match/RevPeople.cs
cat > /tmp/mut124.py <<'P'
import subprocess,re
W='Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/'
S=W+'BotSmith.cs';R=W+'BotReflex.cs';P=W+'BotPlayer.cs';H='Server/Relay.Server/MatchHost.cs';T=W+'TeamView.cs';M=W+'MatchBots.cs'
sim='Relay.Sim.Tests'; tl='Relay.Tools.Tests'
muts=[
('none sim',S,None,None,sim),
('none tools',H,None,None,tl),
('three go',S,'Party = 2,','Party = 3,',sim),
('no health gate far',S,'ReadyPercent = 50','ReadyPercent = 0',sim),
('no health gate there',S,'StayPercent = 35','StayPercent = 0',sim),
('no count of strikes',S,'if (!smith.IsKneeling && BotSmith.StrikesLeft(Math.Max(arrives, tick)) < SmithState.Seals - smith.BrokenSeals) return Wants.None;','',sim),
('no last moment for the claim',S,'if (BotSmith.AgeAt(tick) + scene.WalkTicks(SmithState.Place) + SmithClock.ClaimTicks >= SmithClock.StayTicks) return Wants.None;','',sim),
('no risk',S,'&& !IsWorthTheRisk(scene)) return','&& false) return',sim),
('missing foes ignored',S,'there * 2 + unknown <=','there * 2 <=',sim),
('odds ignored',S,'if (there > 0 && scene.Odds(SmithState.Place) < BadOdds) return false;','',sim),
('own claim no desire',S,'if (smith.ClaimOf(scene.Me.Id).HasValue) return Wants.Claim;','',sim),
('claimant not first',S,'if (smith.ClaimOf(foe.Id).HasValue) return Fight(scene, foe);',';',sim),
('claims under fire',S,'if (Disturbs(scene) is SeenHero rival)','if (false && Disturbs(scene) is SeenHero rival)',sim),
('claims without friend check',S,'if (smith.ClaimOf(friend.Id).HasValue) return BotWish.Walk(new','if (false) return BotWish.Walk(new',sim),
('no ping',S,'return BotWish.Ping(TeamPlan.Lane(scene.View));','return default;',sim),
('late by guard',R,'leaves - SmithClock.LockTicks + error : lands','leaves + 20 + error : lands',sim),
('step not held',R,'(_stepsFrom, _stepsUntil) = (_tick, lands);','',sim),
('all block',R,'|| !IsNearestToSmith(scene, distance)) return;',') return;',sim),
('return not at foe',R,'if (scene.NearestFoe(SmithWaves.Return.RangeMm) is SeenHero foe) aim','if (scene.NearestFoe(0) is SeenHero foe) aim',sim),
('sees through fog',T,'!isOwn && !Sees(world.UnitAt(hero.Seat))','false',sim),
('no wall step',P,'view.Tick - _heldSince >= HeldTicks','false',sim),
('wall one side',P,'if (_steppedFrom == me.Place) _side = -_side;','',sim),
('no smith mode',P,'new SmithMode(), ','',sim),
('others see bot claim let go',H,': BotSeats[seat]) continue;',': false) continue;',tl),
('bot claim is his',H,' && claim.StartTick >= held.SeatedTick','',tl),
('no first sequence',H,'if (held != null) held.FirstSequence++;','',tl),
('wall alongside not kept',P,'if (!isHeld && view.Tick < _alongUntil && wish.Kind == BotWishKind.Walk) return null;','',sim),
]
def run(p):
  f='FullyQualifiedName~Sim.Tests.Bots&FullyQualifiedName!~BotLevelTests' if p==sim else 'FullyQualifiedName~LostClaimTests'
  o=subprocess.run(['dotnet','test','Tests/'+p,'-p:Optimize=true','--filter',f],capture_output=True,text=True).stdout
  e=re.findall(r'error CS\S+.*?\[',o)
  return ('BUILD '+e[0]) if e else sorted(set(re.findall(r'Failed (?:Relay\S+\.)?(\w+)[ (]',o))) or [l for l in o.splitlines() if 'Passed!' in l]
for n,f,a,b,p in muts:
  s=open(f).read()
  if a: assert s.count(a)>=1,(n); open(f,'w').write(s.replace(a,b,1))
  print(n,'->',run(p),flush=True)
  open(f,'w').write(s)
P
python3 /tmp/mut124.py

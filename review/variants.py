import re,sys
p='Tests/Relay.Client.Tests/UnitPredictionTests.cs'
cur=open(p).read(); first=open('review/first.cs.txt').read()
def fighter(s): return s[s.index('        private sealed class Fighter'):]
v=sys.argv[1]
if v=='first': cur=cur.replace(fighter(cur),fighter(first))
if v=='wide': # every enemy minion anywhere, otherwise the final player
    n=cur.replace(' && Math.Abs(unit.Position.Y - OnRoad.Y) < 5_000 && Math.Abs(unit.Position.X) < 34_000','') ; assert n!=cur; cur=n
if v=='wild': # presses at any moment, also in the windup, far steps, changes targets
    a=cur.index('                bool isThere = view.Match!.Find(_target)'); b=cur.index('                if (isThere) return;')
    cur=cur[:a]+'''                bool isThere = false; _ = shown;
                _next = view.Tick + 2 + _random.Next(10);
                if (_random.Next(3) == 0) { _match.Client.Move(me + new Vec2(_random.Next(8_001) - 4_000, _random.Next(8_001) - 4_000)); return; }
                if (_random.Next(3) == 0) return;
'''+cur[b+len('                if (isThere) return;\n'):]
    n=cur.replace('_target = near[0].Id','_target = near[_random.Next(Math.Min(near.Count, 4))].Id'); assert n!=cur; cur=n
if len(sys.argv)>2: # say what stood behind every snap
    n=cur.replace('                snaps += match.Own.Snaps;','                snaps += match.Own.Snaps; foreach (var l in why) _output.WriteLine(l);')
    n=n.replace('                var fighter = new Fighter(match, fight, seed);','''                var fighter = new Fighter(match, fight, seed);
                var why = new List<string>(); SnapshotMessage? now = null; string small = "";
                match.Own.Corrected += c => { if (c.IsSnap) { var n = match.Newest; var b = now; why.Add($"SNAP {fight} {roundTripMs} seed {seed} {c.Tick}:{c.SizeMm} gap {n.Tick - (b?.Tick ?? 0)} | before order {b?.Own!.Order} {b?.Own!.OrderTargetId} goal {b?.Own!.MoveGoal} hp {b?.Match!.Find(b.Own!.OrderTargetId)?.Hp} seq {b?.LastSequence} at {b?.Find(1)?.Position} | now {n.Own!.Order} {n.Own.OrderTargetId} goal {n.Own.MoveGoal} hp {n.Match!.Find(n.Own.OrderTargetId)?.Hp} oldtarget hp {n.Match.Find(b?.Own!.OrderTargetId ?? 0)?.Hp} seq {n.LastSequence} at {n.Find(1)?.Position} | small before {small}"); } };''',1)
    n=n.replace('                    fighter.Think();\n','                    fighter.Think(); if (now != match.Newest) now = match.Newest; if (match.Client.State.Newest != null) small = $"{match.Small.Heroes[0].Order} {match.Small.Heroes[0].OrderTargetId} goal {match.Small.Heroes[0].MoveGoal} at {match.Small.Heroes[0].Position} tick {match.Small.Tick}";\n',1)
    assert n!=cur; cur=n
open(p,'w').write('#nullable disable\n#pragma warning disable\n'+cur)

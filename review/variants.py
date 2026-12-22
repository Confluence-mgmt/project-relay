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
    cur=cur[:a]+'''                bool isThere = false;
                _next = view.Tick + 2 + _random.Next(10);
                if (_random.Next(3) == 0) { _match.Client.Move(me + new Vec2(_random.Next(8_001) - 4_000, _random.Next(8_001) - 4_000)); return; }
                if (_random.Next(3) == 0) return;
'''+cur[b:]
    n=cur.replace('_target = near[0].Id','_target = near[_random.Next(System.Math.Min(near.Count, 4))].Id'); assert n!=cur; cur=n
open(p,'w').write(cur)

export DOTNET_NOLOGO=1
dotnet test Tests/Relay.Tools.Tests --filter FullyQualifiedName~ProbeTests 2>&1 | grep -E "error|Passed|Failed|xception" | sort -u | head
grep -v ': $' /tmp/probe-out.txt; rm Tests/Relay.Tools.Tests/Matrix/ProbeTests.cs
M=Tools/Relay.Tools/Matrix
cp -r $M /tmp/m
t(){ sed -i -E "$3" $M/$2; if cmp -s $M/$2 /tmp/m/$2; then echo "NOTAPPLIED $1"; return; fi
 o=$(dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~MatrixTests&FullyQualifiedName!~Ready_for_six&FullyQualifiedName!~Nothing_changed" 2>&1); echo "### $1: $(echo "$o" | grep -E '^(Passed|Failed)!|error CS'|head -1|cut -c1-110)"; cp /tmp/m/$2 $M/$2; }
t baseline Pairs.cs '$ a // x'
t "no cap" Causes.cs 's/return swing <= Math/return swing <= 99999 + Math/'
t "one death is together" Causes.cs 's/here.DeathOf\(0\) == here.DeathOf\(1\) \&\& //'
t "short stun 7" Flags.cs 's/< 2 \* FeltTicks/< FeltTicks + 1/'
t "less: StunLeadsNowhere" Flags.cs 's/ or FlagKind.StunLeadsNowhere;/;/'
t "less: Warning" Flags.cs 's/kind is FlagKind.HitWithoutWarning or /kind is /'
t "guard blame" Flags.cs 's/m.Tick, worst, blocker\)/m.Tick, worst, m.By)/'
t "stun length ignored" Causes.cs 's/stuns.SequenceEqual\(back\) \&\& //'
t "damage ignored" Causes.cs 's/ \&\& Math.Abs\(here.Damage\(0\) - here.Damage\(1\)\) < Flags.SwingHp//'
t "nudge ignored" Causes.cs 's/Flags.Result\(replay\(s\)\) != Flags.Result\(here\)/replay(s) != null/'
t "nudge 200" Causes.cs 's/NudgeMm = 50/NudgeMm = 200/'

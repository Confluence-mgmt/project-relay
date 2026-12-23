export DOTNET_NOLOGO=1
M=Tools/Relay.Tools/Matrix
dotnet run -c Release --project Tools/Relay.Tools -- matrix rehearse 2>&1 | cut -c1-260
git config user.email a@b.c; git config user.name x; git add -A; git commit -qm base
t(){ sed -i -E "$3" $M/$2; if git diff --quiet; then echo "NOT APPLIED | $1"; return; fi
 o=$(dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~MatrixTests&FullyQualifiedName!~Ready_for_six&FullyQualifiedName!~Nothing_changed" 2>&1); echo "### $1: $(echo "$o" | grep -E '^(Passed|Failed)!|error CS' | head -1 | cut -c1-90) $(echo "$o" | grep -E '\[FAIL\]' | grep -oE 'MatrixTests\.[A-Za-z_]+' | sort -u | tr '\n' ' ')"; git checkout -q .; }
t baseline Pairs.cs '$ a // x'
t "no cap" Causes.cs 's/return swing <= Math.Max\(All\(here, 0\), All\(here, 1\)\) \&\& /return /'
t "cap of the first one only" Causes.cs 's/Math.Max\(All\(here, 0\), All\(here, 1\)\)/All(here, 1)/'
t "any death of the first" Causes.cs 's/here.DeathOf\(0\) == here.DeathOf\(1\) \&\& //'
t "both dead, any tick" Causes.cs 's/here.DeathOf\(0\) == here.DeathOf\(1\) \&\&/here.DeathOf(1) < Exchange.Never \&\&/'
t "short stun 7" Flags.cs 's/< 2 \* FeltTicks/< FeltTicks + 1/'
t "less: not StunLeadsNowhere" Flags.cs 's/ or FlagKind.StunLeadsNowhere;/;/'
t "less: not HitWithoutWarning" Flags.cs 's/kind is FlagKind.HitWithoutWarning or /kind is /'
t "block: attacker" Flags.cs 's/BlockCostsMore, blocker, m.Tick, worst, blocker/BlockCostsMore, blocker, m.Tick, worst, m.By/'
t "stun length ignored" Causes.cs 's/stuns.SequenceEqual\(back\) \&\& //'
t "trade damage ignored" Causes.cs 's/ \&\& Math.Abs\(here.Damage\(0\) - here.Damage\(1\)\) < Flags.SwingHp//'
t "no nudge" Causes.cs 's/ \&\& Nudged\(here.Scene\).Any\(.*\) \? Edge/ ? Edge/'
t "nudge 200" Causes.cs 's/NudgeMm = 50/NudgeMm = 200/'
t "nudge 5 degrees" Causes.cs 's/NudgeDegrees = 2/NudgeDegrees = 5/'
t "no aim nudge of the second" Causes.cs 's/if \(s.OtherAimOff != 0\) yield/if (false) yield/'
t "replay without the planted rule" Pairs.cs 's/\(s, offset\) => Meet\(offset, swapped: false, s\)/(s, offset) => Exchange.Play(pair.A, pair.PressA, pair.B, pair.PressB, scene, offset)/'
t "never strikes has the old cause" Flags.cs 's/ never strikes"/"/'

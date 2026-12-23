export DOTNET_NOLOGO=1
M=Tools/Relay.Tools/Matrix
git config user.email a@b.c; git config user.name x; git add -A; git commit -qm base --allow-empty
t(){ sed -i -E "$3" $M/$2; if git diff --quiet; then echo "NOT APPLIED | $1"; return; fi
 o=$(dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~MatrixTests&FullyQualifiedName!~Ready_for_six&FullyQualifiedName!~Nothing_changed" 2>&1); echo "### $1: $(echo "$o" | grep -E '^(Passed|Failed)!|error CS' | head -1 | cut -c1-90) $(echo "$o" | grep -E '\[FAIL\]' | grep -oE 'MatrixTests\.[A-Za-z_]+' | sort -u | tr '\n' ' ')"; git checkout -q .; }
t "no cap" Causes.cs 's/swing <= Math.Max/swing <= 99999 + Math.Max/'
t "no aim nudge of the second" Causes.cs 's/if \(s.OtherAimOff != 0\) yield/if (s.OtherAimOff > 900) yield/'

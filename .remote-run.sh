S=Game/Packages/com.relay.core/Runtime/Sim; git config user.email a@b; git config user.name x; git add -A; git commit -qm x
m() { echo "== $1"; sed -i -E "$3" $2; git diff --quiet && echo "NOT APPLIED"; dotnet run -c Release --project Tools/Relay.Tools -- matrix check 2>&1 | grep -E "error|^matrix"; git checkout -q .; }
echo == none; dotnet run -c Release --project Tools/Relay.Tools -- matrix check | tail -1
m "guard 59" $S/Heroes/Jinwoo/JinwooKit.cs 's/windowTicks: 6, halfAngleDegrees: 60/windowTicks: 6, halfAngleDegrees: 59/'
m "guard blocks from behind" $S/Combat/CombatStage.cs 's/if \(!Angles.WithinHalfAngle\(open.Facing.*$//'
m "guard edge is out" $S/Math/Angles.cs 's/EdgeMm = 1;/EdgeMm = -30;/'
m "no execute" $S/Combat/CombatStage.cs 's/hit.ExecuteBelowBp\)/0)/'
m "execute edge" $S/Heroes/Jinwoo/JinwooKit.cs 's/executeBelowBp: 1_500/executeBelowBp: 1_501/'
m "brace walks faster" $S/Heroes/Braum/BraumKit.cs 's/walkingBp: 5_000/walkingBp: 5_100/'
m "Q 39" $S/Heroes/Jinwoo/JinwooKit.cs 's/halfAngleDegrees: 40, campBp/halfAngleDegrees: 39, campBp/'
m "bonus shorter" $S/Heroes/Jinwoo/JinwooKit.cs 's/buffTicks: 210/buffTicks: 209/'
m "bonus smaller" $S/Heroes/Jinwoo/JinwooKit.cs 's/bonusBpPerStep: 1_000/bonusBpPerStep: 900/'

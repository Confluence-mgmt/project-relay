export DOTNET_NOLOGO=1; P=Tests/Relay.Client.Tests; C=Game/Packages/com.relay.client/Runtime/Client
T() { dotnet test $P --logger "console;verbosity=detailed" --filter "$1" 2>&1 | grep -vE "^\[xUnit" | grep -E "error CS|corrections [0-9]+ in|SNAP|^ *(Failed|Passed:|Failed:)|Assert\.|Expected|Actual" | sort -u | cut -c1-900; }
U=$P/UnitPredictionTests.cs; cp $U /tmp/U.cs; cp $P/UnitMatch.cs /tmp/M.cs
r() { cp /tmp/U.cs $U; }
r; python3 review/variants.py wide why; echo "== wide"; T "FullyQualifiedName~No_stutter&DisplayName~minions"
r; python3 review/variants.py wild why; echo "== wild"; T "FullyQualifiedName~No_stutter"
r; python3 review/variants.py wild; sed -i 's/                    fighter.Think();/                    fighter.Think(); AssertAsTold(match);/' $U
sed -i 's/jitterMs: 5, lossPerThousand: 20)/jitterMs: 40, lossPerThousand: 60, reorderPerThousand: 100, reorderHoldMs: 90)/' $P/UnitMatch.cs; echo "== wild, awful line, told on every frame"; T "FullyQualifiedName~No_stutter|FullyQualifiedName~The_units_stand"
cp /tmp/M.cs $P/UnitMatch.cs
sed -i 's/Repeat(JinwooKit.Practice, /Repeat(new HeroDef(980, 5_400, 500, new BasicAttackDef(76, 7_000, 26, 6, 22_000)), /' $P/UnitMatch.cs
r; python3 review/variants.py final why; echo "== ranged hero, final player"; T "FullyQualifiedName~No_stutter"
r; python3 review/variants.py wild; sed -i 's/                    fighter.Think();/                    fighter.Think(); AssertAsTold(match);/' $U; echo "== ranged hero, wild, told on every frame"; T "FullyQualifiedName~No_stutter"
exit 0

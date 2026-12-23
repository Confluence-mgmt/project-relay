set +e
B="dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll"
dotnet build Tools/Relay.Tools -c Release 2>&1 | grep -E " error "
echo "== plain"; $B matrix check | tail -8
python3 - <<'P'
p='Tools/Relay.Tools/Matrix/Roster.cs'; s=open(p).read()
s=s.replace('''            new MatrixHero("jinwoo", JinwooKit.Practice),
            new MatrixHero("braum", BraumKit.Practice),
            new MatrixHero("kite", KiteKit.Practice),
''',''.join('            new MatrixHero("%s", SpecKits.Of(%s.Practice, new HeroSpec(SpecId.%s, UpgradeId.%s))),\n'%(n,k,sp,u) for n,k,sp,u in V))if False else s
open(p,'w').write(s)
P
for v in "IronBody Mountain Warrior Shieldsplitter Hunter TwinArrow" "KillingBlow NoEscape Vanguard WarCry Longbow Nail"; do set -- $v
git checkout -q Tools/Relay.Tools/Matrix/Roster.cs docs 2>/dev/null
sed -i "s/JinwooKit.Practice)/SpecKits.Of(JinwooKit.Practice, new HeroSpec(SpecId.$1, UpgradeId.$2)))/;s/BraumKit.Practice)/SpecKits.Of(BraumKit.Practice, new HeroSpec(SpecId.$3, UpgradeId.$4)))/;s/KiteKit.Practice)/SpecKits.Of(KiteKit.Practice, new HeroSpec(SpecId.$5, UpgradeId.$6)))/" Tools/Relay.Tools/Matrix/Roster.cs
dotnet build Tools/Relay.Tools -c Release 2>&1 | grep -E " error "
echo "== $v"; $B matrix check | tail -45; done

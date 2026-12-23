python3 - <<'X'
p='Tests/Relay.Sim.Tests/Specs/'
s=open(p+'OneButtonTests.cs').read()
s=s.replace('public class OneButtonTests','public class ReviewPairTests')
def r(a,b):
    global s
    assert s.count(a)==1,(a,s.count(a)); s=s.replace(a,b)
r('int blockBonusBp)\n','int blockBonusBp, SpecId foeSpec = SpecId.None, int rule = 0)\n')
r('theirs = new(foe, foeLevel, Array.Empty<StatStack>());','theirs = Bare(foe, foeLevel, foeSpec);')
r('int all = 0;','int all = 0, waiting = 0; bool pair = bag.Has(ItemId.Counterweight) && bag.Has(ItemId.AmbushersKnife); int ans = theirs[StatKind.Health] * 8 / 100;')
r('all += StatFormulas.Damage(amount + more.MoreDamage','int extra = more.MoreDamage; if (rule >= 3) { if (rule == 4 && pair && i == 0) extra = Math.Max(ans, extra - ans); if (rule == 5 && i == 0 && bag.Has(ItemId.Counterweight)) extra -= ans; } else if (pair && i == 0 && rule > 0) { int amb = extra - ans; extra = Math.Max(ans, amb); if (rule == 2) waiting = Math.Min(ans, amb); } else if (i == 1) { extra += waiting; }\n                if (rule == 3 || rule == 4) { all += StatFormulas.Damage(amount, HitKind.Physical, his, theirs, bp); if (extra > 0) all += StatFormulas.Damage(extra, HitKind.Physical, his, theirs, StatTable.FullBp + change.AttackerBp + more.AttackerBp); }\n                else all += StatFormulas.Damage(amount + extra')
i=s.index('        private static int Health(HeroStats hero')
s=s[:i]+'''        private static StatSheet Bare(HeroStats h, int level, SpecId spec) => new(h, level, spec == SpecId.None ? Array.Empty<StatStack>() : new StatStack[] { new(SpecTable.Of(spec).Stats) });

        [Fact]
        public void Report()
        {
            var o = new System.Text.StringBuilder();
            var damage = ItemTable.All.Where(i => i.Kind == ItemKind.Full && i.Of(StatKind.AttackDamage) > 0).Select(i => i.Id).ToArray();
            var foes = new List<(HeroStats, SpecId)>();
            foreach (var h in StatTable.Heroes) { foes.Add((h, SpecId.None)); foreach (var sp in SpecTable.All.Where(x => x.Hero == h)) foes.Add((h, sp.Id)); }
            foreach (int bonus in new[] { MostBlockBonus, 0 })
            foreach (int count in new[] { 4, 5 })
            foreach (int rule in new[] { -1, 0, 1, 2, 3, 4, 5 })
            {
                foreach (bool specs in new[] { false, true })
                {
                int least = int.MaxValue, kills = 0, sets = 0; string worst = "";
                foreach (var items in Choose(damage, count))
                {
                    bool has = items.Contains(ItemId.Counterweight) && items.Contains(ItemId.AmbushersKnife);
                    if (has == (rule == -1)) continue;
                    sets++; bool k = false;
                    foreach (var (foe, sp) in foes)
                    {
                        if (specs != (sp != SpecId.None)) continue;
                        int left = Bare(foe, Level, sp)[StatKind.Health] - Fists(items, Level, foe, Level, bonus, sp, Math.Max(0, rule));
                        if (left <= 0) k = true;
                        if (left < least) (least, worst) = (left, $"{foe.Name} {sp}, {string.Join(", ", items)}");
                    }
                    if (k) kills++;
                }
                o.AppendLine($"PAIR bonus {bonus} items {count} rule {rule} foeSpecs {specs}: least left {least}, {kills} of {sets} sets kill, {worst}");
                }
            }
            var build = SpecTable.BuildOf(SpecId.KillingBlow).Items;
            foreach (var (foe, sp) in foes) foreach (int foeLevel in new[] { 10, 9 })
            {
                int h = Bare(foe, foeLevel, sp)[StatKind.Health];
                int L(int b, params ItemId[] it) => h - Fists(it.Length > 0 ? it : build.ToArray(), 10, foe, foeLevel, b, sp);
                o.AppendLine($"REC {foe.Name} {sp} L{foeLevel}: health {h}, left {L(0)} with bonus {L(MostBlockBonus)}");
            }
            // every level, three items or fewer, pair bought early
            for (int level = 6; level <= 10; level++) foreach (var items in new[] { new[] { ItemId.AmbushersKnife, ItemId.Counterweight }, new[] { ItemId.AmbushersKnife, ItemId.Counterweight, ItemId.Giantfeller } })
                o.AppendLine($"EARLY L{level} {items.Length} items vs Kite: health {Bare(StatTable.Kite, level, SpecId.None)[StatKind.Health]}, left {Bare(StatTable.Kite, level, SpecId.None)[StatKind.Health] - Fists(items, level, StatTable.Kite, level, MostBlockBonus)}");
            System.IO.File.WriteAllText("/tmp/pair.txt", o.ToString());
        }

'''+s[i:]
open(p+'ReviewPairTests.cs','w').write(s)
X
dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~Report" 2>&1 | grep -E "error|Passed|Failed" | sort -u | head
grep 'bonus 4' /tmp/pair.txt

using Relay.Sim; using Xunit.Abstractions;
namespace Relay.Sim.Tests.Items { public class ItemReview { readonly ITestOutputHelper _o; public ItemReview(ITestOutputHelper o) => _o = o;
 static ulong H(PassiveMemory m) { var h = new StateHasher(); m.WriteTo(h); return h.Checksum; } static ulong H(HeroBag m) { var h = new StateHasher(); m.WriteTo(h); return h.Checksum; }
 [Fact] public void Books_and_sheets()
 {
  Assert.Equal(ItemTable.All.Count, Paper.All.Length); foreach (var b in ItemTable.Builds) Assert.Equal(Paper.Builds.Single(x => x.Item1 == b.Spec).Item2, b.Items);
  var paper = Paper.All.ToDictionary(p => p.Id); var r = new Random(4242); var why = new SortedDictionary<string, int>(); long steps = 0; int most = 0;
  for (int match = 0; match < 1_500; match++)
  {
   var bag = new HeroBag(); var mine = new ItemId[6]; long gold = 200, paidIn = 200; int earned = 0; var back = new Stack<(ItemId[], long)>(); var hero = StatTable.Heroes[r.Next(6)]; int level = r.Next(1, StatTable.MostLevel + 1); HeroBag? twin = null;
   for (int i = 0; i < 300; i++)
   {
    steps++; if (r.Next(60) == 0) twin = bag.Clone(); int k = r.Next(100); bool open = r.Next(15) != 0; ShopRefusal got = ShopRefusal.None, want = ShopRefusal.None; string act = "";
    if (k < 50)
    {
     act = "buy"; var id = Paper.All[r.Next(Paper.All.Length)].Id; if (r.Next(3) == 0 && mine.Any(x => x != ItemId.None)) { var some = mine.Where(x => x != ItemId.None).ToArray(); var goal = Paper.All.Where(p => p.Parts.Contains(some[r.Next(some.Length)])).ToArray(); if (goal.Length > 0) id = goal[r.Next(goal.Length)].Id; }
     var p = paper[id]; var next = (ItemId[])mine.Clone(); long price = p.Price; int spot = -1; foreach (var part in p.Parts) { int at = Array.IndexOf(next, part); if (at < 0) continue; next[at] = ItemId.None; price -= paper[part].Price; if (spot < 0 || at < spot) spot = at; }
     bool feet = p.Kind == 1 || id == ItemId.Sandals; if (spot < 0) spot = feet ? (next[0] == ItemId.None ? 0 : -1) : Array.IndexOf(next, ItemId.None, 1);
     want = !open ? ShopRefusal.NotAtHome : (feet && mine[0] == id) || (p.Kind == 2 && mine.Contains(id)) ? ShopRefusal.AlreadyOwned : spot < 0 ? (feet ? ShopRefusal.HasBoots : ShopRefusal.SlotsFull) : price > gold ? ShopRefusal.TooLittleGold : ShopRefusal.None;
     Assert.Equal(price, bag.PriceNow(id)); got = bag.Buy(id, earned, open); if (want == ShopRefusal.None) { back.Push((mine, gold)); next[spot] = id; mine = next; gold -= price; }
    }
    else if (k < 65) { act = "sell"; int s = r.Next(6); want = mine[s] == ItemId.None ? ShopRefusal.NothingThere : !open ? ShopRefusal.NotAtHome : ShopRefusal.None; got = bag.Sell(s, open); if (want == ShopRefusal.None) { back.Push((mine, gold)); gold += paper[mine[s]].Price * 7 / 10; mine = (ItemId[])mine.Clone(); mine[s] = ItemId.None; } }
    else if (k < 82) { act = "undo"; want = !open ? ShopRefusal.NotAtHome : back.Count == 0 ? ShopRefusal.NothingToUndo : ShopRefusal.None; got = bag.Undo(open); if (want == ShopRefusal.None) { (mine, gold) = back.Pop(); } }
    else if (k < 97) { int g = r.Next(150); earned += g; gold += g; paidIn += g; var old = back.Reverse().ToArray(); back.Clear(); foreach (var (a, b) in old) back.Push((a, b + g)); }
    else { bag.EndUndo(); back.Clear(); }
    Assert.Equal((act, want), (act, got)); if (act != "") why[act + " " + got] = why.GetValueOrDefault(act + " " + got) + 1; Assert.Equal(mine, bag.Slots); Assert.Equal(gold, bag.PocketGold(earned)); Assert.True(gold >= 0); Assert.True(gold + mine.Where(x => x != ItemId.None).Sum(x => paper[x].Price) <= paidIn); most = Math.Max(most, back.Count);
    if (twin != null && r.Next(20) == 0) { ulong h = H(bag); twin.Undo(true); twin.Buy(ItemId.HeartStone, 9_000, true); twin.Sell(1, true); Assert.Equal(h, H(bag)); }
    var src = new List<StatStack>(); bag.AddStats(src); var sheet = new StatSheet(hero, level, src);
    foreach (StatKind stat in Enum.GetValues<StatKind>()) { int plus = mine.Where(x => x != ItemId.None).Sum(x => paper[x].Stats.Where(z => z.Item1 == stat).Sum(z => z.Item2)); long bas = hero.Of(stat).HundredthsAt(level); long total = (bas + 100L * plus) / 100; if (stat is StatKind.CritChance or StatKind.ArmorPenetration or StatKind.MagicPenetration or StatKind.Tenacity) total = Math.Min(total, 10_000); Assert.True(total == sheet[stat], $"{stat} {total} {sheet[stat]} {string.Join(",", mine)}"); Assert.Equal(plus, sheet.FromItems(stat)); }
   }
  }
  _o.WriteLine($"RES books: {steps} steps agree; " + string.Join(", ", why.Select(x => x.Key + " " + x.Value)) + $"; longest undo {most}");
 }
 static ItemHero Who(int id, HeroStats hero, PassiveMemory m, int now, params ItemId[] items) { var bag = new HeroBag(); foreach (var i in items) Assert.Equal(ShopRefusal.None, bag.Buy(i, 99_999, true)); var s = new List<StatStack>(); bag.AddStats(s); PassiveRules.AddStacks(now, bag.Passives, m, s); return new ItemHero(id, bag.Passives, new StatSheet(hero, 1, s), m); }
 [Fact] public void The_same_tick_in_two_orders()
 {
  // two alike trade a basic on tick 100. The hit with the lower cast id comes first, and that is blue's.
  foreach (bool turned in new[] { false, true })
  {
   PassiveMemory a = new(), b = new(); int now = 100; int[] heals = new int[2];
   ItemHero A() => Who(1, StatTable.Jinwoo, a, now, ItemId.RedThread, ItemId.Rustfang); ItemHero B() => Who(4, StatTable.Jinwoo, b, now, ItemId.RedThread, ItemId.Rustfang);
   void One(int i) { var (x, y) = i == 0 ? (A(), B()) : (B(), A()); var hit = new HeroHit(now, 10 + i, HitWay.Basic, HitKind.Physical); PassiveRules.Before(hit, x, y); int life = StatFormulas.Lifesteal(100, x.Sheet[StatKind.Lifesteal]); heals[i] = StatFormulas.Healing(life, 0, x.Memory.IsHealingCut(now)); PassiveRules.After(hit, x, y); }
   if (turned) { One(1); One(0); } else { One(0); One(1); }
   _o.WriteLine($"RES lifesteal on one tick, red first {turned}: blue heals {heals[0]}, red {heals[1]}");
   // she guards while her arrow flies: block and own hit on one tick
   a = new(); int more = 0; ItemHero K() => Who(1, StatTable.Kite, a, now, ItemId.Counterweight); var foe = Who(4, StatTable.Braum, new PassiveMemory(), now);
   void Block() => PassiveRules.Blocked(new HeroHit(now, 20, HitWay.Basic, HitKind.Physical), K()); void Arrow() { var hit = new HeroHit(now, 21, HitWay.Basic, HitKind.Physical); more = PassiveRules.Before(hit, K(), foe).MoreDamage; PassiveRules.After(hit, K(), foe); }
   if (turned) { Arrow(); Block(); } else { Block(); Arrow(); }
   _o.WriteLine($"RES answer on the tick of the block, arrow first {turned}: {more} more, still has it {a.HasAnswer(now + 1)}");
   int hp = 105; void Sting() => hp -= PassiveRules.WithoutKilling(11, hp); void Hurt() { if (hp > 0) hp -= 100; }
   if (turned) { Hurt(); if (hp > 0) Sting(); } else { Sting(); Hurt(); } _o.WriteLine($"RES sting and a blow of 100 on 105 health, blow first {turned}: {hp}");
  }
 }
 // several heroes, all items, hits of a tick in any order: memory and changes
 [Fact] public void Shuffled_ticks()
 {
  var items = ItemTable.All.Where(i => i.Kind == ItemKind.Full).Select(i => i.Id).ToArray(); var diff = new SortedDictionary<string, int>(); int ticks = 0;
  for (int n = 0; n < 4_000; n++)
  {
   var r = new Random(n); var bags = Enumerable.Range(0, 6).Select(_ => items.OrderBy(_ => r.Next()).Take(4).ToArray()).ToArray(); var one = Enumerable.Range(0, 6).Select(_ => new PassiveMemory()).ToArray(); int now = 0, cast = 1;
   for (int t = 0; t < 12; t++)
   {
    now += r.Next(3) == 0 ? r.Next(300) : r.Next(1, 20); ticks++; var acts = Enumerable.Range(0, r.Next(1, 5)).Select(_ => { int s = r.Next(6); return (From: s, To: (s < 3 ? 3 : 0) + r.Next(3), Cast: cast++, Way: (HitWay)r.Next(1, 3), Kind: (HitKind)r.Next(1, 3), Blocked: r.Next(6) == 0); }).ToArray(); var two = one.Select(m => m.Clone()).ToArray();
    Dictionary<int, string> Play(PassiveMemory[] m, IEnumerable<(int From, int To, int Cast, HitWay Way, HitKind Kind, bool Blocked)> order) { var res = new Dictionary<int, string>(); foreach (var x in order) { ItemHero W(int s) { var set = new PassiveSet(); foreach (var i in bags[s]) set = set.With(ItemTable.Of(i).Passive); return new ItemHero(s + 1, set, new StatSheet(StatTable.Heroes[s], 1, Array.Empty<StatStack>()), m[s]); } var hit = new HeroHit(now, x.Cast, x.Way, x.Kind); if (x.Blocked) { PassiveRules.Blocked(hit, W(x.To)); res[x.Cast] = "blocked"; continue; } var c = PassiveRules.Before(hit, W(x.From), W(x.To)); var a = PassiveRules.After(hit, W(x.From), W(x.To)); res[x.Cast] = $"{c.MoreDamage} {c.AttackerBp} {c.TargetBp} {a.SlowBp} {a.StingDamage}"; } return res; }
    // only the order between the two teams is turned: that is what the colour decides
    var x1 = Play(one, acts.OrderBy(x => x.From < 3 ? 0 : 1).ThenBy(x => x.Cast)); var x2 = Play(two, acts.OrderBy(x => x.From < 3 ? 1 : 0).ThenBy(x => x.Cast));
    foreach (var k in x1.Keys) if (x1[k] != x2[k]) diff["a hit"] = diff.GetValueOrDefault("a hit") + 1; for (int s = 0; s < 6; s++) if (H(one[s]) != H(two[s])) diff["memory"] = diff.GetValueOrDefault("memory") + 1;
   }
  }
  _o.WriteLine($"RES shuffled between the teams, {ticks} ticks: " + string.Join(", ", diff.Select(x => x.Key + " " + x.Value)));
 } } }

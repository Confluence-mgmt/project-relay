using Relay.Content; using Relay.Sim; using Xunit; using Xunit.Abstractions;
namespace Relay.Content.Tests { public class BountyReplay { readonly ITestOutputHelper _o; public BountyReplay(ITestOutputHelper o) => _o = o;
 [Fact] public void Replay() {
  var map = MatchMaps.FullCrossroads; var rec = new ReplayRecorder(new Simulation(5, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray(), map.Map), RulesVersion.Current, map: map);
  var r = new Random(5); int seq = 0; int max = 0, min = 0;
  for (int t = 0; t < 9000; t++) { var c = new List<StampedCommand>(); if (t % 20 == 0) for (int s = 0; s < 6; s++) c.Add(new StampedCommand(t, r.Next(3) == 0 ? new Command(s, ++seq, 0, Verb.Move, 0, r.Next(-3000, 3000), 26_000 + r.Next(-2000, 2000)) : new Command(s, ++seq, 0, Verb.AttackTarget, (s < 3 ? 4 : 1) + r.Next(3), 0, 0)));
   rec.Step(c); }
  Assert.Null(rec.Fault); Assert.Equal(ReplayReadStatus.Ok, MatchReplay.TryRead(rec.ToReplay().ToBytes(), out var rp, out _));
  var v = ReplayVerifier.Verify(rp!, RulesVersion.Current, map); var p = new ReplayPlayer(rp!, map); while (!p.IsAtEnd) { p.Step(); for (int s = 0; s < 6; s++) { var b = p.World.EconomyMemory.BountyOf(s); max = Math.Max(max, b.Units); min = Math.Min(min, b.Units); } }
  _o.WriteLine($"replay {v.Outcome} {v.Message}; bounty from {min / 420} to {max / 420}, gold {string.Join(",", Enumerable.Range(0, 6).Select(p.World.EconomyMemory.GoldOf))}"); Assert.Equal(ReplayOutcome.Match, v.Outcome); } } }

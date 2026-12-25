using Relay.Sim; using Relay.Tools.Playtest;
namespace Relay.Tools.Tests.Playtests { public class ReviewTeams { readonly Xunit.Abstractions.ITestOutputHelper _o; public ReviewTeams(Xunit.Abstractions.ITestOutputHelper o)=>_o=o; [Fact] public void Teams() { foreach (var n in new[]{"team-beginner","team-regular"}) {
  var table = Table.All(HeroSheet.All).Single(t => t.Name == n);
  var r = Enumerable.Range(75_000, 120).AsParallel().Select(seed => table.Play(seed, new PersonProfile())).ToArray();
  _o.WriteLine($"TEAMS {n} won {r.Count(x => x.Winner == Team.Blue)} of 120, kills {r.Sum(x => x.Kills.Take(3).Sum())} deaths {r.Sum(x => Enumerable.Range(0, 3).Sum(x.DeathsOf))}"); } } } }

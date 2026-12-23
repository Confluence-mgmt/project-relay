using Relay.Sim;
using Relay.Tools.Playtest;
namespace Relay.Tools.Tests.Playtests
{
    public class ZzTeams
    {
        readonly Xunit.Abstractions.ITestOutputHelper _o;
        public ZzTeams(Xunit.Abstractions.ITestOutputHelper o) => _o = o;
        [Fact]
        public void Play()
        {
            int from = int.Parse(Environment.GetEnvironmentVariable("FROM") ?? "73000"), n = int.Parse(Environment.GetEnvironmentVariable("N") ?? "2");
            foreach (var table in Table.All(HeroSheet.All).Where(t => t.People.Count == 3))
            {
                var r = Enumerable.Range(from, n).AsParallel().Select(s => table.Play(s, new PersonProfile())).ToArray();
                _o.WriteLine($"{table.Name} seeds {from}+{n} won {r.Count(x => x.Winner == Team.Blue)} kills {r.Sum(x => x.Kills.Take(3).Sum())} deaths {r.Sum(x => Enumerable.Range(0, 3).Sum(x.DeathsOf))}");
            }
        }
    }
}

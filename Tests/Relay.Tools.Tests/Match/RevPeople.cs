using Relay.Sim; using Relay.Tools.Playtest; using Relay.Content; using Xunit.Abstractions;
namespace Relay.Tools.Tests.Matches
{
    public class RevPeople
    {
        readonly ITestOutputHelper _o; public RevPeople(ITestOutputHelper o) => _o = o;
        [Fact] public void People()
        {
            foreach (var name in new[] { "team-beginner", "team-regular" })
            {
                var t = Table.All(HeroSheet.All).Single(x => x.Name == name); int won = 0, n = int.Parse(Environment.GetEnvironmentVariable("REV_N") ?? "8");
                Parallel.For(0, n, i => { if (t.Play(3_330_000 + i, new PersonProfile()).Winner == Team.Blue) Interlocked.Increment(ref won); });
                _o.WriteLine($"{name}: {won} of {n}");
            }
        }
    }
}

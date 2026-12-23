namespace Relay.Tools.Tests
{
    public class ProgramTests
    {
        [Fact]
        public void Unknown_command_is_an_error() => Assert.Equal(2, Relay.Tools.Program.Main(new[] { "no-such-command" }));

        [Fact]
        public void Command_names_are_unique()
        {
            var names = Relay.Tools.Program.Commands().Select(c => c.Name).ToList();
            Assert.Equal(names.Distinct().Count(), names.Count);
        }
    }
}

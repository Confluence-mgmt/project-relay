namespace Relay.Tools
{
    /// <summary>
    /// One developer command. Add a class that implements this and it is found automatically,
    /// so parallel tickets never edit a shared command list.
    /// </summary>
    public interface ICliCommand
    {
        string Name { get; }
        string Help { get; }
        int Run(string[] args);
    }
}

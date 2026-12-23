using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using SteamProbe;

// T-019. What this shows, and what it does not, is in docs/decisions/0003-steam-networking.md.
// Exit 0 means the open-source exchange passed. It never means Steam's own library passed: read the "steam:" lines for that.
const int PerPath = 1000;
const int UnreliableFloor = 990;
byte[] marker = Encoding.ASCII.GetBytes("RELAY-PLAINTEXT-MARKER");

NativeLibrary.SetDllImportResolver(Assembly.GetExecutingAssembly(), FromNativeFolder);
NativeLibrary.SetDllImportResolver(typeof(Steamworks.GameServer).Assembly, FromNativeFolder);

return args switch
{
    ["server", var port] => Server(int.Parse(port), encrypt: true),
    ["client", var port] => Client(int.Parse(port), encrypt: true),
    ["server-plain", var port] => Server(int.Parse(port), encrypt: false),
    ["client-plain", var port] => Client(int.Parse(port), encrypt: false),
    ["strict", var port] => Strict(int.Parse(port)),
    [] => All(),
    _ => Usage(),
};

static int Usage() { Console.Error.WriteLine("usage: SteamProbe   (no arguments runs every check)"); return 64; }

static string NativeFolder([CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here)!, ".native");

static nint FromNativeFolder(string name, Assembly assembly, DllImportSearchPath? path) =>
    NativeLibrary.TryLoad(Path.Combine(NativeFolder(), $"lib{name}.so"), out nint handle) ? handle : 0;

int All()
{
    Console.WriteLine($"host: {RuntimeInformation.FrameworkDescription}, {RuntimeInformation.RuntimeIdentifier}");
    SteamLibrary();
    if (!File.Exists(Path.Combine(NativeFolder(), "libGameNetworkingSockets.so")))
    {
        Console.WriteLine("open-source: NOT RUN. Run Tools/SteamProbe/build-native.sh first.");
        return 1;
    }
    bool exchanged = Exchange("", out int readable) && readable == 0;
    Console.WriteLine("control: the same again with encryption switched off, so the wire check has something to find");
    bool control = Exchange("-plain", out int plainReadable) && plainReadable > 0;
    bool refused = Run("strict", FreePort()).Wait() == 0;
    bool passed = exchanged && control && refused;
    Console.WriteLine(passed ? "result: open-source exchange PASSED. Steam's own library: see the steam lines above" : "result: FAILED");
    return passed ? 0 : 1;
}

// Done-when 1. Steam's own game server library, through the real Steamworks.NET. It does not sign in.
static void SteamLibrary()
{
    Console.WriteLine($"steam: Steamworks.NET {Steamworks.Version.SteamworksNETVersion} for SDK {Steamworks.Version.SteamworksSDKVersion} is loaded");
    try
    {
        bool ok = Steamworks.GameServer.Init(0, 27015, 27016, Steamworks.EServerMode.eServerModeNoAuthentication, "0.0.0.1");
        Console.WriteLine($"steam: libsteam_api.so LOADED, GameServer.Init returned {ok}");
        if (ok) Steamworks.GameServer.Shutdown();
    }
    catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
    {
        Console.WriteLine($"steam: BLOCKED, {e.GetType().Name}: {e.Message.ReplaceLineEndings(" ")}");
    }
}

// Done-when 2. Two processes talk through a small UDP relay in this one, which looks for readable text on the wire.
bool Exchange(string kind, out int readable)
{
    int serverPort = FreePort(), relayPort = FreePort();
    using var stop = new CancellationTokenSource();
    var wire = Task.Run(() => Relay(relayPort, serverPort, stop.Token));
    var server = Run("server" + kind, serverPort);
    var client = Run("client" + kind, relayPort);
    bool ok = client.Wait() == 0 & server.Wait() == 0;
    stop.Cancel();
    (int packets, readable) = wire.Result;
    Console.WriteLine($"wire: {packets} packets, {readable} with the marker text readable");
    return ok && packets > 0;
}

(int Packets, int Readable) Relay(int relayPort, int serverPort, CancellationToken stop)
{
    using var front = new UdpClient(new IPEndPoint(IPAddress.Loopback, relayPort));
    using var back = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
    var server = new IPEndPoint(IPAddress.Loopback, serverPort);
    IPEndPoint? client = null;
    int packets = 0, readable = 0;
    while (!stop.IsCancellationRequested)
    {
        bool idle = true;
        while (front.Available > 0) { idle = false; var from = new IPEndPoint(IPAddress.Any, 0); Pass(front.Receive(ref from), back, server); client = from; }
        while (back.Available > 0) { idle = false; var from = new IPEndPoint(IPAddress.Any, 0); Pass(back.Receive(ref from), front, client!); }
        if (idle) Thread.Sleep(1);
    }
    return (packets, readable);

    void Pass(byte[] data, UdpClient via, IPEndPoint to)
    {
        packets++;
        if (data.AsSpan().IndexOf(marker) >= 0) readable++;
        via.Send(data, data.Length, to);
    }
}

int Server(int port, bool encrypt)
{
    Gns.Init(allowWithoutAuth: 2, encrypt);
    if (Gns.Listen(port) == 0) { Console.WriteLine("server: CreateListenSocketIP failed"); return 1; }
    Console.WriteLine($"server: pid {Environment.ProcessId} CreateListenSocketIP ok");
    uint connection = 0;
    int reliable = 0, unreliable = 0;
    var clock = Stopwatch.StartNew();
    while (clock.Elapsed < TimeSpan.FromSeconds(30))
    {
        Gns.Pump();
        if (connection == 0 && Gns.Incoming.TryDequeue(out uint waiting) && Gns.Accept(waiting)) connection = waiting;
        if (connection != 0)
        {
            Gns.Receive(connection, (data, isReliable) =>
            {
                if (isReliable) reliable++; else unreliable++;
                Gns.Send(connection, data, (isReliable ? Gns.Reliable : Gns.Unreliable) | Gns.NoNagle);
            });
            if (Gns.Info(connection).State is Gns.StateClosedByPeer or Gns.StateProblem) break;
        }
        Thread.Sleep(1);
    }
    Console.WriteLine($"server: got {reliable} reliable, {unreliable} unreliable, and sent each one back");
    Gns.GameNetworkingSockets_Kill();
    return reliable == PerPath && unreliable >= UnreliableFloor ? 0 : 1;
}

int Client(int port, bool encrypt)
{
    Gns.Init(allowWithoutAuth: 2, encrypt);
    uint connection = Gns.Connect(port);
    var clock = Stopwatch.StartNew();
    while (Gns.Info(connection).State != Gns.StateConnected && clock.Elapsed < TimeSpan.FromSeconds(10)) { Gns.Pump(); Thread.Sleep(1); }
    var info = Gns.Info(connection);
    if (info.State != Gns.StateConnected) { Console.WriteLine($"client: not connected, {Gns.EndText(info)}"); return 1; }
    Console.WriteLine($"client: pid {Environment.ProcessId} ConnectByIPAddress ok, encrypted={(info.Flags & Gns.FlagUnencrypted) == 0}, authenticated={(info.Flags & Gns.FlagUnauthenticated) == 0}");

    int sent = 0, nextReliable = 0;
    bool intact = true;
    var seen = new HashSet<int>();
    byte[] message = [0, 0, 0, 0, .. marker];
    clock.Restart();
    while (clock.Elapsed < TimeSpan.FromSeconds(20) && (sent < PerPath || nextReliable < PerPath || (seen.Count < PerPath && clock.Elapsed < TimeSpan.FromSeconds(8))))
    {
        for (int burst = 0; burst < 5 && sent < PerPath; burst++, sent++)
        {
            BitConverter.TryWriteBytes(message, sent);
            intact &= Gns.Send(connection, message, Gns.Reliable | Gns.NoNagle);
            intact &= Gns.Send(connection, message, Gns.Unreliable | Gns.NoNagle);
        }
        Gns.Pump();
        Gns.Receive(connection, (data, isReliable) =>
        {
            intact &= data.Length == message.Length && data.AsSpan(4).SequenceEqual(marker);
            int number = BitConverter.ToInt32(data);
            if (isReliable) intact &= number == nextReliable++; else intact &= seen.Add(number);
        });
        Thread.Sleep(1);
    }
    Console.WriteLine($"client: sent {sent} of each, back came {nextReliable} reliable in order and {seen.Count} unreliable, intact={intact}, {clock.ElapsedMilliseconds} ms");
    Gns.Close(connection);
    Thread.Sleep(200);
    Gns.GameNetworkingSockets_Kill();
    return intact && nextReliable == PerPath && seen.Count >= UnreliableFloor ? 0 : 1;
}

// With authentication required, the open-source library has nobody to vouch for it and must refuse.
int Strict(int port)
{
    Gns.Init(allowWithoutAuth: 0, encrypt: true);
    bool refused = Gns.Listen(port) == 0;
    Console.WriteLine($"strict: IP_AllowWithoutAuth=0, CreateListenSocketIP {(refused ? "refused" : "ALLOWED")}");
    Gns.GameNetworkingSockets_Kill();
    return refused ? 0 : 1;
}

static int FreePort() { using var socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)); return ((IPEndPoint)socket.Client.LocalEndPoint!).Port; }

static Child Run(string role, int port) =>
    new(Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "SteamProbe"), [role, port.ToString()]))!);

internal readonly record struct Child(Process Process)
{
    public int Wait()
    {
        if (!Process.WaitForExit(45_000)) { Process.Kill(); return 1; }
        return Process.ExitCode;
    }
}

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace SteamProbe;

/// <summary>The few calls the probe needs from the open-source GameNetworkingSockets 1.6.1, checked against its headers.</summary>
internal static unsafe partial class Gns
{
    private const string Lib = "GameNetworkingSockets";

    public const int StateConnecting = 1, StateConnected = 3, StateClosedByPeer = 4, StateProblem = 5;
    public const int Unreliable = 0, NoNagle = 1, Reliable = 8;
    public const int FlagUnauthenticated = 1, FlagUnencrypted = 2;
    public const int AllowWithoutAuth = 23, LocalHostAllowWithoutAuth = 52, Unencrypted = 34;
    public const int ResultOk = 1;

    // The headers use 4-byte packing on Linux, so these are fixed offsets and not C# layout.
    [StructLayout(LayoutKind.Explicit, Size = 696)]
    public struct ConnectionInfo
    {
        [FieldOffset(144)] public uint ListenSocket;
        [FieldOffset(176)] public int State;
        [FieldOffset(180)] public int EndReason;
        [FieldOffset(184)] public fixed byte EndDebug[128];
        [FieldOffset(440)] public int Flags;
    }

    [StructLayout(LayoutKind.Explicit, Size = 704)]
    public struct StatusChanged
    {
        [FieldOffset(0)] public uint Connection;
        [FieldOffset(4)] public ConnectionInfo Info;
        [FieldOffset(700)] public int OldState;
    }

    [StructLayout(LayoutKind.Explicit)]
    public struct Message
    {
        [FieldOffset(0)] public byte* Data;
        [FieldOffset(8)] public int Size;
        [FieldOffset(196)] public int Flags;
    }

    [StructLayout(LayoutKind.Sequential, Size = 18)]
    public struct Address { private fixed byte _bytes[18]; }

    [LibraryImport(Lib)][return: MarshalAs(UnmanagedType.I1)]
    private static partial bool GameNetworkingSockets_Init(nint identity, byte* error);
    [LibraryImport(Lib)] public static partial void GameNetworkingSockets_Kill();
    [LibraryImport(Lib)] private static partial nint SteamAPI_SteamNetworkingSockets_v009();
    [LibraryImport(Lib)] private static partial nint SteamAPI_SteamNetworkingUtils_v003();
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)][return: MarshalAs(UnmanagedType.I1)]
    private static partial bool SteamAPI_SteamNetworkingIPAddr_ParseString(Address* self, string text);
    [LibraryImport(Lib)] private static partial uint SteamAPI_ISteamNetworkingSockets_CreateListenSocketIP(nint self, Address* local, int options, nint list);
    [LibraryImport(Lib)] private static partial uint SteamAPI_ISteamNetworkingSockets_ConnectByIPAddress(nint self, Address* remote, int options, nint list);
    [LibraryImport(Lib)] private static partial int SteamAPI_ISteamNetworkingSockets_AcceptConnection(nint self, uint connection);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)][return: MarshalAs(UnmanagedType.I1)]
    private static partial bool SteamAPI_ISteamNetworkingSockets_CloseConnection(nint self, uint connection, int reason, string? debug, [MarshalAs(UnmanagedType.I1)] bool linger);
    [LibraryImport(Lib)] private static partial int SteamAPI_ISteamNetworkingSockets_SendMessageToConnection(nint self, uint connection, byte* data, uint size, int flags, long* number);
    [LibraryImport(Lib)] private static partial int SteamAPI_ISteamNetworkingSockets_ReceiveMessagesOnConnection(nint self, uint connection, Message** messages, int max);
    [LibraryImport(Lib)][return: MarshalAs(UnmanagedType.I1)]
    private static partial bool SteamAPI_ISteamNetworkingSockets_GetConnectionInfo(nint self, uint connection, ConnectionInfo* info);
    [LibraryImport(Lib)] private static partial void SteamAPI_ISteamNetworkingSockets_RunCallbacks(nint self);
    [LibraryImport(Lib)][return: MarshalAs(UnmanagedType.I1)]
    private static partial bool SteamAPI_ISteamNetworkingUtils_SetGlobalConfigValueInt32(nint self, int key, int value);
    [LibraryImport(Lib)][return: MarshalAs(UnmanagedType.I1)]
    private static partial bool SteamAPI_ISteamNetworkingUtils_SetGlobalCallback_SteamNetConnectionStatusChanged(nint self, delegate* unmanaged[Cdecl]<StatusChanged*, void> callback);
    [LibraryImport(Lib)] private static partial void SteamAPI_SteamNetworkingMessage_t_Release(Message* self);

    private static nint _sockets;

    /// <summary>Connections that have knocked on the listen socket and wait for Accept.</summary>
    public static readonly Queue<uint> Incoming = new();

    public static void Init(int allowWithoutAuth, bool encrypt)
    {
        byte* error = stackalloc byte[1024];
        if (!GameNetworkingSockets_Init(0, error)) throw new InvalidOperationException(Marshal.PtrToStringUTF8((nint)error));
        _sockets = SteamAPI_SteamNetworkingSockets_v009();
        nint utils = SteamAPI_SteamNetworkingUtils_v003();
        if (!SteamAPI_ISteamNetworkingUtils_SetGlobalConfigValueInt32(utils, AllowWithoutAuth, allowWithoutAuth)
            || !SteamAPI_ISteamNetworkingUtils_SetGlobalConfigValueInt32(utils, LocalHostAllowWithoutAuth, allowWithoutAuth)
            || !SteamAPI_ISteamNetworkingUtils_SetGlobalConfigValueInt32(utils, Unencrypted, encrypt ? 0 : 3)
            || !SteamAPI_ISteamNetworkingUtils_SetGlobalCallback_SteamNetConnectionStatusChanged(utils, &OnStatus))
            throw new InvalidOperationException("could not set the library options");
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnStatus(StatusChanged* change)
    {
        if (change->Info.ListenSocket != 0 && change->Info.State == StateConnecting) Incoming.Enqueue(change->Connection);
    }

    public static uint Listen(int port) { Address a = Parse(port); return SteamAPI_ISteamNetworkingSockets_CreateListenSocketIP(_sockets, &a, 0, 0); }
    public static uint Connect(int port) { Address a = Parse(port); return SteamAPI_ISteamNetworkingSockets_ConnectByIPAddress(_sockets, &a, 0, 0); }
    public static bool Accept(uint connection) => SteamAPI_ISteamNetworkingSockets_AcceptConnection(_sockets, connection) == ResultOk;
    public static void Close(uint connection) => SteamAPI_ISteamNetworkingSockets_CloseConnection(_sockets, connection, 0, null, true);
    public static void Pump() => SteamAPI_ISteamNetworkingSockets_RunCallbacks(_sockets);

    private static Address Parse(int port)
    {
        Address a = default;
        if (!SteamAPI_SteamNetworkingIPAddr_ParseString(&a, $"127.0.0.1:{port}")) throw new InvalidOperationException("bad address");
        return a;
    }

    public static ConnectionInfo Info(uint connection)
    {
        ConnectionInfo info = default;
        if (!SteamAPI_ISteamNetworkingSockets_GetConnectionInfo(_sockets, connection, &info)) info.State = StateProblem;
        return info;
    }

    public static string EndText(ConnectionInfo info) => $"{info.EndReason} {Marshal.PtrToStringUTF8((nint)info.EndDebug)}";

    public static bool Send(uint connection, ReadOnlySpan<byte> data, int flags)
    {
        fixed (byte* p = data)
            return SteamAPI_ISteamNetworkingSockets_SendMessageToConnection(_sockets, connection, p, (uint)data.Length, flags, null) == ResultOk;
    }

    /// <summary>Hands each waiting message to <paramref name="take"/> with whether it came on the reliable path.</summary>
    public static void Receive(uint connection, Action<byte[], bool> take)
    {
        Message** batch = stackalloc Message*[64];
        int count;
        while ((count = SteamAPI_ISteamNetworkingSockets_ReceiveMessagesOnConnection(_sockets, connection, batch, 64)) > 0)
            for (int i = 0; i < count; i++)
            {
                byte[] copy = new ReadOnlySpan<byte>(batch[i]->Data, batch[i]->Size).ToArray();
                bool reliable = (batch[i]->Flags & Reliable) != 0;
                SteamAPI_SteamNetworkingMessage_t_Release(batch[i]);
                take(copy, reliable);
            }
    }
}

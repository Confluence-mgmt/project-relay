using System.Security.Cryptography;
using Relay.Steam.Server;

namespace Relay.Steam.Tests
{
    /// <summary>
    /// A Steam for tests, in memory. Like the real one it knows who everybody is, whoever connects can say nothing about that, and an unreliable message may come late, twice too late or never.
    /// </summary>
    internal sealed class PretendSteam
    {
        public const int Room = 200_000; // bytes that may wait on one connection

        private readonly object _lock = new();
        private readonly Random _random = new(7);
        private readonly Dictionary<ulong, Side> _sides = new();
        private readonly Dictionary<string, (ulong Owner, bool IsGood)> _tickets = new();
        private uint _count;

        /// <summary>Of a hundred unreliable messages.</summary>
        public int Lost { get; set; }

        /// <summary>Of a hundred unreliable messages, these are overtaken.</summary>
        public int Late { get; set; }

        /// <summary>Confirms nothing: what was sent stays on its way.</summary>
        public bool IsStuck { get; set; }

        public bool IsSafe { get; set; } = true;

        /// <summary>Who really answers when somebody connects. Null: the one who was meant.</summary>
        public ulong? Impostor { get; set; }

        public static ulong Player(uint number) => 0x0110000100000000UL + number;

        public Side Open(ulong id, string name = "") { lock (_lock) return _sides[id] = new Side(this, id, name); }

        private sealed class Line
        {
            public required uint Id, OtherId;
            public required Side Owner, Other;
            public required ulong Named;
            public readonly List<SteamMessage> In = new();
            public long Sent;
            public bool IsOpen, IsOver;
        }

        /// <summary>One program with its Steam, server or player.</summary>
        internal sealed class Side(PretendSteam steam, ulong id, string name) : ISteamNetwork, ISteamUser, ISteamTickets
        {
            private readonly Dictionary<uint, Line> _lines = new();
            private readonly Queue<SteamChange> _changes = new();
            private readonly Queue<(uint, bool)> _answers = new();
            private readonly Queue<(ulong, bool)> _verdicts = new();
            private readonly HashSet<ulong> _checking = new();
            private readonly Dictionary<uint, string> _mine = new();
            private readonly HashSet<int> _ports = new();

            public ulong Me => IsReady ? id : 0;
            public string Name => name;
            public bool IsReady { get; set; } = true;

            /// <summary>Steam itself is away: no verdicts and no tickets.</summary>
            public bool IsSilent { get; set; }

            public List<string> Begun { get; } = new();
            public int Ended { get; private set; }
            public int Lines { get { lock (steam._lock) return _lines.Count; } }
            public List<uint> Cancelled { get; } = new();

            /// <summary>Messages that nobody has taken from Steam yet.</summary>
            public int Waiting { get { lock (steam._lock) return _lines.Values.Sum(l => l.In.Count); } }

            public Exception? Fault { get; set; }

            /// <summary>Only when a check is ended.</summary>
            public Exception? EndFault { get; set; }

            public void Pump()
            {
                if (Fault != null) throw Fault;
            }

            public void Listen(int port) { lock (steam._lock) _ports.Add(port); }

            public uint Connect(ulong to, int port)
            {
                lock (steam._lock)
                {
                    var (mine, his) = (++steam._count, ++steam._count);
                    if (!steam._sides.TryGetValue(to, out var other) || !other._ports.Contains(port))
                    {
                        _lines.Add(mine, new Line { Id = mine, OtherId = his, Owner = this, Other = this, Named = to });
                        _changes.Enqueue(new SteamChange(mine, SteamLineState.Broken, false, to, true));
                        return mine;
                    }
                    _lines.Add(mine, new Line { Id = mine, OtherId = his, Owner = this, Other = other, Named = to });
                    other._lines.Add(his, new Line { Id = his, OtherId = mine, Owner = other, Other = this, Named = id });
                    other._changes.Enqueue(new SteamChange(his, SteamLineState.Knocking, true, id, steam.IsSafe));
                    return mine;
                }
            }

            public bool Accept(uint line)
            {
                lock (steam._lock)
                {
                    if (!_lines.TryGetValue(line, out var mine) || mine.IsOver || !mine.Other._lines.TryGetValue(mine.OtherId, out var his)) return false;
                    foreach (var (one, isIncoming) in new[] { (mine, true), (his, false) })
                    {
                        one.IsOpen = true;
                        one.Owner._changes.Enqueue(new SteamChange(one.Id, SteamLineState.Open, isIncoming, isIncoming ? one.Named : steam.Impostor ?? one.Named, steam.IsSafe));
                    }
                    return true;
                }
            }

            public void Close(uint line, bool isGentle)
            {
                lock (steam._lock)
                {
                    if (!_lines.Remove(line, out var mine)) throw new InvalidOperationException("This connection was closed twice.");
                    if (!mine.Other._lines.TryGetValue(mine.OtherId, out var his) || his.IsOver) return;
                    his.IsOver = true;
                    his.Owner._changes.Enqueue(new SteamChange(his.Id, SteamLineState.ClosedByOther, !mine.Owner._ports.Any(), his.Named, true));
                }
            }

            /// <summary>The cable is cut, and nobody has said goodbye.</summary>
            public void Cut()
            {
                lock (steam._lock)
                    foreach (var line in _lines.Values)
                    {
                        line.IsOver = true;
                        _changes.Enqueue(new SteamChange(line.Id, SteamLineState.Broken, false, line.Named, true));
                    }
            }

            public bool TryNextChange(out SteamChange change) { lock (steam._lock) return _changes.TryDequeue(out change); }

            public SteamSent Send(uint line, ReadOnlySpan<byte> message, bool isReliable)
            {
                lock (steam._lock)
                {
                    if (!_lines.TryGetValue(line, out var mine) || !mine.IsOpen || mine.IsOver || !mine.Other._lines.TryGetValue(mine.OtherId, out var his)) return SteamSent.NoLine;
                    if (his.In.Sum(m => m.Payload.Length) + message.Length > Room) return SteamSent.Full;
                    var sent = new SteamMessage(++mine.Sent, isReliable, message.ToArray());
                    if (!isReliable && steam._random.Next(100) < steam.Lost) return SteamSent.Accepted;
                    int at = his.In.Count;
                    if (!isReliable && steam._random.Next(100) < steam.Late) at = Math.Max(0, at - 1 - steam._random.Next(3));
                    // Reliable ones keep their order among themselves, whatever overtakes them.
                    his.In.Insert(at, sent);
                    return SteamSent.Accepted;
                }
            }

            public bool TryReceive(uint line, out SteamMessage message)
            {
                lock (steam._lock)
                {
                    message = default;
                    if (!_lines.TryGetValue(line, out var mine) || mine.In.Count == 0) return false;
                    message = mine.In[0];
                    mine.In.RemoveAt(0);
                    return true;
                }
            }

            public int BytesWaiting(uint line) => steam.IsStuck ? 1 : 0;

            // ---- tickets

            public uint RequestTicket(out byte[] ticket)
            {
                lock (steam._lock)
                {
                    uint number = ++steam._count;
                    ticket = RandomNumberGenerator.GetBytes(240);
                    _mine[number] = Convert.ToHexString(ticket);
                    steam._tickets[_mine[number]] = (id, true);
                    if (!IsSilent) _answers.Enqueue((number, true));
                    return number;
                }
            }

            /// <summary>The Steam program of the player says no.</summary>
            public void Refuse(uint number) => _answers.Enqueue((number, false));

            public bool TryNextTicket(out uint number, out bool isGood)
            {
                lock (steam._lock)
                {
                    bool isThere = _answers.TryDequeue(out var answer);
                    (number, isGood) = answer;
                    return isThere;
                }
            }

            public void CancelTicket(uint number)
            {
                lock (steam._lock)
                {
                    Cancelled.Add(number);
                    if (_mine.Remove(number, out string? ticket)) steam._tickets[ticket] = (id, false);
                }
            }

            public SteamTicketStart Begin(byte[] ticket, ulong steamId)
            {
                lock (steam._lock)
                {
                    string text = Convert.ToHexString(ticket);
                    Begun.Add(text);
                    if (!steam._tickets.TryGetValue(text, out var known) || known.Owner != steamId) return SteamTicketStart.Bad;
                    if (!_checking.Add(steamId)) return SteamTicketStart.Busy;
                    if (!IsSilent) _verdicts.Enqueue((steamId, known.IsGood));
                    return SteamTicketStart.Asked;
                }
            }

            public void Say(ulong steamId, bool isGood) { lock (steam._lock) _verdicts.Enqueue((steamId, isGood)); }

            public bool TryNextVerdict(out ulong steamId, out bool isGood)
            {
                lock (steam._lock)
                {
                    bool isThere = _verdicts.TryDequeue(out var verdict);
                    (steamId, isGood) = verdict;
                    return isThere;
                }
            }

            public void End(ulong steamId)
            {
                lock (steam._lock)
                {
                    if (!_checking.Remove(steamId)) throw new InvalidOperationException("Nothing was begun for him.");
                    Ended++;
                    if (EndFault != null) throw EndFault;
                }
            }
        }
    }
}

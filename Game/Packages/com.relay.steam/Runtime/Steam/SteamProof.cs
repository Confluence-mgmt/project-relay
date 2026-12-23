using System;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;

namespace Relay.Steam
{
    /// <summary>
    /// Says to the room service who this player is, with a ticket from his Steam program. Hand <see cref="GetAsync"/> to the RoomClient, and call <see cref="Update"/> every frame on the
    /// same thread. Each sign-in gets a ticket of its own, and it is cancelled when it has done its work.
    /// </summary>
    public sealed class SteamProof : IDisposable
    {
        /// <summary>So long a ticket may take, and so long it stays good afterwards.</summary>
        public const long PatienceMs = 10_000, LifeMs = 60_000;

        private readonly ISteamUser _user;
        private TaskCompletionSource<string>? _asked;
        private byte[] _ticket = Array.Empty<byte>();
        private uint? _number;
        private long _nowMs;
        private long? _endsAt;

        public SteamProof(ISteamUser user) => _user = user ?? throw new ArgumentNullException(nameof(user));

        public Task<string> GetAsync()
        {
            Drop();
            var asked = _asked = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            _number = _user.RequestTicket(out _ticket);
            return asked.Task;
        }

        /// <param name="nowMs">Milliseconds from any starting point.</param>
        public void Update(long nowMs)
        {
            _nowMs = nowMs;
            _user.Pump();
            while (_user.TryNextTicket(out uint number, out bool isGood))
            {
                if (number != _number || _asked == null) continue;
                var asked = _asked;
                _asked = null;
                _endsAt = _nowMs + LifeMs;
                if (isGood) asked.TrySetResult(SteamProofText.Write(_user.Me, _ticket, _user.Name));
                else asked.TrySetException(new InvalidOperationException("Steam gave no ticket."));
            }
            if (_number == null) return;
            _endsAt ??= _nowMs + PatienceMs;
            if (_nowMs >= _endsAt) Drop();
        }

        public void Dispose() => Drop();

        private void Drop()
        {
            _asked?.TrySetException(new InvalidOperationException("Steam gave no ticket in time."));
            if (_number is uint number) _user.CancelTicket(number);
            Array.Clear(_ticket, 0, _ticket.Length);
            (_asked, _number, _endsAt, _ticket) = (null, null, null, Array.Empty<byte>());
        }
    }

    /// <summary>The proof as one line of text: which kind, the Steam number, the ticket, and what he wants to be called.</summary>
    public static class SteamProofText
    {
        public const int MostTicketBytes = 1024, MostNameBytes = 128;
        private const string Kind = "steam1";

        public static string Write(ulong steamId, byte[] ticket, string name)
        {
            byte[] letters = Encoding.UTF8.GetBytes(name);
            // Cut in the middle of a letter it would be nonsense at the end, and the service cleans that away.
            if (letters.Length > MostNameBytes) Array.Resize(ref letters, MostNameBytes);
            return $"{Kind}.{steamId.ToString(CultureInfo.InvariantCulture)}.{Pack(ticket)}.{Pack(letters)}";
        }

        /// <summary>Reads what anybody may have sent.</summary>
        public static bool TryRead(string proof, out ulong steamId, out byte[] ticket, out string name)
        {
            (steamId, ticket, name) = (0, Array.Empty<byte>(), "");
            string[] parts = proof.Split('.');
            if (parts.Length != 4 || parts[0] != Kind || !ulong.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out steamId) || !SteamId.IsPlayer(steamId)) return false;
            if (!TryUnpack(parts[2], MostTicketBytes, out ticket) || ticket.Length == 0 || !TryUnpack(parts[3], MostNameBytes, out byte[] letters)) return false;
            name = Encoding.UTF8.GetString(letters);
            return true;
        }

        private static string Pack(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static bool TryUnpack(string text, int most, out byte[] bytes)
        {
            bytes = Array.Empty<byte>();
            if (text.Length > most * 4 / 3 + 4) return false;
            var buffer = new byte[most + 4];
            string padded = text.Replace('-', '+').Replace('_', '/').PadRight((text.Length + 3) / 4 * 4, '=');
            if (!Convert.TryFromBase64String(padded, buffer, out int length) || length > most) return false;
            bytes = buffer.AsSpan(0, length).ToArray();
            return true;
        }
    }
}

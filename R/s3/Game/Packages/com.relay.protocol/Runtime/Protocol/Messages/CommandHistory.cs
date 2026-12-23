using System.Collections.Generic;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// The sending side of commands: numbers them and repeats the last two in every packet.
    /// Use a new one for every connection, because sequences start again at 1.
    /// </summary>
    public sealed class CommandHistory
    {
        private readonly ulong _matchId;
        private readonly List<CommandIntent> _recent = new List<CommandIntent>();
        private int _lastSequence;

        public CommandHistory(ulong matchId) => _matchId = matchId;

        /// <summary>
        /// The packet for a new command. It is safe to send the same packet again while the player gives no new
        /// command. That is the only thing that saves the last one if its packet was lost.
        /// </summary>
        public CommandMessage Add(int clientTick, Verb verb, int targetId, int aimXMm, int aimYMm)
        {
            if (_recent.Count == CommandMessage.MaxCommands) _recent.RemoveAt(0);
            _recent.Add(new CommandIntent(++_lastSequence, clientTick, verb, targetId, aimXMm, aimYMm));
            return new CommandMessage(_matchId, _recent);
        }
    }
}

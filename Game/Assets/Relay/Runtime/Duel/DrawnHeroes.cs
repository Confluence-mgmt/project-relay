using System.Collections.Generic;
using Relay.Client;

namespace Relay.Game
{
    /// <summary>
    /// Where every hero is drawn in this frame. The own one goes through <see cref="Own"/> and nowhere else, and the camera, the
    /// bars, the casts and the body all use the answer.
    /// </summary>
    public static class DrawnHeroes
    {
        /// <param name="client">Whose view.</param>
        /// <param name="clock">Of the same match.</param>
        /// <param name="poses">Emptied first.</param>
        public static void At(MatchClient client, ServerClock clock, List<HeroPose> poses)
        {
            Interpolation.At(client.State.Recent, clock.Shown, poses);
            for (int i = 0; i < poses.Count; i++)
                if (poses[i].EntityId == client.HeroId) poses[i] = Own(client, poses[i]);
        }

        /// <summary>The place and facing of the own hero.</summary>
        /// <param name="client">It works out where the hero is by now (<see cref="MatchClient.Own"/>).</param>
        /// <param name="behind">Where the snapshots have it, a little in the past like everybody else. For a client without the rules.</param>
        private static HeroPose Own(MatchClient client, HeroPose behind)
        {
            if (client.Own == null || !client.Own.IsKnown) return behind;
            // Life and death are the server's word, and the newest one: the place is not from the past either.
            bool isAlive = Interpolation.TryFind(client.State.Newest, behind.EntityId, out var newest) && newest.Hp > 0;
            return new HeroPose(behind.EntityId, behind.Team, MapPoint.From(client.Own.Position), Interpolation.Unit(client.Own.Facing), isAlive, behind.IsBlocking);
        }
    }
}

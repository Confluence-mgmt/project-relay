using System.Collections.Generic;
using Relay.Client;

namespace Relay.Game
{
    /// <summary>
    /// Where every hero is drawn in this frame. The own one goes through <see cref="Own"/> and nowhere else, and the camera, the
    /// bars, the casts and the body all use the answer. So prediction (T-030) has one line to change.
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
        /// <param name="client">It will hold the predicted hero.</param>
        /// <param name="behind">Where the snapshots have it, a little in the past like everybody else.</param>
        private static HeroPose Own(MatchClient client, HeroPose behind) => behind;
    }
}

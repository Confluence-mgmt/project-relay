namespace Relay.Game
{
    /// <summary>What a hero can be seen doing besides standing and running. What each one looks like is in the table, see <see cref="MoveDef"/>.</summary>
    public enum Move
    {
        BasicRight,
        BasicLeft,
        Q,
        W,

        /// <summary>What a guard goes over into when it stops a blow, unless it is held on.</summary>
        Block,
        E,
        R,
        Stun,
        Death,
        Victory,
    }

    /// <summary>A bone that draws a ribbon behind it from one tick of a move to another.</summary>
    public readonly struct FootTrail
    {
        public readonly string Bone;
        public readonly float From, To;

        public FootTrail(string bone, float from, float to)
        {
            Bone = bone;
            From = from;
            To = to;
        }
    }

    /// <summary>One entry of [moves] in Tools/effects/jinwoo.toml, where the words are explained: the names of its clips and all that goes with them.</summary>
    public sealed class MoveDef
    {
        public readonly string[] Clips, Ways, Walk;
        public readonly string Hold, Shake, Lower;
        public readonly EffectRow[] Rows, Hit, Last, Parry;
        public readonly float[] Aura, Flames;
        public readonly float Blend, Free;
        public readonly bool Legs, Turns, Stays, Ghosts, Heavy;
        public readonly FootTrail[] Feet;

        public MoveDef(string[] clips, float blend, string[] ways = null, string hold = null, string[] walk = null, string shake = null, string lower = null,
            EffectRow[] rows = null, EffectRow[] hit = null, EffectRow[] last = null, EffectRow[] parry = null, float[] aura = null, float[] flames = null,
            float free = float.PositiveInfinity, bool legs = false, bool turns = false, bool stays = false, bool ghosts = false, bool heavy = false, FootTrail[] feet = null)
        {
            Clips = clips;
            Blend = blend;
            Ways = ways;
            Hold = hold;
            Walk = walk;
            Shake = shake;
            Lower = lower;
            Rows = rows;
            Hit = hit;
            Last = last ?? hit;
            Parry = parry;
            Aura = aura;
            Flames = flames;
            Free = free;
            Legs = legs;
            Turns = turns;
            Stays = stays;
            Ghosts = ghosts;
            Heavy = heavy;
            Feet = feet ?? new FootTrail[0];
        }
    }
}

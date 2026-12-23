using UnityEngine;

namespace Relay.Game
{
    /// <summary>Something small beside each hero in the row above and in the table of all six: the sign of his spec. Whoever knows it draws it.</summary>
    public interface IHeroMarks
    {
        /// <param name="isTable">There is room for more than in the row above.</param>
        void DrawMark(HudPen pen, Rect where, int seat, bool isTable);
    }
}

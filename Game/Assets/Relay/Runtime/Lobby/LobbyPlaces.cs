using System.Collections.Generic;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>What can be on the whole window.</summary>
    public enum LobbyScreen
    {
        Start, Friends, Practice,

        /// <summary>The game makes a room with bots by itself.</summary>
        Preparing,
        Room, Ready, Pick, Loading,

        /// <summary>The match has the window. Nothing of ours is on it.</summary>
        Match, Menu, Result,

        /// <summary>The service does not want him, and only a new try can help.</summary>
        Refused,
    }

    public enum LobbyButton
    {
        None, Friends, Practice, Settings, Quit, Create, Paste, Join, Back, Level, Play, TryAgain, GoBackIn, LeaveOld, Copy, HideCode, Sit, AskSwap, Yes, No, AddBot, FillWithBots, ClearSeat, TakeOut,
        LetBackIn, Start, StillHere, Leave, Ready, NotNow, Hero, Lock, Resume, LeaveMatch, PlayAgain,
    }

    /// <summary>Something to press.</summary>
    public struct LobbySpot
    {
        public LobbyButton Button;

        /// <summary>Which one: a seat, a hero, a level, the number of a player.</summary>
        public int Of;

        /// <summary>For 1080 lines.</summary>
        public Rect Place;

        public string Text;

        /// <summary>The one thing to press on this screen. Enter does it.</summary>
        public bool IsMain;

        /// <summary>It is there and grey. The screen says why.</summary>
        public bool IsOff;

        public bool IsChosen;

        public bool Is(LobbyButton button, int of) => Button == button && Of == of;
    }

    /// <summary>Where everything is, for a window of 1920 to 1080. The picture always has that shape.</summary>
    public static class LobbyPlaces
    {
        public const float Left = 160f, Wide = 1600f, Half = 780f;

        // ---- the start and its two pages: a column on the left, and the map beside it
        public const float Column = 760f, Inset = 100f, ColumnWide = 560f;
        public static Rect Choice(int row) => new Rect(Inset, 372f + row * 92f, ColumnWide, 76f);
        public static readonly Rect Trouble = new Rect(Inset, 800f, ColumnWide, 124f);
        public static readonly Rect Line = new Rect(Inset, 1000f, ColumnWide, 30f);

        // ---- a code
        public static Rect Letter(int i) => new Rect(560f + i * 134f, 118f, 120f, 136f);
        public static Rect Typed(int i) => new Rect(Inset + i * 95f, 560f, 85f, 100f);
        public static readonly Rect HideTyped = new Rect(Inset + 386f, 498f, 174f, 44f);
        public static readonly Rect CodePlate = new Rect(Left, 96f, Wide, 220f);
        public static readonly Rect Copy = new Rect(1430f, 134f, 300f, 60f), Hide = new Rect(1430f, 212f, 300f, 60f);

        // ---- the room
        public static readonly Rect Note = new Rect(Left, 332f, Wide, 60f);
        public static Rect Side(int side) => new Rect(Left + side * (Wide - Half), 408f, Half, 40f);
        public static Rect Seat(int seat) => new Rect(Left + seat / 3 * (Wide - Half), 456f + seat % 3 * 116f, Half, 104f);
        public static readonly Rect Say = new Rect(Left, 812f, Wide, 56f);

        /// <summary>At the end of <see cref="Say"/>, while the service is gone.</summary>
        public static readonly Rect WayOut = new Rect(1514f, 818f, 240f, 44f);
        public static readonly Rect TakenOut = new Rect(Left, 880f, Wide, 48f);
        public static readonly Rect Bots = new Rect(644f, 960f, 440f, 44f);
        public const float Foot = 950f, FootHigh = 64f;

        // ---- the heroes
        public static Rect Card(int hero, int count) => new Rect(960f - (count * 380f + (count - 1) * 24f) / 2f + hero * 404f, 184f, 380f, 520f);
        public static Rect Mate(int row, bool isOwn) => new Rect(isOwn ? 40f : 1580f, 234f + row * 132f, 300f, 116f);
        public static readonly Rect Lock = new Rect(770f, 752f, 380f, 72f);

        // ---- six heroes, both teams
        public static Rect Face(int seat) => new Rect(60f + seat / 3 * 950f + seat % 3 * 290f, 290f, 270f, 420f);

        // ---- over the match
        public static readonly Rect Menu = new Rect(680f, 270f, 560f, 500f), Check = new Rect(560f, 300f, 800f, 440f);

        /// <summary>The button that is nearest in this direction. The same one when there is none.</summary>
        public static int Beside(List<LobbySpot> spots, int from, int x, int y)
        {
            Vector2 at = spots[from].Place.center;
            int found = from;
            float least = float.MaxValue;
            for (int i = 0; i < spots.Count; i++)
            {
                if (i == from || spots[i].IsOff) continue;
                Vector2 to = spots[i].Place.center;
                float ahead = x != 0 ? (to.x - at.x) * x : (to.y - at.y) * y, aside = Mathf.Abs(x != 0 ? to.y - at.y : to.x - at.x);
                if (ahead < 4f || ahead + 2.5f * aside >= least) continue;
                (found, least) = (i, ahead + 2.5f * aside);
            }
            return found;
        }
    }
}

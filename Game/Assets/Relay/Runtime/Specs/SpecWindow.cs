using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The choice at 2:00 and 6:00: two cards above the fight, for 15 seconds. In a fight only their signs and names are left. It also draws the sign of
    /// everybody's spec beside his face, as soon as this player may know it.
    /// </summary>
    public sealed class SpecWindow : IGameWindow, IHeroMarks
    {
        /// <summary>For so long after the cards have come, changed their size, or got or lost 1 and 2, nothing is chosen: the key or the click was meant for something else.</summary>
        public const float DeafSeconds = 0.6f;

        private const float CalmSeconds = 1.5f; // before they get big again
        private const float Top = ScoreBar.Height + 10f, Head = 28f;
        private const float Wide = 436f, Tall = 162f, UpgradeTall = 135f, SmallWide = 236f, SmallTall = 44f, Between = 72f;
        private const float DeadGap = 396f; // the seconds until he is back stand there
        private const float NameWide = 154f; // the longest is Shieldsplitter, 137 in Grenze
        private const float SmallestPixels = 10f; // letters do not get smaller than that, but their places do
        private const float ReadableFrom = 0.65f; // from 1280x720 on; below that the lines of the cards are longer than their places
        private const int LateTicks = 5 * Simulation.TicksPerSecond;

        private readonly ISpecs specs;
        private readonly KeptText seconds = new KeptText(), otherwise = new KeptText(), secret = new KeptText(), press = new KeptText();
        private bool wasOpen, wereKeysTaken;
        private HeroSpec shownFor;
        private float now, changedAt = -10f, foughtAt = -10f;

        public SpecWindow(ISpecs specs) => this.specs = specs;

        /// <summary>What is to be heard of it, usually <see cref="SoundBook.Click"/>. Null, and it is silent.</summary>
        public System.Action<Sound> Heard { get; set; }

        /// <summary>Whether there is something to choose, and he has not yet.</summary>
        public bool IsAsking => !specs.IsOver && specs.Offer is SpecOffer offer && offer.Picked == null && SpecCard.Of(offer.Left) != null;

        /// <summary>Only signs and names: in a fight, while he looks at the table, and in a window where nobody could read the lines.</summary>
        public bool IsSmall { get; private set; }

        /// <summary>The card under the mouse. Null for none.</summary>
        public ChoiceSide? Pointed { get; private set; }

        public void Forget()
        {
            wasOpen = false;
            foughtAt = changedAt = -10f;
            Pointed = null;
        }

        public void Update(Camera view, float seconds)
        {
            now = seconds;
            if (!IsAsking)
            {
                wasOpen = false;
                Pointed = null;
                return;
            }
            HeroSpec left = specs.Offer.Value.Left;
            bool isNew = !wasOpen || left.Spec != shownFor.Spec || left.Upgrade != shownFor.Upgrade;
            if (specs.IsFighting) foughtAt = now;
            bool isReadable = HudPen.FightScaleOf(view) >= ReadableFrom;
            bool isSmall = !isReadable || DuelControls.IsTableHeld() || !specs.IsDead && now - foughtAt < CalmSeconds;
            // When the claim at the Smith ends, a press for the rams may still be on its way to the finger.
            if (isNew || isSmall != IsSmall || specs.AreKeysTaken != wereKeysTaken) changedAt = now;
            (wasOpen, shownFor, IsSmall, wereKeysTaken) = (true, left, isSmall, specs.AreKeysTaken);
        }

        /// <summary>Only a left click on a card is taken away. A right click there is an order as anywhere: he must be able to walk.</summary>
        public void Filter(ref DuelButtons pressed, Camera view)
        {
            Pointed = IsAsking && pressed.HasCursor ? CardAt(view, pressed.Mouse) : null;
            if (!IsAsking) return;
            ChoiceSide? wanted = pressed.LeftClick ? Pointed : null;
            if (!specs.AreKeysTaken)
            {
                if (pressed.Choice is ChoiceSide key) wanted = key;
                pressed.Choice = null;
                pressed.Seat = null;
                pressed.Lane = null;
            }
            if (Pointed != null) pressed.LeftClick = false;
            if (wanted is ChoiceSide side && now - changedAt >= DeafSeconds)
            {
                Heard?.Invoke(Sound.Choose);
                specs.Pick(side);
            }
        }

        public void Draw(HudPen pen, Camera view)
        {
            if (specs.IsOver || !(specs.Offer is SpecOffer offer) || SpecCard.Of(offer.Left) == null) return;
            Rect area = HudPen.Area(view);
            float before = pen.Scale;
            pen.Resize(HudPen.FightScaleOf(view)); // they lie on the fight, beside everything else that does
            if (offer.Picked is ChoiceSide picked) DrawPicked(pen, area, offer, picked);
            else if (IsSmall) DrawSmall(pen, area, offer);
            else DrawCards(pen, area, offer);
            pen.Resize(before);
        }

        /// <summary>The spec in the row above, and in the table the upgrade too.</summary>
        public void DrawMark(HudPen pen, Rect where, int seat, bool isTable)
        {
            HeroSpec known = specs.Of(seat);
            if (SpecCard.Of(known) == null) return;
            var place = new Rect(where.x, where.y, where.height, where.height);
            DrawSign(pen, place, SpecSign.OfSpec(known), Look.Brass);
            if (isTable && known.Upgrade != UpgradeId.None) DrawSign(pen, new Rect(where.xMax - where.height, where.y, where.height, where.height), SpecSign.Of(known), Look.Parchment);
        }

        private static void DrawSign(HudPen pen, Rect where, Texture2D sign, Color color)
        {
            pen.DrawPlate(where, Look.Hollow);
            float edge = where.width * 0.06f;
            pen.Picture(new Rect(where.x + edge, where.y + edge, where.width - 2f * edge, where.height - 2f * edge), sign, color);
        }

        private Rect Place(HudPen pen, Rect area, ChoiceSide side) => Place(area, pen.Scale, side);

        private Rect Place(Rect area, float unit, ChoiceSide side)
        {
            float tall = IsSmall ? SmallTall : specs.Offer?.Left.Upgrade != UpgradeId.None ? UpgradeTall : Tall;
            float wide = IsSmall ? SmallWide - NameWide + Room(NameWide, Look.Name, unit) : Wide, half = (IsSmall ? Between : specs.IsDead ? DeadGap : Look.Gap) / 2f;
            return new Rect(area.center.x + (side == ChoiceSide.Left ? -half - wide : half) * unit, area.y + (IsSmall ? Top : Top + Head + 2f) * unit, wide * unit, tall * unit);
        }

        /// <summary>In a very small window the letters are larger than their place. So they get more of it.</summary>
        private static float Room(float wide, Lettering how, float unit) => wide * Mathf.Max(1f, SmallestPixels / (how.Size * unit));

        private ChoiceSide? CardAt(Camera view, Vector2 mouse)
        {
            Rect area = HudPen.Area(view);
            var at = new Vector2(mouse.x, Screen.height - mouse.y);
            float unit = HudPen.FightScaleOf(view);
            return Place(area, unit, ChoiceSide.Left).Contains(at) ? ChoiceSide.Left : Place(area, unit, ChoiceSide.Right).Contains(at) ? ChoiceSide.Right : (ChoiceSide?)null;
        }

        private void DrawCards(HudPen pen, Rect area, in SpecOffer offer)
        {
            Rect left = Place(pen, area, ChoiceSide.Left), right = Place(pen, area, ChoiceSide.Right);
            Rect head = specs.IsDead ? new Rect(left.xMax + 4f * pen.Scale, area.y + Top * pen.Scale, right.x - left.xMax - 8f * pen.Scale, Head * pen.Scale)
                : new Rect(left.x, area.y + Top * pen.Scale, right.xMax - left.x, Head * pen.Scale);
            pen.DrawPlate(head, Look.Ink);
            float unit = pen.Scale, wide = head.width / unit;
            pen.Put(pen.Place(head, 10f, 0f, wide / 2f, Head), specs.AreKeysTaken ? "Click one" : press.Of(KeyCaps.Round, _ => $"Press {KeyCaps.ShortOf(GameAction.ChooseLeft)} or {KeyCaps.ShortOf(GameAction.ChooseRight)}"), Look.Small, Look.Parchment, TextAnchor.MiddleLeft);
            pen.Put(pen.Place(head, wide / 2f - 10f, 0f, wide / 2f, Head), otherwise.Of(0, SpecCard.Of(offer.Left).Name, (_, name) => $"else {name}"), Look.Small, Look.Quiet, TextAnchor.MiddleRight);
            DrawTime(pen, head, offer.TicksLeft);
            DrawCard(pen, left, offer.Left, KeyCaps.ShortOf(GameAction.ChooseLeft), ChoiceSide.Left);
            DrawCard(pen, right, offer.Right, KeyCaps.ShortOf(GameAction.ChooseRight), ChoiceSide.Right);
        }

        private void DrawTime(HudPen pen, Rect where, int ticksLeft)
        {
            Color color = ticksLeft <= LateTicks ? Look.Red : Look.Brass;
            pen.Put(where, seconds.Of((ticksLeft + Simulation.TicksPerSecond - 1) / Simulation.TicksPerSecond, n => $"{n}"), Look.Number, color);
            pen.Fill(new Rect(where.x, where.yMax - 3f * pen.Scale, where.width * Mathf.Clamp01(ticksLeft / (float)ChoiceClock.WindowTicks), 3f * pen.Scale), color);
        }

        private void DrawCard(HudPen pen, Rect box, HeroSpec what, string key, ChoiceSide side)
        {
            SpecCard card = SpecCard.Of(what);
            DrawGround(pen, box, side);
            DrawSign(pen, pen.Place(box, 10f, 10f, 56f, 56f), SpecSign.Of(what), Look.Brass);
            pen.Put(pen.Place(box, 78f, 12f, 230f, 50f), card.Name, Look.Heading, Look.Parchment, TextAnchor.MiddleLeft);
            DrawKey(pen, pen.Place(box, Wide - 44f, 12f, 32f, 32f), key);
            DrawLine(pen, box, 74f, "Get", card.Get, Look.Life);
            if (card.Against != null)
            {
                DrawLine(pen, box, 101f, "Good for", card.Against, Look.Brass);
                return;
            }
            DrawLine(pen, box, 101f, "Pay", card.Pay, Look.Red);
            DrawLine(pen, box, 128f, "Weak to", card.Weak, Look.Quiet);
        }

        // A mark in colour, a word for those who see no colour, and one line.
        private static void DrawLine(HudPen pen, Rect box, float y, string word, string line, Color color)
        {
            pen.Fill(pen.Place(box, 10f, y + 3f, 4f, 20f), color);
            pen.Put(pen.Place(box, 20f, y, 60f, 26f), word, Look.Caption, Look.Quiet, TextAnchor.MiddleLeft);
            pen.Put(pen.Place(box, 84f, y, Wide - 90f, 26f), line, Look.Caption, Look.Parchment, TextAnchor.MiddleLeft);
        }

        private void DrawSmall(HudPen pen, Rect area, in SpecOffer offer)
        {
            Rect left = Place(pen, area, ChoiceSide.Left), right = Place(pen, area, ChoiceSide.Right);
            var middle = new Rect(left.xMax + 4f * pen.Scale, left.y, right.x - left.xMax - 8f * pen.Scale, left.height);
            pen.DrawPlate(middle, Look.Ink);
            DrawTime(pen, middle, offer.TicksLeft);
            DrawChip(pen, left, offer.Left, KeyCaps.ShortOf(GameAction.ChooseLeft), ChoiceSide.Left);
            DrawChip(pen, right, offer.Right, KeyCaps.ShortOf(GameAction.ChooseRight), ChoiceSide.Right);
        }

        private void DrawChip(HudPen pen, Rect box, HeroSpec what, string key, ChoiceSide side)
        {
            DrawGround(pen, box, side);
            DrawSign(pen, pen.Place(box, 4f, 4f, 36f, 36f), SpecSign.Of(what), Look.Brass);
            pen.Put(pen.Place(box, 48f, 0f, Room(NameWide, Look.Name, pen.Scale), SmallTall), SpecCard.Of(what).Name, Look.Name, Look.Parchment, TextAnchor.MiddleLeft);
            DrawKey(pen, pen.Place(box, SmallWide - NameWide + Room(NameWide, Look.Name, pen.Scale) - 32f, 9f, 26f, 26f), key);
        }

        private void DrawGround(HudPen pen, Rect box, ChoiceSide side)
        {
            bool isPointed = Pointed == side;
            pen.DrawPlate(box, isPointed ? Look.Lit : Look.Ink);
            // They come with a flash of brass, or whoever looks at the fight does not notice them.
            pen.Round(box, isPointed ? Look.Brass : Color.Lerp(Look.Lit, Look.Brass, 1f - Mathf.Clamp01(now - changedAt)), Look.Corner, Look.Line);
        }

        private void DrawKey(HudPen pen, Rect where, string key)
        {
            pen.DrawPlate(where, specs.AreKeysTaken ? Look.Plate : Look.Brass);
            pen.Put(where, key, key.Length > 2 ? Look.Small : Look.Number, specs.AreKeysTaken ? Look.Dim : Look.Hollow);
        }

        private void DrawPicked(HudPen pen, Rect area, in SpecOffer offer, ChoiceSide side)
        {
            HeroSpec what = offer.Of(side);
            float name = Room(NameWide, Look.Name, pen.Scale), when = Room(150f, Look.Small, pen.Scale), wide = 50f + name + when;
            Rect box = pen.Place(area, (area.width / pen.Scale - wide) / 2f, Top, wide, SmallTall);
            pen.DrawPlate(box, Look.Ink);
            DrawSign(pen, pen.Place(box, 4f, 4f, 36f, 36f), SpecSign.Of(what), Look.Brass);
            pen.Put(pen.Place(box, 48f, 0f, name, SmallTall), SpecCard.Of(what).Name, Look.Name, Look.Brass, TextAnchor.MiddleLeft);
            pen.Put(pen.Place(box, wide - 10f - when, 0f, when, SmallTall), secret.Of((offer.TicksLeft + Simulation.TicksPerSecond - 1) / Simulation.TicksPerSecond, n => $"they see it in {n}"), Look.Small, Look.Quiet, TextAnchor.MiddleRight);
        }
    }
}

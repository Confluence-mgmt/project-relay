using System.Collections.Generic;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The writing and the bars on top of the picture. HP comes from <see cref="HeroBar"/> only. There are no cooldown numbers,
    /// because the server does not send any yet, and the game does not make them up.
    /// </summary>
    public sealed class DuelHud
    {
        private const float MessageSeconds = 1.8f, FlashSeconds = 0.35f;
        private const float BarAboveMetres = 2.75f;

        private static readonly string[] Keys = { "Q", "W", "E", "R" };
        private static readonly string[] Names = { "Hundred Fists", "Perfect Counter", "Phantom Step", "Dragon Kick" };

        private readonly float[] pressedAt = { -10f, -10f, -10f, -10f };
        private readonly float[] castAt = { -10f, -10f, -10f, -10f };
        private string message = "";
        private float messageUntil = -10f;
        private GUIStyle text;
        private float scale = 1f;

        public void Say(string line, float seconds = MessageSeconds)
        {
            message = line;
            messageUntil = Time.unscaledTime + seconds;
        }

        /// <summary>A button was pressed. It lights up a little at once.</summary>
        public void Pressed(AbilitySlot slot) => pressedAt[(int)slot] = Time.unscaledTime;

        /// <summary>The server said that the own hero has cast.</summary>
        public void HasCast(AbilitySlot slot) => castAt[(int)slot] = Time.unscaledTime;

        /// <summary>One big line and one below it, for when there is no match.</summary>
        public void DrawTitle(Camera view, string title, string line)
        {
            if (!Prepare(view)) return;
            Panel(view, title, Color.white, line);
        }

        public void Draw(Camera view, DuelSession session, IReadOnlyList<HeroPose> poses, IReadOnlyList<HeroBar> bars)
        {
            if (!Prepare(view)) return;
            MatchClient client = session.Client;
            Team own = DuelInput.TeamOf(client);
            Rect area = Area(view);

            for (int i = 0; i < poses.Count; i++)
                if (HeroBar.TryFind(bars, poses[i].EntityId, out var bar) && bar.Hp > 0) DrawWorldBar(view, poses[i], bar, bar.EntityId == client.HeroId);
            foreach (var note in session.Casts.Notes) DrawNote(view, note, poses, session.Clock.Now);

            var top = new Rect(area.center.x - 330 * scale, area.y + 8 * scale, 660 * scale, 34 * scale);
            Fill(top, new Color(0f, 0f, 0f, 0.55f));
            Write(top, $"You are {DuelText.NameOf(own)}   |   {DuelText.Status(session)}", 20, Color.white);

            DrawButtons(area, client, bars);
            if (Time.unscaledTime < messageUntil)
            {
                var line = new Rect(area.x, area.yMax - 200 * scale, area.width, 34 * scale);
                Write(line, message, 24, Palette.Gold);
            }
            if (client.State.Result is FinishMessage result)
            {
                Color color = result.Outcome == MatchOutcome.BlueWins ? Palette.Blue : result.Outcome == MatchOutcome.RedWins ? Palette.Red : Color.white;
                Panel(view, DuelText.Winner(result), Color.Lerp(color, Color.white, 0.3f), DuelText.Ending(result, own) + "\nPress Enter to play again");
            }
        }

        private void DrawWorldBar(Camera view, in HeroPose hero, in HeroBar bar, bool isOwn)
        {
            Vector2 at = OnScreen(view, hero.Position, BarAboveMetres);
            float width = 96 * scale, height = 13 * scale;
            var frame = new Rect(at.x - width / 2, at.y - height, width, height);
            Fill(new Rect(frame.x - 2, frame.y - 2, frame.width + 4, frame.height + 4), isOwn ? Color.white : Color.black);
            Fill(frame, new Color(0.12f, 0.12f, 0.12f));
            Fill(new Rect(frame.x, frame.y, frame.width * bar.Hp / bar.MaxHp, frame.height), Color.Lerp(Palette.Of(bar.Team), Color.white, 0.2f));
            Write(new Rect(at.x - width, frame.y - 24 * scale, 2 * width, 22 * scale), $"{bar.Hp}", 17, Color.white);
        }

        private void DrawNote(Camera view, in NoteShow note, IReadOnlyList<HeroPose> poses, double now)
        {
            if (!Interpolation.TryFind(poses, note.TargetId, out var hero)) return;
            float age = Mathf.Clamp01((float)(now - note.Tick) / CastBook.NoteTicks);
            Vector2 at = OnScreen(view, hero.Position, BarAboveMetres + 0.9f + 1.4f * age);
            Color color = note.Kind == NoteKind.Blocked ? Palette.Gold : note.Kind == NoteKind.Damage || note.Kind == NoteKind.Executed ? Color.white : Palette.Pale;
            // Beside each other, so a blocked hit and a status can both be read.
            float aside = note.Kind == NoteKind.Status ? 70 * scale : note.Kind == NoteKind.Shield ? -70 * scale : 0f;
            Write(new Rect(at.x - 150 * scale + aside, at.y - 15 * scale, 300 * scale, 30 * scale), note.Text,
                note.Kind == NoteKind.Damage ? 24 : 26, Palette.Faint(color, 1.4f - 1.4f * age));
        }

        private void DrawButtons(Rect area, MatchClient client, IReadOnlyList<HeroBar> bars)
        {
            float size = 118 * scale, gap = 8 * scale, tall = 62 * scale;
            float left = area.center.x - (4 * size + 3 * gap) / 2, y = area.yMax - tall - 38 * scale;
            for (int i = 0; i < Keys.Length; i++)
            {
                var box = new Rect(left + i * (size + gap), y, size, tall);
                float cast = 1f - Mathf.Clamp01((Time.unscaledTime - castAt[i]) / FlashSeconds);
                float press = 1f - Mathf.Clamp01((Time.unscaledTime - pressedAt[i]) / FlashSeconds);
                Fill(box, Color.Lerp(Color.Lerp(new Color(0f, 0f, 0f, 0.65f), new Color(0.35f, 0.35f, 0.4f, 0.8f), press), Palette.Gold, cast));
                Write(new Rect(box.x, box.y + 4 * scale, box.width, 30 * scale), Keys[i], 26, Color.white);
                Write(new Rect(box.x, box.y + 35 * scale, box.width, 22 * scale), Names[i], 14, Palette.Pale);
            }

            var hp = new Rect(left, y - 30 * scale, 4 * size + 3 * gap, 24 * scale);
            Fill(hp, new Color(0f, 0f, 0f, 0.65f));
            if (HeroBar.TryFind(bars, client.HeroId, out var bar))
            {
                Fill(new Rect(hp.x, hp.y, hp.width * bar.Hp / bar.MaxHp, hp.height), new Color(0.2f, 0.65f, 0.25f));
                Write(hp, $"{bar.Hp} / {bar.MaxHp}", 18, Color.white);
            }
            Write(new Rect(area.x, area.yMax - 32 * scale, area.width, 26 * scale),
                "Right click: move or attack    S: stop    H: hold    Q W E R: cast toward the cursor", 16, Color.white);
        }

        private void Panel(Camera view, string title, Color color, string lines)
        {
            Rect area = Area(view);
            var panel = new Rect(area.center.x - 380 * scale, area.center.y - 330 * scale, 760 * scale, 190 * scale);
            Fill(panel, new Color(0f, 0f, 0f, 0.75f));
            Write(new Rect(panel.x, panel.y + 12 * scale, panel.width, 80 * scale), title, 56, color);
            Write(new Rect(panel.x, panel.y + 95 * scale, panel.width, 85 * scale), lines, 24, Color.white);
        }

        // Unity calls OnGUI for more than drawing. False for all the rest.
        private bool Prepare(Camera view)
        {
            if (Event.current.type != EventType.Repaint) return false;
            text ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow, richText = false };
            // Sizes are for 1080 lines. A half-screen window gets smaller ones, but not so small that they cannot be read.
            scale = Mathf.Max(0.62f, view.pixelRect.height / 1080f);
            return true;
        }

        private void Write(Rect where, string what, int size, Color color)
        {
            text.fontSize = Mathf.Max(11, Mathf.RoundToInt(size * scale));
            text.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.8f);
            text.Draw(new Rect(where.x + 1, where.y + 1, where.width, where.height), what, false, false, false, false);
            text.normal.textColor = color;
            text.Draw(where, what, false, false, false, false);
        }

        private static void Fill(Rect where, Color color) =>
            GUI.DrawTexture(where, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);

        // GUI counts from the top of the window, the camera from the bottom.
        private static Rect Area(Camera view)
        {
            Rect area = view.pixelRect;
            return new Rect(area.x, Screen.height - area.yMax, area.width, area.height);
        }

        private static Vector2 OnScreen(Camera view, MapPoint map, float height)
        {
            Vector3 at = view.WorldToScreenPoint(new Vector3(map.X, height, map.Y));
            return new Vector2(at.x, Screen.height - at.y);
        }
    }
}

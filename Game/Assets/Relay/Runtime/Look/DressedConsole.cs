using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The console of docs/design/SCREEN.md in a running match: it reads what <see cref="FightConsole"/> reads, turns it into a <see cref="ConsoleState"/> and hands that to
    /// <see cref="ConsolePainter"/>. What the match does not say yet stays empty: his stats, items, the sign of his spec and its layers.
    /// </summary>
    public sealed class DressedConsole
    {
        /// <summary>From the lower edge up to where the signs over it end, at the size of the drawing.</summary>
        public const float Tall = 224f;

        private const float SmallestScale = 0.75f; // smaller letters cannot be read, SCREEN.md "Window sizes"
        private const float LossPerSecond = 0.5f; // of all his life, so long the white part stays

        private readonly PartPen pen;
        private readonly ConsolePainter painter;
        private readonly KeptText life = new KeptText(), level = new KeptText(), gold = new KeptText();
        private readonly KeptText[] waits = KeptText.Many(AbilitySlots.Count), opens = KeptText.Many(AbilitySlots.Count);
        private readonly Part[] abilities = new Part[AbilitySlots.Count];
        private HeroDef kit;
        private string face;

        public DressedConsole(PartPen pen)
        {
            this.pen = pen;
            painter = new ConsolePainter(pen.Book);
        }

        /// <summary>What is shown now.</summary>
        public ConsoleState State { get; } = new ConsoleState();

        /// <summary>For one at 1080 lines. In a small window it is larger than the rest, and still beside the small map.</summary>
        public static float ScaleOf(Rect area)
        {
            float one = area.height / 1080f;
            return Mathf.Max(one, Mathf.Min(SmallestScale, 1.125f * one));
        }

        public void Forget() => State.WasHp = 0f;

        /// <param name="pressed">From 1 down to 0 for each button, since it was pressed or the server said that it was cast.</param>
        /// <param name="justReady">The same, since its cooldown ended.</param>
        public void Draw(Rect area, DuelSession session, IReadOnlyList<HeroBar> bars, MatchPanel panel, float[] pressed, float[] justReady)
        {
            Read(session, bars, panel, pressed, justReady);
            pen.Begin(ScaleOf(area));
            painter.Draw(pen, area, State);
            pen.End(Screen.width, Screen.height);
        }

        private void Read(DuelSession session, IReadOnlyList<HeroBar> bars, MatchPanel panel, float[] pressed, float[] justReady)
        {
            int id = session.Client.HeroId;
            ReadHero(session, id);
            bool isThere = HeroBar.TryFind(bars, id, out HeroBar bar);
            (State.Hp, State.MaxHp, State.Shield) = isThere ? (bar.Hp, bar.MaxHp, session.Own.Shield) : (0f, 0f, 0f);
            // Only what a hit took is white. What he gets back is there at once.
            State.WasHp = Mathf.Min(State.MaxHp, Mathf.Max(State.Hp, State.WasHp - LossPerSecond * State.MaxHp * Time.unscaledDeltaTime));
            State.Life = isThere ? life.Of((bar.Hp * 100_000L + bar.MaxHp) * 100_000L + session.Own.Shield, n => FightConsole.LifeLine(n)) : null;
            State.IsDead = isThere && bar.Hp <= 0 || panel.IsMatch && panel.OwnReturn.HasValue;

            bool isMatch = panel.IsMatch;
            State.Level = isMatch ? level.Of(panel.Level, n => $"{n}") : null;
            State.LevelPart = isMatch ? panel.LevelPart : 0f;
            State.Gold = isMatch ? gold.Of(panel.Gold, n => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)) : null;
            State.IsHomeShown = isMatch;

            for (int i = 0; i < AbilitySlots.Count; i++)
            {
                if (i >= session.Own.Buttons.Count)
                {
                    State.Buttons[i] = new ConsoleButton { Icon = abilities[i], State = ButtonState.Missing };
                    continue;
                }
                SkillButton button = session.Own.Buttons[i];
                ButtonState state = StateOf(button);
                State.Buttons[i] = new ConsoleButton
                {
                    Icon = abilities[i], State = state, IsRunning = button.IsRunning || session.Next == (AbilitySlot)i, WaitPart = button.WaitPart,
                    Wait = state == ButtonState.Waiting ? waits[i].Of(DuelText.Tenths(button.WaitSeconds), n => DuelText.WaitOf(n)) : null,
                    Opens = state == ButtonState.Locked ? opens[i].Of(button.FromLevel, n => $"Level {n}") : null,
                    Charges = button.Charges, MaxCharges = state == ButtonState.Ready || state == ButtonState.Held ? button.MaxCharges : 0, Pressed = pressed[i], JustReady = justReady[i],
                };
            }
        }

        public static ButtonState StateOf(in SkillButton button) => button.IsLocked ? ButtonState.Locked : button.IsMissing ? ButtonState.Missing : !button.IsReady ? ButtonState.Waiting : button.IsHeld ? ButtonState.Held : ButtonState.Ready;

        // The names of the pictures are only put together when it is another hero. One without a picture has his letters, and so has every button.
        private void ReadHero(DuelSession session, int id)
        {
            string name = session.Who.IsKnown ? session.Who.HeroOf(id - EntityIds.FirstHero) : null;
            if (!ReferenceEquals(name, face))
            {
                face = name;
                State.Portrait = name == null ? null : pen.Book.Find("portrait-" + name.ToLowerInvariant());
                State.Letter = name == null ? null : HeroKit.LetterOf(name);
            }
            if (ReferenceEquals(session.Own.Kit, kit)) return;
            kit = session.Own.Kit;
            string of = "ability-" + HeroKit.KindOf(kit).ToString().ToLowerInvariant() + "-";
            for (int i = 0; i < abilities.Length; i++) abilities[i] = pen.Book.Find(of + ((AbilitySlot)i).ToString().ToLowerInvariant());
        }

        public void Destroy() => pen.Destroy();
    }
}

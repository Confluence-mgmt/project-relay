using System;
using System.Text;
using Relay.Game;
using UnityEngine;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>A window with nothing but the new pen on it.</summary>
    internal sealed class PenStage : MonoBehaviour
    {
        public Action<PartPen> Paint { get; set; }
        public PartPen Pen { get; private set; }

        public static PenStage Open(Action<PartPen> paint)
        {
            var stage = new GameObject("Stage").AddComponent<PenStage>();
            stage.Pen = PartPen.Load();
            stage.Paint = paint;
            Engine.Frame();
            return stage;
        }

        /// <summary>The fight of the drawing, number for number.</summary>
        public static ConsoleState Fight(PartBook book)
        {
            var state = new ConsoleState
            {
                Portrait = book.Of("portrait-jinwoo"), Spec = book.Of("spec-iron_body"), SpecCount = "7", Level = "9", LevelPart = 0.62f, Hp = 787, MaxHp = 1270, WasHp = 914, Life = "787 / 1270", Regen = "+1",
                Layers = 7, MostLayers = 10, LayerText = "Iron Body  7 / 10", Gold = "1,890", SignCount = 2,
            };
            string[] stats = { "148", "0", "68", "49", "1.12", "14", "0%", "5.9" };
            for (int i = 0; i < stats.Length; i++) (state.StatTexts[i], state.IsStatUp[i]) = (stats[i], i == 0 || i == 2 || i == 3);
            state.Buttons[0] = new ConsoleButton { Icon = book.Of("ability-jinwoo-q"), State = ButtonState.Waiting, WaitPart = 0.45f, Wait = "3" };
            state.Buttons[1] = new ConsoleButton { Icon = book.Of("ability-jinwoo-w"), State = ButtonState.Ready };
            state.Buttons[2] = new ConsoleButton { Icon = book.Of("ability-jinwoo-e"), State = ButtonState.Ready, Charges = 1, MaxCharges = 2 };
            state.Buttons[3] = new ConsoleButton { Icon = book.Of("ability-jinwoo-r"), State = ButtonState.Waiting, WaitPart = 0.985f, Wait = "54" };
            state.Bag[0] = new ConsoleItem { Icon = book.Of("icon-iron_soles") };
            state.Bag[1] = new ConsoleItem { Icon = book.Of("icon-unfallen_sash"), WaitPart = 0.57f, Wait = "34" };
            state.Bag[2] = new ConsoleItem { Icon = book.Of("icon-nettle_mail") };
            state.Bag[3] = new ConsoleItem { Icon = book.Of("icon-grudgebearer"), Count = "4" };
            state.Bag[4] = new ConsoleItem { Icon = book.Of("icon-hushcloak"), WaitPart = 0.2f, Wait = "2" };
            state.Bag[5] = new ConsoleItem { Icon = book.Of("icon-heart_stone") };
            state.Signs[0] = new ConsoleSign { Icon = book.Of("icon-grudgebearer"), TimePart = 0.7f, Text = "4", IsGood = true };
            state.Signs[1] = new ConsoleSign { Icon = book.Of("icon-rustfang"), TimePart = 0.4f, Text = "2" };
            return state;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Paint == null) return;
            Pen.Begin(Screen.height / 1080f);
            Paint(Pen);
            Pen.End(Screen.width, Screen.height);
        }

        private void OnDestroy() => Pen.Destroy();
    }
}

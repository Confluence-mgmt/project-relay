using System;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>The shop as one of <see cref="DuelScreen.Windows"/>. It is there as long as there is anything to buy.</summary>
    public sealed class ShopScreen : IGameWindow
    {
        private readonly Func<IShop> shopNow;
        private readonly ShopControls controls = new ShopControls();
        private IShop shop;
        private float now;

        /// <param name="shopNow">What the player can buy from. Null in a duel, and before and after a match.</param>
        public ShopScreen(Func<IShop> shopNow) => this.shopNow = shopNow;

        public ShopWindow Window { get; } = new ShopWindow();

        public void Update(Camera view, float now)
        {
            this.now = now;
            IShop before = shop;
            shop = shopNow();
            if (shop != before) Window.Forget();
        }

        /// <summary>Everything happens here and not in Update: only now it is known what the windows above have left.</summary>
        public void Filter(ref DuelButtons pressed, Camera view)
        {
            ShopButtons read = ShopControls.Left(controls.Read(Window.IsTyping), pressed); // read on every frame, see there
            if (shop == null) return;
            Window.IsAside = pressed.HasKeys && DuelControls.IsTableHeld();
            Window.Update(shop, read, view, now);
            if (Window.IsTyping || Window.IsDeaf) DuelControls.Type();
            Window.Filter(ref pressed, view);
        }

        public void Draw(HudPen pen, Camera view)
        {
            if (shop != null) Window.Draw(pen, view, shop);
        }

        /// <summary>The server did not do what was asked for here.</summary>
        public void Refused(Relay.Sim.ShopRefusal why)
        {
            if (shop != null) Window.Refused(shop, why, now);
        }

        public void Forget() => Window.Forget();
    }
}

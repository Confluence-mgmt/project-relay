namespace Relay.Game
{
    /// <summary>A line that ends with an ellipsis when its place is too short. It is only measured again when the text or the size of the window is another.</summary>
    public sealed class ShortText
    {
        private string from, text;
        private float scale;

        /// <param name="what">It is enough that it is the same object: a name that changes is another one.</param>
        /// <param name="wide">For 1080 lines, and always the same.</param>
        public string Of(HudPen pen, string what, Lettering how, float wide)
        {
            if (ReferenceEquals(what, from) && pen.Scale == scale) return text;
            (from, scale) = (what, pen.Scale);
            return text = pen.Shorten(what, how, wide);
        }

        public static ShortText[] Many(int count)
        {
            var many = new ShortText[count];
            for (int i = 0; i < count; i++) many[i] = new ShortText();
            return many;
        }
    }
}

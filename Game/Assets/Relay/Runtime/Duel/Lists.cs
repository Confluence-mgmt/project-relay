using System;
using System.Collections.Generic;

namespace Relay.Game
{
    public static class Lists
    {
        /// <summary>
        /// As <see cref="List{T}.RemoveAll"/>, for what runs on every frame: a lambda that uses something from outside is a new object each time, and this
        /// one gets it handed in. Write it with "static", then the compiler watches over it.
        /// </summary>
        public static void RemoveWhere<T, TWith>(this List<T> list, TWith with, Func<T, TWith, bool> isGone)
        {
            int kept = 0;
            for (int i = 0; i < list.Count; i++)
                if (!isGone(list[i], with)) list[kept++] = list[i];
            if (kept < list.Count) list.RemoveRange(kept, list.Count - kept);
        }
    }
}

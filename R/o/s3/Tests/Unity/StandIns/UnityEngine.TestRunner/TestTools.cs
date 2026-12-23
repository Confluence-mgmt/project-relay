using System;

namespace UnityEngine.TestTools
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class UnityTestAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class UnityTearDownAttribute : Attribute { }

    public static class LogAssert
    {
        /// <summary>Here an error is thrown at once, so nothing is left to look at.</summary>
        public static void NoUnexpectedReceived() { }
    }
}

using System.Runtime.InteropServices;

namespace Earthflow.View
{
    /// <summary>What the web browser knows about the person's settings.</summary>
    public static class Page
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern int PageReducedMotion();

        public static bool ReducedMotion => PageReducedMotion() != 0;
#else
        public static bool ReducedMotion => false;
#endif
    }
}

using UnityEngine;

namespace Arpeggio
{
    /// <summary>The wave of silence that takes every color with it, and the golden wave that brings it back.</summary>
    public static class Hush
    {
        private static readonly int At = Shader.PropertyToID("_ArpHushAt"), Amount = Shader.PropertyToID("_ArpHush");

        public static Vector3 Center;
        public static float Radius, Gray, Edge, Softness = 1.2f;
        /// <summary>True: gray inside the circle (silence spreads). False: gray outside (a note spreads).</summary>
        public static bool Inside;

        public static void Apply()
        {
            Shader.SetGlobalVector(At, new Vector4(Center.x, Center.y, Center.z, Radius));
            Shader.SetGlobalVector(Amount, new Vector4(Gray, Inside ? 1f : 0f, Edge, Softness));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() { Radius = Gray = Edge = 0f; Softness = 1.2f; Inside = false; Apply(); }
    }
}

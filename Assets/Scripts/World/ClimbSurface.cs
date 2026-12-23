using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Something a cat can climb: a wall seen from one side, or a pole that can be held from both.
    /// The object's own position is the foot of it. Tall bamboo sways, and the cat sways along.
    /// </summary>
    public class ClimbSurface : MonoBehaviour
    {
        public static readonly List<ClimbSurface> All = new List<ClimbSurface>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetAll() => All.Clear();

        [SerializeField] private float height = 8f;
        [SerializeField] private int side;          // -1: the cat hangs on the left of a wall, 1: on the right, 0: a pole
        [SerializeField] private bool ledge = true; // the top can be climbed onto
        [SerializeField] private float sway;        // metres at the top
        [SerializeField] private float phase;
        [SerializeField] private Transform bends;

        public int Side => side;
        public bool Ledge => ledge && side != 0;
        public float Bottom => transform.position.y;
        public float Top => transform.position.y + height;
        public float Reach => side == 0 ? 0.42f : 0.55f;

        public void Configure(float tall, int hangSide, bool climbOver, float swing = 0f, float at = 0f, Transform visual = null)
        {
            height = tall; side = hangSide; ledge = climbOver; sway = swing; phase = at; bends = visual;
        }

        /// <summary>Where the surface is at this height, now.</summary>
        public float X(float y)
        {
            float x = transform.position.x; if (sway <= 0f) return x;
            float k = Mathf.Clamp01((y - Bottom) / height); return x + Lean() * k * height;
        }

        private float Lean() => Mathf.Sin(Time.time * 1.15f + phase) * sway / height;
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);
        private void Update() { if (sway > 0f && bends != null) bends.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan(Lean()) * Mathf.Rad2Deg); }
    }
}

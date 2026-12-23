using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>Everything the cat can stand on, in walking order. Used by the world map.</summary>
    public class ValleyRoute : MonoBehaviour
    {
        public enum Kind { Ground, Roof, Boat, Raft, Pad, Stone }

        [Serializable]
        public struct Step
        {
            public float x0, x1, y0, y1;
            public Kind kind;
            public SanctuaryZone zone;
        }

        public List<Step> steps = new List<Step>();
    }
}

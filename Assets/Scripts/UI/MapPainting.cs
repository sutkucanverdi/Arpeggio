using System;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>Where things are on the map, and the colors of its regions. The painting itself is made by MapBaker.</summary>
    public static class MapPainting
    {
        [Serializable]
        public struct WaterSpan { public float x0, x1, y; }

        public const float OriginX = 458f, OriginY = 34f, Scale = 6.6f;
        /// <summary>Where the summit scene sits on the map of the valley.</summary>
        public static readonly Vector2 Summit = new Vector2(950f, 95.6f);

        // Indexed by SanctuaryZone: the wash behind each region.
        public static readonly Color[] Wash =
        {
            new Color(0.90f, 0.42f, 0.46f), new Color(0.36f, 0.36f, 0.72f), new Color(0.16f, 0.56f, 0.58f),
            new Color(0.40f, 0.58f, 0.24f), new Color(0.62f, 0.40f, 0.78f), new Color(0.42f, 0.38f, 0.74f), new Color(0.44f, 0.42f, 0.70f),
            new Color(0.96f, 0.50f, 0.62f), new Color(0.92f, 0.50f, 0.24f), new Color(0.20f, 0.28f, 0.66f), new Color(0.52f, 0.70f, 0.26f), new Color(0.40f, 0.44f, 0.78f)
        };

        public static Vector2 ToMap(float worldX, float worldY) => new Vector2((worldX - OriginX) * Scale, (worldY - OriginY) * Scale);
    }
}

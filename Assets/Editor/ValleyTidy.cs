using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>
    /// Trees, stones and crystals are scattered by chance; springs, gates and bells are not.
    /// When both ask for the same place, the scattered thing steps back, and if it cannot, it goes.
    /// </summary>
    public static partial class ArpeggioSceneBuilder
    {
        private static readonly List<(GameObject go, float back)> _scatter = new List<(GameObject, float)>();

        /// <summary>Remembers everything that was put into the world since a moment ago.</summary>
        private static void Scattered(int from, float back)
        {
            for (int i = from; i < _valley.childCount; i++) { var g = _valley.GetChild(i).gameObject; if (g.GetComponent<MeshRenderer>() != null) _scatter.Add((g, back)); }
        }

        private static Bounds Whole(GameObject g)
        {
            var rs = g.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name != "Beam").ToArray(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        private static bool Cuts(Bounds a, Bounds b, float air) => Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x) > -air && Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y) > -air * 0.5f && Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z) > -air;

        private static void Tidy(Transform root)
        {
            string[] names = { "Torii", "StoneLantern", "Post", "LanternPost", "BellFrame", "GoldenBell", "Lanterns_", "Boat", "SanctumPortal", "SanctumGate", "Deck", "BeatStep", "WindDrum", "Instrument", "GoldenString", "Pier", "House", "WindBarricade", "DrumStand", "DrumStone", "MokkinBoard" };
            var keys = new List<Bounds>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                bool known = t.GetComponent<SpiritSaveWell>() || t.GetComponent<AbilityShrine>() || t.GetComponent<ClimbSurface>() || t.GetComponent<Villager>() || t.GetComponent<EchoCrystal>() || t.GetComponent<RollingDrum>() || t.GetComponent<MokkinBridge>() || t.GetComponent<HeartBell>() || t.GetComponent<VoiceBell>() || t.GetComponent<SleepingKitten>() || t.GetComponent<SongStone>() || t.GetComponent<SongLetter>() || t.GetComponent<SleepingLantern>();
                if (!known && !names.Any(n => t.name.StartsWith(n)) || t.position.z > 4.5f || t.GetComponentsInChildren<MeshRenderer>(true).Length == 0 || _scatter.Any(s => s.go == t.gameObject)) continue;
                var b = Whole(t.gameObject); if (t.GetComponent<ClimbSurface>() is ClimbSurface c && c.Side == 0) b = new Bounds(new Vector3(t.position.x, b.center.y, 0f), new Vector3(1f, b.size.y, 1.2f)); keys.Add(b);
            }
            int moved = 0, gone = 0; var all = _scatter.Where(s => s.go != null).ToList();
            foreach (var (go, back) in all)
            {
                Bounds Body()
                {
                    var b = go.GetComponent<MeshRenderer>().bounds; if (go.name != "Tree" && go.name != "Bamboo") return b;
                    var p = go.transform.position; float s = go.transform.localScale.x; return new Bounds(p + new Vector3(0f, b.size.y * 0.5f, 0f), new Vector3(1.5f * s + 0.8f, b.size.y, 1.2f * s)); // the trunk; leaves may hang behind things
                }
                bool Bad() { var b = Body(); foreach (var k in keys) if (Cuts(b, k, 0.12f)) return true; return false; }
                if (!Bad()) continue; bool ok = false; var from = go.transform.position;
                for (float dz = 0.6f; !ok && back > 0f && from.z + dz < back; dz += 0.6f) { go.transform.position = from + new Vector3(0f, back > 4f ? dz * 0.13f : 0f, dz); ok = !Bad(); }
                if (ok) moved++; else { Object.DestroyImmediate(go); gone++; }
            }
            _scatter.Clear(); Debug.Log($"[ArpeggioSceneBuilder] Tidy: {all.Count} scattered, {moved} stepped back, {gone} removed");
        }
    }
}

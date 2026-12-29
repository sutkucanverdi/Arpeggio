using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>
    /// The last look over a finished place. Compares the real triangles of everything in it. Whatever is only scenery
    /// steps aside until it cuts through nothing, and leaves if there is no room. Things may still stand on the ground.
    /// </summary>
    public static partial class ArpeggioSceneBuilder
    {
        private class Shape
        {
            public Vector3[] v; public int[] t; public Bounds b;
            public Shape(List<Vector3> verts, List<int> tris) { v = verts.ToArray(); t = tris.ToArray(); b = new Bounds(v[0], Vector3.zero); foreach (var p in v) b.Encapsulate(p); }
        }

        private class Thing
        {
            public Transform at; public string name; public Shape hard, leaf; public Bounds b; public bool loose, mass, ground, gone; public float size;
            public void Fit() { b = hard != null ? hard.b : leaf.b; if (hard != null && leaf != null) b.Encapsulate(leaf.b); size = b.size.y; }
        }

        private static readonly string[] _air = { "Mist", "Water", "Hazard", "Lamp", "Hint", "WindColumn", "Ghost", "Beam", "Pool", "Wall", "SilenceWall", "SongGate", "DoGuide", "EchoTrail" };
        private static readonly string[] _earth = { "Land_", "EchoCaves", "MoonWall", "ElderTrunk", "Bough", "Pier" };
        private static readonly string[] _plants = { "Tree", "Bamboo", "Bush_", "Mushrooms_", "EchoCluster_", "Dripstone_", "Cloud_", "FarBoat", "FarHouse" };
        private static readonly Dictionary<Mesh, (Vector3[] v, int[] t)> _drawn = new Dictionary<Mesh, (Vector3[], int[])>();

        private static bool Starts(string n, string[] list) { foreach (var s in list) if (n.StartsWith(s, StringComparison.Ordinal)) return true; return false; }

        private static Thing Read(Transform t)
        {
            if (Starts(t.name, _air)) return null;
            var thing = new Thing { at = t, name = t.name }; List<Vector3> hv = new List<Vector3>(), lv = new List<Vector3>(); List<int> ht = new List<int>(), lt = new List<int>();
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>(); if (r == null || !r.enabled || mf.sharedMesh == null || r.sharedMaterial == null || r.sharedMaterial.renderQueue >= 2900 || mf.name.StartsWith("Grass") || mf.transform != t && Starts(mf.name, _air)) continue;
                bool soft = mf.name.Contains("eaves"); var vs = soft ? lv : hv; var ts = soft ? lt : ht; int o = vs.Count; var m = mf.transform.localToWorldMatrix;
                if (!_drawn.TryGetValue(mf.sharedMesh, out var d)) _drawn[mf.sharedMesh] = d = (mf.sharedMesh.vertices, mf.sharedMesh.triangles);
                foreach (var p in d.v) vs.Add(m.MultiplyPoint3x4(p)); foreach (int i in d.t) ts.Add(i + o);
            }
            if (ht.Count > 0) thing.hard = new Shape(hv, ht); if (lt.Count > 0) thing.leaf = new Shape(lv, lt); if (thing.hard == null && thing.leaf == null) return null; thing.Fit();
            float z = t.position.z; string n = t.name; bool rock = n == "Rock";
            thing.mass = rock && thing.size > 8f; thing.ground = Starts(n, _earth) || thing.mass;
            thing.loose = rock && !thing.mass || Starts(n, _plants) && !n.EndsWith("eaves") || z > 6f && (n.StartsWith("Pagoda_") || n.StartsWith("House_") || n.StartsWith("Lanterns_")) || n == "Boat" && t.GetComponent<SwayingBoat>() is SwayingBoat sb && z > 4f;
            return thing;
        }

        private static int Turn(Thing a) => !a.loose ? 0 : a.name.StartsWith("Pagoda") ? 1 : a.name.Contains("House") ? 2 : a.name == "Tree" ? 3 : a.name == "Bamboo" ? 4 : a.name == "Rock" ? 5 : a.name.Contains("Boat") ? 6 : a.name.StartsWith("Lanterns") ? 7 : a.name.StartsWith("Cloud") ? 8 : a.name.StartsWith("Bush") ? 9 : 10;

        /// <summary>May the scenery a touch b like this? lo and hi are how far up on a the touch begins and ends, 0..1.</summary>
        private static bool Fine(Thing a, bool leafA, Thing b, bool leafB, float lo, float hi)
        {
            if (leafA && leafB) return true; string n = a.name, m = b.name; float up = hi * a.size;
            if (n.StartsWith("Dripstone")) return b.ground;
            if (n.StartsWith("Cloud")) return m.StartsWith("Cloud") || b.mass && a.b.center.z > 6f;
            if (n.StartsWith("Bush") && m.StartsWith("Bush")) return true;
            if (n == "Bamboo" && leafA && m == "Bamboo" || n == "Bamboo" && leafB && m == "Bamboo") return true; // a grove
            if (!b.ground || leafA) return false;
            if (n == "Rock") return true;
            if (n.StartsWith("Bush")) return hi < 0.55f;
            if (n.StartsWith("Mushrooms") || n.StartsWith("EchoCluster")) return hi < 0.42f;
            if (n.StartsWith("Pagoda") || n.Contains("House")) return hi < 0.22f;
            return up < Mathf.Max(0.8f, 0.10f * a.size);
        }

        private static bool Clear(Thing a, List<Thing> placed, float air)
        {
            var box = a.b; box.Expand(air); var near = new List<Thing>(); foreach (var p in placed) if (p != a && p.b.Intersects(box)) near.Add(p); if (near.Count == 0) return true;
            int bad = 0;
            Parallel.ForEach(near, (p, state) =>
            {
                foreach (bool la in new[] { false, true }) foreach (bool lb in new[] { false, true })
                {
                    var x = la ? a.leaf : a.hard; var y = lb ? p.leaf : p.hard; if (x == null || y == null || Fine(a, la, p, lb, 0f, 0f) && Fine(a, la, p, lb, 0f, 1f)) continue;
                    if (Touch(x, y, out float lo, out float hi) && !Fine(a, la, p, lb, (lo - a.b.min.y) / a.size, (hi - a.b.min.y) / a.size)) { System.Threading.Interlocked.Increment(ref bad); state.Stop(); return; }
                }
            });
            return bad == 0;
        }

        private static List<int> Part(Shape q, Vector3 lo, Vector3 hi)
        {
            var r = new List<int>(); var v = q.v; var t = q.t;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                if (a.x < lo.x && b.x < lo.x && c.x < lo.x || a.x > hi.x && b.x > hi.x && c.x > hi.x || a.y < lo.y && b.y < lo.y && c.y < lo.y || a.y > hi.y && b.y > hi.y && c.y > hi.y || a.z < lo.z && b.z < lo.z && c.z < lo.z || a.z > hi.z && b.z > hi.z && c.z > hi.z) continue; r.Add(i);
            }
            return r;
        }

        /// <summary>Do two shapes cut each other? low and high: between which heights.</summary>
        private static bool Touch(Shape a, Shape b, out float low, out float high)
        {
            low = float.MaxValue; high = float.MinValue; if (!a.b.Intersects(b.b)) return false;
            Vector3 lo = Vector3.Max(a.b.min, b.b.min) - Vector3.one * 0.001f, hi = Vector3.Min(a.b.max, b.b.max) + Vector3.one * 0.001f; var pa = Part(a, lo, hi); if (pa.Count == 0) return false; var pb = Part(b, lo, hi); if (pb.Count == 0) return false;
            var s = hi - lo; float cell = Mathf.Max(0.12f, Mathf.Max(s.x, Mathf.Max(s.y, s.z)) / 28f); var grid = new Dictionary<long, List<int>>();
            void Cells(Shape q, int i, Action<long> f)
            {
                Vector3 x = q.v[q.t[i]], y = q.v[q.t[i + 1]], z = q.v[q.t[i + 2]]; Vector3 mn = Vector3.Max(lo, Vector3.Min(x, Vector3.Min(y, z))) - lo, mx = Vector3.Min(hi, Vector3.Max(x, Vector3.Max(y, z))) - lo;
                for (int c = (int)(mn.x / cell); c <= (int)(mx.x / cell); c++) for (int d = (int)(mn.y / cell); d <= (int)(mx.y / cell); d++) for (int e = (int)(mn.z / cell); e <= (int)(mx.z / cell); e++) f(c * 1000003L + d * 1009L + e);
            }
            foreach (int i in pb) Cells(b, i, c => { if (!grid.TryGetValue(c, out var l)) grid[c] = l = new List<int>(); l.Add(i); });
            int n = 0; float l0 = low, h0 = high; var seen = new HashSet<long>();
            foreach (int i in pa) Cells(a, i, c =>
            {
                if (!grid.TryGetValue(c, out var l)) return;
                foreach (int j in l)
                {
                    if (!seen.Add((long)i << 32 | (uint)j)) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        if (Pierce(a.v[a.t[i + k]], a.v[a.t[i + (k + 1) % 3]], b, j, out float y)) { n++; l0 = Mathf.Min(l0, y); h0 = Mathf.Max(h0, y); }
                        if (Pierce(b.v[b.t[j + k]], b.v[b.t[j + (k + 1) % 3]], a, i, out y)) { n++; l0 = Mathf.Min(l0, y); h0 = Mathf.Max(h0, y); }
                    }
                }
            });
            low = l0; high = h0; return n > 1;
        }

        private static bool Pierce(Vector3 p, Vector3 q, Shape s, int i, out float y)
        {
            y = 0f; Vector3 a = s.v[s.t[i]], e = s.v[s.t[i + 1]] - a, f = s.v[s.t[i + 2]] - a, d = q - p, h = Vector3.Cross(d, f); float det = Vector3.Dot(e, h); if (det > -1e-9f && det < 1e-9f) return false;
            float inv = 1f / det; var w = p - a; float u = Vector3.Dot(w, h) * inv; if (u < 0f || u > 1f) return false; var g = Vector3.Cross(w, e); float v = Vector3.Dot(d, g) * inv; if (v < 0f || u + v > 1f) return false; float t = Vector3.Dot(f, g) * inv; if (t < 0f || t > 1f) return false; y = p.y + d.y * t; return true;
        }

        /// <summary>The highest ground at x, z that lies between two heights.</summary>
        private static float GroundUnder(List<Thing> earth, Thing me, float x, float z, float top, float bottom)
        {
            float best = float.NaN; var o = new Vector3(x, top, z); var down = new Vector3(x, bottom, z);
            foreach (var g in earth)
            {
                if (g == me || g.gone || g.hard == null || x < g.b.min.x || x > g.b.max.x || z < g.b.min.z || z > g.b.max.z) continue; var s = g.hard;
                for (int i = 0; i < s.t.Length; i += 3) { Vector3 a = s.v[s.t[i]], b = s.v[s.t[i + 1]], c = s.v[s.t[i + 2]]; if (a.x < x && b.x < x && c.x < x || a.x > x && b.x > x && c.x > x || a.z < z && b.z < z && c.z < z || a.z > z && b.z > z && c.z > z) continue; if (Pierce(o, down, s, i, out float y) && (float.IsNaN(best) || y > best)) best = y; }
            }
            return best;
        }

        /// <summary>Every bamboo stalk stands on something. Where a clump hangs over an edge, the stalks out there go; where the ground only drops a little, their feet follow it down.</summary>
        private static void RootBamboo(Transform root)
        {
            var clumps = new List<Transform>(); var earth = new List<Thing>(); _drawn.Clear();
            foreach (Transform c in root) { if (c.name == "Bamboo") clumps.Add(c); else if (c.name == "Rock" || Starts(c.name, _earth)) { var t = Read(c); if (t != null) earth.Add(t); } }
            int cutBack = 0, longer = 0, gone = 0;
            foreach (var c in clumps)
            {
                var mf = c.GetComponent<MeshFilter>(); int kind = int.Parse(mf.sharedMesh.name.Split('_')[1]), keep = 0, deep = 0, n = 0; var roots = ValleyMeshes.BambooRoots[kind]; float s = c.localScale.x;
                for (int i = 0; i < roots.Length; i++) { Vector3 foot = c.TransformPoint(roots[i]); float y = GroundUnder(earth, null, foot.x, foot.z, foot.y + 6f * s, foot.y - 3.6f * s); if (float.IsNaN(y)) continue; keep |= 1 << i; n++; if (y < foot.y + 0.12f) { deep |= 1 << i; longer++; } }
                if (n < 2) { UnityEngine.Object.DestroyImmediate(c.gameObject); gone++; continue; } if (keep == 127 && deep == 0) continue; cutBack += roots.Length - n;
                var (wood, leaves) = ValleyMeshes.Bamboo(kind, BambooTall(kind), keep, deep); mf.sharedMesh = wood; c.GetChild(0).GetComponent<MeshFilter>().sharedMesh = leaves;
            }
            Debug.Log($"[ArpeggioSceneBuilder] Bamboo {root.name}: {clumps.Count} clumps, {cutBack} stalks without ground cut, {longer} grown down, {gone} clumps removed"); _drawn.Clear();
        }

        private static void Untangle(Transform root)
        {
            var all = new List<Thing>(); _drawn.Clear();
            void Gather(Transform from) { foreach (Transform c in from) if (c.name == "SummitStage" || c.name == "Party" || c.name.StartsWith("Quaternius")) Gather(c); else { var t = Read(c); if (t != null) all.Add(t); } }
            Gather(root); if (all.Count == 0) return;
            var placed = all.Where(t => !t.loose).ToList(); var earth = placed.Where(t => t.ground).ToList(); int moved = 0, gone = 0;
            foreach (var t in all) if (t.loose && Turn(t) == 10 && !t.name.StartsWith("Dripstone")) foreach (var k in placed) if (k.name == "EchoCrystal" && Mathf.Abs(k.b.center.x - t.b.center.x) < 1.6f && Mathf.Abs(k.b.min.y - t.b.min.y) < 1.5f) t.gone = true; // nothing that looks like one right behind a crystal
            // Glowing scenery never stands behind something the player has to recognise, nor behind its own kind.
            bool Covers(Thing a, Thing b, float air) => a.b.min.x < b.b.max.x + air && a.b.max.x > b.b.min.x - air && a.b.min.y < b.b.max.y + air && a.b.max.y > b.b.min.y - air;
            var glow = all.Where(t => t.loose && !t.gone && t.b.min.z < 6f && (t.name.StartsWith("EchoCluster") || t.name.StartsWith("Mushrooms"))).OrderByDescending(t => t.size).ToList();
            foreach (var t in glow) foreach (var k in placed) if (k.b.min.z < 5f && (k.name.StartsWith("SpiritSaveWell") || k.name == "GoldenBell" || k.name == "HeartBell" || k.name.StartsWith("DrumStand") || k.name.StartsWith("RollingDrum") || k.name.StartsWith("MokkinB") || k.name.Contains("Shrine") || k.name.Contains("Heart_") || k.name.StartsWith("ClimbPole") || k.name.StartsWith("EchoCrystal")) && Covers(t, k, 0.15f)) { t.gone = true; break; }
            for (int i = 0; i < glow.Count; i++) for (int j = 0; j < i && !glow[i].gone; j++) if (!glow[j].gone && Covers(glow[i], glow[j], -0.1f)) glow[i].gone = true;
            gone += all.Count(t => t.gone); foreach (var t in all.Where(t => t.loose && !t.gone).OrderBy(Turn).ThenByDescending(t => t.size))
            {
                if (Clear(t, placed, 0f)) { placed.Add(t); continue; }
                var home = t.at.position; var scale = t.at.localScale; bool far = home.z > 8f, floats = t.name.StartsWith("Cloud") || t.name.Contains("Boat") || t.name.StartsWith("Lanterns") || t.name.StartsWith("Dripstone"); float reach = far ? 2.4f : 1f;
                float under = floats ? float.NaN : GroundUnder(earth, t, home.x, home.z, home.y + (far ? 6f : 2.5f), home.y - 40f), sink = float.IsNaN(under) ? 0f : home.y - under; bool ok = false;
                var tries = new List<(float d, float x, float z, float s)>();
                foreach (float s in t.name.StartsWith("Lanterns") || t.name.Contains("Boat") ? new[] { 1f } : new[] { 1f, 0.82f, 0.66f }) for (int i = -5; i <= 5; i++) for (int k = -2; k <= 4; k++) tries.Add((Mathf.Abs(i) * 0.7f + Mathf.Abs(k) * 0.9f + (1f - s) * 9f, i * 0.75f * reach, k * 0.6f * reach, s));
                foreach (var (_, dx, dz, s) in tries.OrderBy(q => q.d))
                {
                    var p = home + new Vector3(dx, 0f, dz); if (dz < 0f && p.z - t.b.extents.z < 1.7f || home.z < 8f && p.z > 7.4f) continue;
                    if (!float.IsNaN(under)) { float y = GroundUnder(earth, t, p.x, p.z, home.y + (far ? 9f : 2.5f), home.y - (far ? 14f : 3f)); if (float.IsNaN(y)) continue; p.y = y + sink * s; }
                    t.at.position = p; t.at.localScale = scale * s; var now = Read(t.at); t.hard = now.hard; t.leaf = now.leaf; t.Fit(); if (Clear(t, placed, 0f)) { ok = true; break; }
                }
                if (ok) { placed.Add(t); moved++; } else { t.gone = true; gone++; }
            }
            foreach (var t in all) if (t.gone) UnityEngine.Object.DestroyImmediate(t.at.gameObject);
            Debug.Log($"[ArpeggioSceneBuilder] Untangle {root.name}: {all.Count} things, {moved} stepped aside, {gone} removed"); _drawn.Clear();
        }
    }
}

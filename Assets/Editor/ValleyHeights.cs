using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arpeggio.Editor
{
    /// <summary>The high and the deep parts of the valley: Elder Sakura, Lantern Tower, Echo Caves, Bamboo Crown and Moon Wall.</summary>
    public static partial class ArpeggioSceneBuilder
    {
        // ==================== PIECES ====================
        private static readonly Color RoseGlow = new Color(1f, 0.66f, 0.80f), BlueGlow = new Color(0.52f, 0.82f, 1f);

        private static void Way(float x0, float x1, float y, SanctuaryZone z) => Note(x0, x1, y, y, ValleyRoute.Kind.Ground, z);

        /// <summary>Golden rungs on a wall whose surface is at x. side -1: the cat hangs on the left of it.</summary>
        private static void ClimbWall(float x, float y, float height, int side, bool wood, bool over, SanctuaryZone zone)
        {
            var go = Place(ValleyMeshes.ClimbRungs(height, wood), _vm["Prop"], new Vector3(x, y, 0f)); go.name = "ClimbWall"; if (side > 0) go.transform.localScale = new Vector3(-1f, 1f, 1f);
            go.AddComponent<ClimbSurface>().Configure(height, side, over); Way(x + side * 1.2f - 0.5f, x + side * 1.2f + 0.5f, y, zone);
            for (float h = 2f; h < height; h += 6f) Lamp(new Vector3(x + side * 1.4f, y + h, -1.6f), C(1f, 0.80f, 0.42f), 5.5f, 1.8f);
        }

        private static void ClimbPole(float x, float y, float height, int kind, float sway, float foot = 0f)
        {
            var go = new GameObject("ClimbPole"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, y, 0f);
            var vis = Place(ValleyMeshes.ClimbPole(height, kind), _vm["Prop"], Vector3.zero, 0f, 1f, go.transform);
            if (foot > 0f) Place(ValleyMeshes.Get($"PoleFoot_{kind}_{foot:F0}", () => { var pen = new MeshPen(); pen.Ink(kind == 0 ? MeshPen.Rgb(0.36f, 0.50f, 0.22f) : MeshPen.Rgb(0.34f, 0.21f, 0.18f)); pen.Rod(new Vector3(0f, -foot, 0f), new Vector3(0f, 0.1f, 0f), 0.27f, 0.24f, 12); return pen; }), _vm["Prop"], Vector3.zero, 0f, 1f, go.transform);
            if (kind == 0 && foot <= 0f) { var (_, leaves) = ValleyMeshes.Bamboo(Mathf.RoundToInt(x) % 4, 13f + Mathf.RoundToInt(x) % 4); Place(leaves, _vm["Bamboo"], new Vector3(0f, height - 9f, 0.9f), 0f, 0.68f, vis.transform, false); }
            go.AddComponent<ClimbSurface>().Configure(height, 0, false, sway, x, vis.transform); Lamp(new Vector3(0f, height * 0.5f, -1.4f), C(1f, 0.80f, 0.42f), 6f, 1.6f, go.transform);
        }

        private static void BeatStep(float x, float y, int group, SanctuaryZone zone)
        {
            var go = new GameObject("BeatStep_" + group); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, y, 0f);
            var vis = Place(ValleyMeshes.BeatStep(group), _vm["Prop"], Vector3.zero, 0f, 1f, go.transform, false); var col = Solid("Top", new Vector3(0f, -0.2f, 0f), new Vector3(3.1f, 0.4f, 2f), go.transform);
            var l = Lamp(new Vector3(0f, 0.8f, -1.2f), group == 0 ? C(1f, 0.46f, 0.36f) : C(0.36f, 0.76f, 1f), 6f, 3f, go.transform); go.AddComponent<BeatPlatform>().Configure(group, col, vis.transform, vis.GetComponent<Renderer>(), l); Way(x - 1.5f, x + 1.5f, y, zone);
        }

        /// <summary>The drum lies on top of a slope, its stand waits at the foot of it, and the stones sleep under the water behind.</summary>
        private static void DrumCrossing(Collider ground, float drumX, float drumY, float slopeX, float standX, float standY, float water, SanctuaryZone zone, params Vector2[] tops)
        {
            var stones = new Transform[tops.Length];
            for (int i = 0; i < tops.Length; i++)
            {
                float len = tops[i].y - water + 2.2f; var s = new GameObject("DrumStone"); s.transform.SetParent(_valley, false); s.transform.localPosition = new Vector3(tops[i].x, tops[i].y, 0f); Place(ValleyMeshes.DrumStone(i, len), _vm["Prop"], Vector3.zero, 0f, 1f, s.transform);
                Solid("Top", new Vector3(0f, -len * 0.5f, 0f), new Vector3(3.0f, len, 2f), s.transform); Lamp(new Vector3(0f, -0.6f, -2.2f), BlueGlow, 6f, 2.6f, s.transform); stones[i] = s.transform; Way(tops[i].x - 1.6f, tops[i].x + 1.6f, tops[i].y, zone);
            }
            const float r = ValleyMeshes.DrumRadius; Place(ValleyMeshes.DrumStand, _vm["Prop"], new Vector3(standX, standY, 1.75f)).name = "DrumStand"; Lamp(new Vector3(standX, standY + 2.2f, -0.6f), C(1f, 0.80f, 0.48f), 9f, 4f);
            var go = new GameObject("RollingDrum"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(drumX, drumY + r, 0f); var hit = go.AddComponent<SphereCollider>(); hit.isTrigger = true; hit.radius = r + 0.55f;
            var wheel = new GameObject("Wheel").transform; wheel.SetParent(go.transform, false); Place(ValleyMeshes.GreatDrum, _vm["Prop"], Vector3.zero, 0f, 1f, wheel); var body = Solid("Body", Vector3.zero, new Vector3(r * 1.7f, r * 1.96f, 2f), go.transform); var glow = Lamp(new Vector3(0f, 0.3f, -2.0f), C(1f, 0.80f, 0.48f), 8f, 3f, go.transform);
            go.AddComponent<RollingDrum>().Configure(wheel, body, ground, r, slopeX, new Vector3(standX, standY + r + 0.30f, 1.75f), stones, water, glow);
        }

        /// <summary>Five boards between x0 and x1 that a lever lets down.</summary>
        private static void SingingBridge(float leverX, float leverY, float x0, float x1, float y0, float y1, SanctuaryZone zone)
        {
            const int n = 5; float each = (x1 - x0) / n, half = each * 0.5f - 0.14f; var boards = new Transform[n]; var lights = new Light[n];
            for (int i = 0; i < n; i++) { float x = x0 + each * (i + 0.5f), y = Mathf.Lerp(y0, y1, (i + 0.5f) / n); var b = new GameObject("MokkinBoard").transform; b.SetParent(_valley, false); b.localPosition = new Vector3(x, y, 0f); Place(ValleyMeshes.MokkinBoard(i, half), _vm["Prop"], Vector3.zero, 0f, 1f, b); lights[i] = Lamp(new Vector3(0f, 1.0f, -1.2f), VoiceBell.Tints[i], 5f, 1.8f, b); boards[i] = b; }
            var go = new GameObject("MokkinBridge"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(leverX, leverY, 0f); var t = go.AddComponent<SphereCollider>(); t.isTrigger = true; t.radius = 1.7f; t.center = new Vector3(0f, 1.1f, 0.4f);
            Place(ValleyMeshes.LeverFoot, _vm["Prop"], new Vector3(0f, 0f, 1.45f), 0f, 1f, go.transform); var arm = new GameObject("Lever").transform; arm.SetParent(go.transform, false); arm.localPosition = new Vector3(0f, 0.78f, 1.45f); Place(ValleyMeshes.LeverArm, _vm["Prop"], Vector3.zero, 0f, 1f, arm); Lamp(new Vector3(0f, 1.8f, -0.4f), C(1f, 0.80f, 0.48f), 7f, 3.4f, go.transform);
            var deck = Solid("Deck", new Vector3((x0 + x1) * 0.5f - leverX, (y0 + y1) * 0.5f - 0.25f - leverY, 0f), new Vector3(x1 - x0 + 0.7f, 0.5f, 2f), go.transform); deck.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg);
            go.AddComponent<MokkinBridge>().Configure(arm, boards, deck, lights, half, 9f); Way(x0, x1, (y0 + y1) * 0.5f, zone);
        }

        /// <summary>Wind between y and y + height. Speed below zero makes a soft fall.</summary>
        private static void Wind(float x, float y, float width, float height, float speed, string flag, int ability, Color tint)
        {
            var go = new GameObject("WindColumn"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, y, 0f); var vis = new GameObject("Visual"); vis.transform.SetParent(go.transform, false);
            for (int i = 0; i < 2; i++) { var q = Prim(PrimitiveType.Quad, vis.transform, new Vector3((i - 0.5f) * width * 0.25f, height * 0.5f, 0.8f + i * 0.9f), new Vector3(width * 1.25f, height * 1.04f, 1f), _vm[i == 0 ? "ShaftCool" : "ShaftWarm"], false); var r = q.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            for (float h = 2f; h < height; h += 9f) Lamp(new Vector3(0f, h, -0.8f), tint, 8f, 2.2f, vis.transform); go.AddComponent<WindColumn>().Configure(speed, new Vector2(width, height), flag, ability, vis, tint);
        }

        /// <summary>Small golden echoes that lead along a way.</summary>
        private static void Trail(string id, params Vector2[] points) { var go = new GameObject("EchoTrail"); go.transform.SetParent(_valley, false); go.AddComponent<EchoTrail>().Configure(id, points); }

        /// <summary>A leaning pole with cloth at its tip, for the edge of a deck beside a wind.</summary>
        private static void Streamer(float x, float y, float z, Vector2 tip, float cloth)
        {
            Vector3 t = new Vector3(tip.x - x, tip.y - y, 0f); var pole = Place(ValleyMeshes.Get($"StreamerPole_{t.x:F1}_{t.y:F1}", () => { var pen = new MeshPen(); pen.Ink(MeshPen.Rgb(0.62f, 0.44f, 0.20f)); pen.Rod(new Vector3(0f, -0.12f, 0f), t, 0.085f, 0.055f, 10); foreach (float k in new[] { 0.33f, 0.66f }) { pen.Ink(MeshPen.Rgb(0.46f, 0.30f, 0.13f)); pen.Rod(t * (k - 0.012f), t * (k + 0.012f), 0.088f, 0.088f, 10); } pen.Ink(MeshPen.Rgb(0.86f, 0.12f, 0.14f)); pen.Ellipsoid(t, new Vector3(0.10f, 0.10f, 0.10f), 12, 8); return pen; }), _vm["Prop"], new Vector3(x, y, z)); pole.name = "WindStreamer";
            pole.AddComponent<WindStreamer>().Configure(_vm["Prop"], t, cloth);
        }

        /// <summary>Do waits here until the cat has been lost for a while or calls, and then flies ahead step by step.</summary>
        private static void Guide(Rect area, NoteId goal, params DoGuide.Step[] steps)
        {
            var go = new GameObject("DoGuide"); go.transform.SetParent(_valley, false); var b = new GameObject("Do"); b.transform.SetParent(go.transform, false); Lamp(new Vector3(0f, 0f, -0.8f), C(1f, 0.74f, 0.32f), 6f, 2.4f, b.transform); go.AddComponent<DoGuide>().Configure(area, goal, b.transform, steps);
        }

        private static void Heart(Mesh mesh, float x, float y, float scale, string flag, string title, string line, int pitch, Color tint, Light[] wakes)
        {
            var go = new GameObject("HeartBell"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, y, 0f); var s = go.AddComponent<SphereCollider>(); s.isTrigger = true; s.radius = 1.7f;
            var body = Place(mesh, _vm["Prop"], new Vector3(0f, 0f, 1.75f), 0f, scale, go.transform); var l = Lamp(new Vector3(0f, 0f, -1.6f), tint, 13f, 4f, go.transform); var w = new GameObject[wakes.Length]; for (int i = 0; i < w.Length; i++) w[i] = wakes[i].gameObject;
            go.AddComponent<HeartBell>().Configure(flag, title, line, pitch, 60, tint, body.GetComponent<Renderer>(), l, w);
        }

        /// <summary>Strings of silence across the way until a flag is set. The wall is as tall as it needs to be; the strings only as tall as can be seen.</summary>
        private static void StringGate(float x, float y, float tall, float wall, string flag)
        {
            var go = new GameObject("SongGate"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, y, 0f); var c = Solid("Wall", new Vector3(0f, wall * 0.5f - 0.5f, 0f), new Vector3(0.6f, wall, 5f), go.transform);
            var v = Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, tall * 0.5f, 0f), new Vector3(0.35f, tall, 5f), _sceneMats["VioletBarrier"], false); v.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; go.AddComponent<SongGate>().Configure(flag, c, v.transform);
        }

        private static void GoldString(float x, float y, int id)
        {
            var go = new GameObject("GoldenString"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, y, 0f); var c = go.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = 1.1f;
            Place(ValleyMeshes.StringSpool, _vm["Prop"], Vector3.zero, 0f, 1.2f, go.transform, false); Lamp(new Vector3(0f, 0f, -0.8f), C(1f, 0.80f, 0.36f), 7f, 4.5f, go.transform); go.AddComponent<SongLetter>().ConfigureString("string_" + id);
        }

        private static void Bough(float x, float y, float len, float thick, bool right, SanctuaryZone zone)
        {
            Place(ValleyMeshes.Bough(len, thick, right), _vm["Prop"], new Vector3(x, y, 0f)); float a = right ? x : x - len, b = right ? x + len : x; Solid("Bough", new Vector3((a + b) * 0.5f, y - 0.35f, 0f), new Vector3(b - a, 0.7f, 2f)); Way(a, b, y, zone);
        }

        private static void Deck(float cx, float y, float len, SanctuaryZone zone)
        {
            Place(ValleyMeshes.Raft(len), _vm["Prop"], new Vector3(cx, y, 0f)).name = "Deck"; Solid("Deck", new Vector3(cx, y - 0.25f, 0f), new Vector3(len, 0.5f, 2f)); Way(cx - len * 0.5f, cx + len * 0.5f, y, zone);
        }

        private static Material CaveWater() { var m = MakeMat("Valley_CaveWater", Shader.Find("Arpeggio/Water"), Color.white); m.SetColor("_Deep", C(0.03f, 0.08f, 0.24f, 0.96f)); m.SetColor("_Shallow", C(0.10f, 0.34f, 0.60f, 0.90f)); m.SetColor("_Sky", C(0.10f, 0.20f, 0.42f)); m.SetColor("_Foam", C(0.55f, 0.85f, 1f)); m.SetFloat("_Clear", 2.4f); m.SetFloat("_Calm", 0.75f); UnityEditor.EditorUtility.SetDirty(m); return m; }

        /// <summary>Still water in a cave. Falling in costs one Life.</summary>
        private static void Pool(float x0, float x1, float y, float deep = 6f)
        {
            Place(ValleyMeshes.Get($"Pool_{x0:F0}_{y:F0}", () => { var pen = new MeshPen(); pen.Face(new Vector3(0f, 0f, -2.5f), new Vector3(x1 - x0, 0f, -2.5f), new Vector3(x1 - x0, 0f, 6.5f), new Vector3(0f, 0f, 6.5f), Vector3.up); return pen; }), CaveWater(), new Vector3(x0, y, 0f), 0f, 1f, null, false).name = "Pool"; Hazard(x0, x1, y - 0.3f, BlueGlow, false, deep);
        }

        private static void HangingBell(float x, float y, float chain, string flag, string message, out ResonanceBellTarget bell)
        {
            var go = new GameObject("GoldenBell"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, y, 0f); var sc = go.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 1.5f;
            var vis = Place(ValleyMeshes.TempleBell, _vm["Prop"], new Vector3(0f, 0f, 1.2f), 0f, 1.15f, go.transform); Place(ValleyMeshes.Get($"Chain_{chain:F0}", () => { var pen = new MeshPen(); pen.Ink(MeshPen.Rgb(0.30f, 0.26f, 0.34f)); pen.Rod(Vector3.zero, new Vector3(0f, chain, 0f), 0.09f, 0.09f, 7); return pen; }), _vm["Prop"], new Vector3(0f, 0.6f, 1.2f), 0f, 1f, go.transform);
            Lamp(new Vector3(0f, -0.4f, -0.6f), C(1f, 0.82f, 0.40f), 10f, 3f, go.transform); bell = go.AddComponent<ResonanceBellTarget>(); bell.Configure(vis.GetComponent<Renderer>(), NoteId.Mi); bell.ConfigureBell(flag, false, message);
        }

        /// <summary>Carves the rock, puts it in the world and lets things grow on it. life: 0 bare, 1 glowing cave.</summary>
        private static void Carve(CaveMaker m, string name, Rect area, Material mat, int seed, int life)
        {
            var (face, hollow, col) = m.Cut(name, area); ValleyMeshes.Keep(face); ValleyMeshes.Keep(hollow); ValleyMeshes.Keep(col);
            var go = Place(face, mat, Vector3.zero, 0f, 1f, null, false); go.name = name; Place(hollow, mat, Vector3.zero, 0f, 1f, go.transform); go.AddComponent<MeshCollider>().sharedMesh = col; if (life == 0) return;
            var g = new System.Random(seed); float last = -99f; Vector2 lp = Vector2.one * 999f;
            int before = _valley.childCount;
            foreach (var (p, n) in m.Rim)
            {
                if (m.Skin(p) || (p - lp).sqrMagnitude < 2.2f || g.NextDouble() > 0.30) continue; float z = Rnd(g, 1.7f, 3.0f);
                if (n.y > 0.9f)
                {
                    if (g.NextDouble() < 0.55) { Place(ValleyMeshes.Mushrooms(g.Next(4)), _vm["Prop"], new Vector3(p.x, p.y - 0.05f, z), Rnd(g, 0f, 360f), Rnd(g, 0.6f, 1.2f), null, false); if (Mathf.Abs(p.x - last) > 5f) { last = p.x; Lamp(new Vector3(p.x, p.y + 1f, z - 1.2f), g.Next(2) == 0 ? C(0.36f, 0.86f, 1f) : C(0.80f, 0.54f, 1f), 7f, 2.6f); } }
                    else if (p.y > -9f && p.y < 40f) continue; else if (g.NextDouble() < 0.3) { float s = Rnd(g, 1.2f, 2.1f); int k = g.Next(4); Place(ValleyMeshes.EchoCluster(k), _vm["Prop"], new Vector3(p.x, p.y - 0.12f, 2.5f), Rnd(g, 0f, 360f), s * 0.8f, null, false); Lamp(new Vector3(p.x, p.y + 1.6f, 3f), k % 2 == 0 ? C(0.40f, 0.72f, 1f) : C(0.78f, 0.52f, 1f), 8f, 5f); }
                    else Place(ValleyMeshes.EchoCluster(g.Next(4)), _vm["Prop"], new Vector3(p.x, p.y - 0.1f, z + 0.4f), Rnd(g, 0f, 360f), Rnd(g, 0.35f, 0.65f), null, false);
                }
                else if (n.y < -0.9f) Place(ValleyMeshes.Dripstone(g.Next(4)), mat, new Vector3(p.x, p.y + 0.1f, Rnd(g, 0.8f, 3f)), Rnd(g, 0f, 360f), Rnd(g, 0.5f, 1.15f), null, false); else continue;
                lp = p;
            }
            Scattered(before, 3.6f);
        }

        private static System.Func<Vector2, float, Color> Stone(Color a, Color b) => (p, d) => { float n = MeshPen.Noise(new Vector3(p.x * 0.22f, p.y * 0.9f, 5f)), k = MeshPen.Noise(new Vector3(p.x * 1.3f, p.y * 1.3f, 8f)); return Color.Lerp(a, b, 0.5f + 0.5f * n) * (0.92f + 0.14f * k); };

        // ==================== PLACES ====================
        /// <summary>The front of a carved rock, to put things on.</summary>
        private static Shape Face(string name)
        {
            var mf = _valley.Find(name).GetComponent<MeshFilter>(); var v = new List<Vector3>(); foreach (var p in mf.sharedMesh.vertices) v.Add(mf.transform.TransformPoint(p)); return new Shape(v, new List<int>(mf.sharedMesh.triangles));
        }

        private static float FaceZ(Shape s, float x, float y)
        {
            float best = 4f; Vector3 from = new Vector3(x, y, -20f), to = new Vector3(x, y, 8f);
            for (int i = 0; i < s.t.Length; i += 3)
            {
                Vector3 a = s.v[s.t[i]], b = s.v[s.t[i + 1]], c = s.v[s.t[i + 2]]; if (a.x < x && b.x < x && c.x < x || a.x > x && b.x > x && c.x > x || a.y < y && b.y < y && c.y < y || a.y > y && b.y > y && c.y > y) continue;
                Vector3 e = b - a, f = c - a, d = to - from, h = Vector3.Cross(d, f); float det = Vector3.Dot(e, h); if (Mathf.Abs(det) < 1e-9f) continue; var w = from - a; float u = Vector3.Dot(w, h) / det; if (u < 0f || u > 1f) continue; var g = Vector3.Cross(w, e); float q = Vector3.Dot(d, g) / det; if (q < 0f || u + q > 1f) continue; best = Mathf.Min(best, from.z + d.z * Vector3.Dot(f, g) / det);
            }
            return best;
        }

        /// <summary>A shimenawa: the thick straw rope that marks a holy tree, with its paper folds.</summary>
        private static void SacredRope(Shape on, float x0, float x1, float y, string name)
        {
            Place(ValleyMeshes.Get(name, () =>
            {
                var pen = new MeshPen(); const int n = 60; float deep = 0f; for (int i = 0; i <= 12; i++) deep = Mathf.Min(deep, FaceZ(on, Mathf.Lerp(x0 + 0.5f, x1 - 0.5f, i / 12f), y - 0.5f));
                Vector3 At(float u) { float e = Mathf.Pow(Mathf.Abs(u * 2f - 1f), 10f); return new Vector3(Mathf.Lerp(x0, x1, u), y - 0.75f * Mathf.Sin(u * Mathf.PI), deep - 0.50f + e * 2.2f); }
                for (int k = 0; k < 3; k++)
                {
                    pen.Ink(k == 1 ? MeshPen.Rgb(0.82f, 0.68f, 0.40f) : MeshPen.Rgb(0.94f, 0.82f, 0.54f)); var p = new List<Vector3>(); for (int i = 0; i <= n; i++) { float u = i / (float)n, a = u * 44f + k * Mathf.PI * 2f / 3f, r = 0.12f + 0.09f * Mathf.Sin(u * Mathf.PI); p.Add(At(u) + new Vector3(0f, Mathf.Sin(a) * r, Mathf.Cos(a) * r)); }
                    pen.Tube(p, u => 0.13f + 0.11f * Mathf.Sin(u * Mathf.PI), 8);
                }
                foreach (float u in new[] { 0.2f, 0.4f, 0.6f, 0.8f })
                {
                    var p = At(u) + new Vector3(0f, -0.45f, -0.05f); pen.Ink(MeshPen.Rgb(1f, 0.98f, 0.92f)); for (int k = 0; k < 4; k++) pen.Box(p + new Vector3(k % 2 == 0 ? -0.10f : 0.12f, -0.20f - k * 0.34f, -0.02f * k), new Vector3(0.34f, 0.36f, 0.03f));
                    pen.Ink(MeshPen.Rgb(0.94f, 0.82f, 0.54f)); pen.Rod(p + new Vector3(0f, 0.25f, 0f), p + new Vector3(0f, -0.05f, 0f), 0.05f, 0.05f, 6);
                }
                return pen;
            }), _vm["Prop"], Vector3.zero, 0f, 1f, null, false).name = name;
        }

        /// <summary>The Moon Wall wears its name: a moon and the five voices, cut into the stone.</summary>
        private static void WallMoon(Shape on)
        {
            Place(ValleyMeshes.Get("WallMoon", () =>
            {
                var pen = new MeshPen(); Color pale = new Color(0.40f, 0.50f, 0.86f, 0f), warm = new Color(0.86f, 0.62f, 0.34f, 0f); Vector3 On(float x, float y) => new Vector3(x, y, FaceZ(on, x, y) - 0.03f);
                void Ring(Vector2 c, float r, float w, float from, float to, Color ink) { pen.Ink(ink, 0.35f); var p = new List<Vector3>(); for (int i = 0; i <= 72; i++) { float a = Mathf.Lerp(from, to, i / 72f) * Mathf.Deg2Rad; p.Add(On(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r)); } pen.Tube(p, u => w * Mathf.Clamp01(Mathf.Min(u, 1f - u) * 12f + 0.35f), 7); }
                var m = new Vector2(897.6f, 84.7f); Ring(m, 3.3f, 0.08f, 0f, 360f, pale); for (int k = 0; k < 9; k++) Ring(m + new Vector2(k * 0.17f, 0f), 2.6f - k * 0.13f, 0.12f, 62f + k * 3f, 298f - k * 3f, pale);
                void Note(Vector2 c, float s, Color ink) { pen.Ink(ink, 0.35f); pen.Ellipsoid(On(c.x, c.y), new Vector3(0.26f, 0.19f, 0.06f) * s, 14, 8); var st = new List<Vector3>(); for (int i = 0; i <= 8; i++) st.Add(On(c.x + 0.22f * s, c.y + i / 8f * 1.15f * s)); pen.Tube(st, _ => 0.05f * s, 6); st = new List<Vector3>(); for (int i = 0; i <= 6; i++) st.Add(On(c.x + (0.22f + i * 0.075f) * s, c.y + (1.15f - i * i * 0.014f) * s)); pen.Tube(st, u => 0.07f * s * (1f - u * 0.7f), 6); }
                for (int i = 0; i < 5; i++) { float a = Mathf.Lerp(140f, 40f, i / 4f) * Mathf.Deg2Rad; Note(new Vector2(903.2f + i * 1.7f, 83.4f + Mathf.Sin(a) * 1.8f), 0.9f, warm); Note(new Vector2(896f + i * 2.4f, 45.8f + i * 1.1f), 1f, pale); }
                return pen;
            }), _vm["Prop"], Vector3.zero, 0f, 1f, null, false).name = "WallMoon"; Lamp(new Vector3(901.6f, 84.7f, -7f), C(0.62f, 0.72f, 1f), 13f, 4f); Lamp(new Vector3(911f, 85f, -7f), C(0.72f, 0.72f, 1f), 11f, 3f); Lamp(new Vector3(900f, 48f, -7f), C(0.62f, 0.72f, 1f), 13f, 3f);
        }

        private static void BuildElder(Transform root, Mesh crystal, Dictionary<string, Material> mats)
        {
            const SanctuaryZone E = SanctuaryZone.ElderSakura; Color a = C(0.27f, 0.17f, 0.18f), b = C(0.42f, 0.28f, 0.27f);
            var m = new CaveMaker { Step = 0.4f, Rough = 0.35f, Puff = 2.2f, PuffWide = 4.2f, Relief = 0.42f, Grain = 1.5f, BackTone = 0.6f, Fade = 60f, Front = -2.4f, Back = 4.4f, SideDepth = 3.0f, Paint = (p, d) => { float rib = MeshPen.Noise(new Vector3(p.x * 1.7f + Mathf.Sin(p.y * 0.35f) * 0.7f, p.y * 0.16f, 2f)); return Color.Lerp(a, b, 0.5f + 0.5f * rib) * (rib < -0.35f ? 0.6f : 1f); } };
            m.Hull(60f, -5f, 69f, 40.5f, 0.8f).Room(54f, 14f, 66.6f, 19.4f, 1.6f).Room(62.4f, 14f, 67.2f, 30f, 1.2f).Room(66f, 25f, 75f, 29.6f, 1.4f).Calm(58.8f, 2f, 60.9f, 14.4f).Calm(66.4f, 13f, 69.6f, 25.4f).Calm(68.2f, 32f, 70f, 41f);
            Carve(m, "ElderTrunk", new Rect(56f, -6f, 17f, 50f), _vm["Prop"], 1, 0);
            foreach (var (x, y, w) in new[] { (58.4f, 3.0f, 3.2f), (70.5f, 3.2f, 3.4f), (66f, 3.1f, 2.6f) }) Rock(_looks[SanctuaryZone.Courtyard], new Vector3(x, y, 3.2f), new Vector3(w, 2.2f, 2.4f), 2, x * 9f);
            var trunk = Face("ElderTrunk"); SacredRope(trunk, 60.7f, 69.1f, 9.2f, "ElderRope");
            Place(ValleyMeshes.Get("ElderRoots", () =>
            {
                var pen = new MeshPen(); var r = new System.Random(9);
                void Vine(float x, float y0, float y1, float w, float spread) { var pts = new List<Vector3>(); int n = 9; for (int i = 0; i < n; i++) { float u = i / (n - 1f), flare = Mathf.Pow(1f - u, 3f); float vx = x + spread * flare + Mathf.Sin(u * 7f + x) * 0.35f, vy = Mathf.Lerp(y0, y1, u); pts.Add(new Vector3(vx, vy, FaceZ(trunk, vx, vy) - 0.04f)); } pen.Ink(Color.Lerp(a, b, Rnd(r, 0.25f, 1f)) * 1.12f, 0f, 0.3f); pen.Tube(pts.ToArray(), t => w * Mathf.Lerp(1.5f, 0.45f, t), 9); }
                foreach (var (x, w, s) in new[] { (61.6f, 0.20f, -0.4f), (62.7f, 0.26f, -0.2f), (64.1f, 0.18f, 0.1f), (65.4f, 0.24f, 0.2f), (66.9f, 0.19f, 0.4f) }) Vine(x, 2.4f, Rnd(r, 11.2f, 13.0f), w, s);
                foreach (var (x, w) in new[] { (60.9f, 0.30f), (62.8f, 0.36f), (65.0f, 0.28f), (67.0f, 0.36f) }) Vine(x, 30.6f, Rnd(r, 38f, 39.6f), w, 0f);
                return pen;
            }), _vm["Prop"], Vector3.zero).name = "ElderRoots";
            Way(60f, 66f, 14f, E); Way(67.4f, 69f, 25f, E); Way(60f, 69f, 40.5f, E);
            ClimbWall(60f, 4.0f, 10f, -1, true, true, E); ClimbWall(67.2f, 14f, 11f, -1, true, true, E); ClimbWall(69f, 33f, 7.5f, 1, true, true, E);
            Bough(69f, 25f, 12f, 1.0f, true, E); Bough(69f, 33f, 11.5f, 0.9f, true, E); Bough(60f, 35.5f, 8f, 0.75f, false, E); ClimbPole(84.6f, 4.2f, 31.5f, 1, 0.5f, 1.1f);
            Lamp(new Vector3(63f, 17f, -1.4f), C(1f, 0.74f, 0.42f), 11f, 5f); Lamp(new Vector3(64.6f, 24f, -1.4f), C(1f, 0.74f, 0.42f), 10f, 4f); Lamp(new Vector3(75f, 28f, -2f), RoseGlow, 12f, 4f); Lamp(new Vector3(75f, 36f, -2f), RoseGlow, 12f, 4f);
            // The crown: cloud upon cloud of blossom
            float[] h = { 8.2f, 10.5f, 9.4f, 11.5f }, sp = { 3.6f, 4.6f, 3.2f, 5.2f }, ln = { 0.5f, -0.35f, -0.6f, 0.3f }; int[] ids = { 0, 1, 3, 5 }; var g = new System.Random(4);
            foreach (var (x, y, z, s) in new[] { (50f, 24f, 9f, 2.0f), (58f, 27f, 8f, 2.1f), (68f, 28f, 10f, 2.5f), (78f, 25f, 8f, 2.1f), (87f, 20f, 9f, 2.0f), (55f, 32f, 12f, 2.3f), (73f, 34f, 13f, 2.4f), (85f, 28f, 12f, 2.1f), (64f, 36f, 9f, 1.9f), (91f, 26f, 14f, 1.9f) })
            { int k = g.Next(4); var (_, leaves) = ValleyMeshes.Tree(ids[k], h[k], sp[k], ln[k], C(0.34f, 0.23f, 0.24f, 0f), C(0.80f, 0.56f, 0.76f), C(1.08f, 0.96f, 0.98f)); var crown = Place(leaves, _vm["Sakura"], new Vector3(x, y - 4f, z), Rnd(g, -40f, 40f), s, null, false); float near = crown.GetComponent<MeshRenderer>().bounds.min.z; if (near < 4.7f) crown.transform.position += Vector3.forward * (4.7f - near); }
            foreach (var (x, y, z, s) in new[] { (71.5f, 24.6f, 2.2f, 1.1f), (79.5f, 24.4f, 2.0f, 1.2f), (72.5f, 32.8f, 2.2f, 1.1f), (79f, 32.6f, 1.9f, 1.3f), (53.5f, 35.1f, 1.9f, 1.2f), (61f, 40.2f, 2.8f, 1.2f), (68f, 40.2f, 2.9f, 1.1f) }) Place(ValleyMeshes.Bush(Mathf.RoundToInt(x) % 3, C(0.80f, 0.56f, 0.76f), C(1.08f, 0.96f, 0.98f)), _vm["Sakura"], new Vector3(x, y, z), x * 20f, s);
            var wakes = new List<Light>(); foreach (var (x, y) in new[] { (56f, 36f), (64f, 46f), (74f, 40f), (82f, 34f), (72f, 28f), (62f, 10f) }) wakes.Add(Lamp(new Vector3(x, y, -3f), RoseGlow, 18f, 6f));
            Heart(ValleyMeshes.HeartBlossom, 64.4f, 43.4f, 1.3f, "elder_bloom", "THE ELDER WAKES", "Its blossoms remember every song that was sung beneath them.", 4, RoseGlow, wakes.ToArray());
            BuildBeastEnemy(root, new Vector3(76.5f, 25f, 0f), EnemyArchetype.FerretNinja, mats); GoldString(53.4f, 37.2f, 0); StringGate(91.4f, 3.2f, 16f, 90f, "elder_bloom"); Wind(88f, 3.2f, 4f, 34f, -7f, "elder_bloom", -1, RoseGlow);
            Hint(54f, 60.2f, 3f, "Golden rungs can be *climbed*. Jump at them, then hold [W|LS] up. [Space|A] leaps off."); Hint(77f, 81f, 25f, "Leap to the hanging *root*, climb it, and leap back to the branch above."); Hint(60f, 69f, 40f, "The Elder's heart is asleep. Strike the *blossom* with [J].", "elder_bloom"); Hint(84f, 91f, 3f, "Silence holds the lake shut. The *Elder Sakura* above can break it. Climb the root back up.", "elder_bloom");
        }

        private static void BuildTower(Transform root, Mesh crystal, Dictionary<string, Material> mats)
        {
            const SanctuaryZone T = SanctuaryZone.LanternPagoda; const float x0 = 232f, w = 16f, s = 7f, y0 = 3f; var holes = new[] { new Vector2(6.2f, 9.8f), new Vector2(11.4f, 15f), new Vector2(1f, 4.8f) };
            Place(ValleyMeshes.TowerCut(w, s, holes), _vm["Prop"], new Vector3(x0, y0, 0f)).name = "LanternTower";
            Solid("Base", new Vector3(x0 + 8f, y0 - 3f, 0f), new Vector3(21f, 6f, 2f)); Way(229.6f, 250.4f, y0, T); Solid("WallL", new Vector3(x0 + 0.5f, y0 + 17.6f, 0f), new Vector3(1f, 20.8f + 6f, 4f)); Solid("WallR", new Vector3(x0 + 15.5f, y0 + 10.5f, 0f), new Vector3(1f, 21f, 4f)); Solid("WallR2", new Vector3(x0 + 15.5f, y0 + 28f, 0f), new Vector3(1f, 5.6f, 4f)); Solid("Roof", new Vector3(x0 + 8f, y0 + 28.6f, 0f), new Vector3(w, 1f, 4f));
            for (int i = 0; i < 3; i++) { float y = y0 + (i + 1) * s; foreach (var (a, b) in new[] { (1f, holes[i].x), (holes[i].y, w - 1f) }) if (b - a > 0.05f) { Solid("Floor", new Vector3(x0 + (a + b) * 0.5f, y - 0.22f, 0f), new Vector3(b - a, 0.44f, 2f)); Way(x0 + a, x0 + b, y, T); } }
            for (int i = 0; i < 3; i++) foreach (int side in new[] { -1, 1 }) // the eaves carry the cat
            {
                if (ValleyMeshes.NoEave(i, side)) continue; var eave = ValleyMeshes.EaveLine(w, s, i, side); for (int k = 0; k + 1 < eave.Length; k++) { Vector2 a = eave[k], b = eave[k + 1], d = b - a, up = new Vector2(-d.y, d.x).normalized; if (up.y < 0f) up = -up; var c = (a + b) * 0.5f - up * 0.10f; Solid("Eave", new Vector3(x0 + c.x, y0 + c.y, 0f), new Vector3(d.magnitude + 0.06f, 0.2f, 2f)).transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); }
            }
            ClimbPole(239.2f, 3.1f, 10.6f, 2, 0f); BeatStep(241.4f, 12.4f, 0, T); BeatStep(245.2f, 14.7f, 1, T); ClimbWall(233f, 17.2f, 9.2f, 1, false, false, T);
            BuildBeastEnemy(root, new Vector3(237f, 3f, 0f), EnemyArchetype.LynxRonin, mats); BuildBeastEnemy(root, new Vector3(236f, 10f, 0f), EnemyArchetype.FerretNinja, mats); BuildBeastEnemy(root, new Vector3(240f, 17f, 0f), EnemyArchetype.LynxRonin, mats); BuildBeastEnemy(root, new Vector3(238f, 17f, 0f), EnemyArchetype.WolfArcher, mats);
            for (int i = 0; i < 4; i++) foreach (float x in new[] { 236f, 244f }) Lamp(new Vector3(x, y0 + i * s + 4.4f, -1.2f), C(1f, 0.60f, 0.32f), 10f, 4.2f);
            var wakes = new List<Light>(); for (int i = 0; i < 4; i++) foreach (float x in new[] { 229f, 251f }) wakes.Add(Lamp(new Vector3(x, y0 + 5f + i * s, -4f), C(1f, 0.56f, 0.26f), 15f, 6f)); wakes.Add(Lamp(new Vector3(240f, 38f, -4f), C(1f, 0.66f, 0.30f), 24f, 9f));
            Heart(ValleyMeshes.GreatLantern, 241.5f, 26.9f, 0.95f, "pagoda_light", "THE GREAT LANTERN BURNS", "Every boat on the lake can find its way home.", 6, C(1f, 0.62f, 0.30f), wakes.ToArray()); StringGate(247.5f, 24f, 4.2f, 5f, "pagoda_light"); GoldString(235.6f, 7.4f, 1); Wind(251.5f, 3.2f, 5f, 25f, -8f, "", -1, C(1f, 0.70f, 0.42f));
            Hint(229.8f, 236f, 0f, "The *Great Lantern* sleeps at the top of the tower. Climb the red mast with [W|LS]."); Hint(240f, 247f, 10f, "Red and blue drums take turns with the *song*. Jump when the next one lights."); Hint(238f, 246f, 24f, "Wake the *Great Lantern* with [J].", "pagoda_light");
        }

        /// <summary>The one hole that is meant to be entered: a golden rim, lanterns that point the way, light that sinks into it, and a sign.</summary>
        private static void WellOfEchoes()
        {
            var go = new GameObject("WellOfEchoes"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(400.5f, 23.5f, 0f); Sign(go.transform, 4.7f, WorldSign.Kind.Down, "SAFE WAY DOWN", "cave_bell");
            var rim = ValleyMeshes.Get("WellRim", () =>
            {
                var pen = new MeshPen(); pen.Ink(MeshPen.Rgb(0.62f, 0.60f, 0.72f), 0f, 0.2f); pen.Box(new Vector3(0f, -0.10f, -0.3f), new Vector3(1.1f, 0.36f, 4.6f), 0.08f); pen.Ink(MeshPen.Rgb(1f, 0.80f, 0.38f), 0.5f); pen.Box(new Vector3(0.36f, 0.09f, -0.3f), new Vector3(0.10f, 0.03f, 4.4f));
                return pen;
            });
            var arrows = ValleyMeshes.Get("WellArrows", () => { var pen = new MeshPen(); pen.Ink(MeshPen.Rgb(0.62f, 1f, 0.80f), 1f); for (int i = 0; i < 3; i++) { float y = -1.4f - i * 1.15f, w = 0.95f - i * 0.17f; pen.Tube(new[] { new Vector3(-w, y + w * 0.62f, 0f), new Vector3(0f, y, 0f), new Vector3(w, y + w * 0.62f, 0f) }, _ => 0.11f, 7); } return pen; });
            Place(arrows, _vm["Prop"], new Vector3(0f, 0f, 1.3f), 0f, 1f, go.transform, false).name = "WellArrows";
            Place(rim, _vm["Prop"], new Vector3(-2.95f, 0f, 0f), 0f, 1f, go.transform); Place(rim, _vm["Prop"], new Vector3(2.95f, 0f, 0f), 180f, 1f, go.transform); Lamp(new Vector3(0f, -1.5f, -1.8f), C(0.46f, 0.84f, 1f), 11f, 7f, go.transform); Lamp(new Vector3(0f, 1.2f, -1.4f), C(1f, 0.82f, 0.46f), 8f, 3.5f, go.transform);
        }

        private static void BuildCaves(Transform root, Mesh crystal, Dictionary<string, Material> mats)
        {
            const SanctuaryZone Q = SanctuaryZone.EchoCaves; var look = _looks[SanctuaryZone.WaterfallTemple];
            var deep = Stone(C(0.27f, 0.32f, 0.54f), C(0.46f, 0.48f, 0.70f)); var m = new CaveMaker { Paint = (p, d) => Color.Lerp(deep(p, d), look.stone * 1.05f, Mathf.InverseLerp(4f, 17f, p.y)) };
            m.Hull(340f, -56f, 456f, -4f, 3f).Hull(396.5f, -6f, 404.5f, 22.7f, 0.6f);
            m.Room(398f, -20f, 403f, 40f, 0.3f).Calm(396f, -8f, 405f, 30f).Room(390f, -22f, 411f, -12f, 2.6f).Slope(377f, -27f, 392f, -22f, 5f); // the fall and the landing hall
            m.Room(352.5f, -33f, 380f, -15.5f, 3f).Stone(373f, -36.2f, 382f, -27f, 0.6f).Room(345.6f, -23f, 358f, -16f, 2f).Stone(352f, -37.6f, 357.4f, -23f, 0.6f).Room(345.6f, -43f, 351.6f, -17f, 1.4f).Room(346f, -43f, 364f, -37.8f, 1.6f); // the dark room, the drop, the low way
            m.Room(361f, -48f, 382f, -36.4f, 3f).Room(376f, -48f, 402f, -29f, 4f).Stone(359f, -52f, 364.4f, -43f, 0.5f).Stone(367.4f, -52f, 374f, -42.4f, 0.8f).Stone(389.4f, -52f, 396.6f, -42f, 0.8f).Stone(400.4f, -52f, 406f, -42.6f, 0.5f).Room(400f, -42.6f, 418f, -37.4f, 1.6f); // the sunken hall
            m.Room(416f, -42.6f, 424f, -10f, 1.6f).Room(423f, -22f, 444f, -13.4f, 2.6f).Room(409f, -22f, 417f, -16.4f, 1.2f).Calm(422.8f, -31f, 425.4f, -21.4f); // up again, the shrine
            Carve(m, "EchoCaves", new Rect(338f, -58f, 120f, 84f), look.rock, 7, 1);
            foreach (var (a, b, y) in new[] { (390f, 411f, -22f), (378f, 390f, -24.5f), (373f, 380f, -27f), (352f, 357.4f, -23f), (346f, 364f, -43f), (367.4f, 374f, -42.4f), (389.4f, 396.6f, -42f), (400.4f, 418f, -42.6f), (416f, 424f, -42.6f), (424f, 444f, -22f), (409f, 416f, -22f) }) Way(a, b, y, Q);
            WellOfEchoes(); BuildSpiritSaveWell(root, new Vector3(396f, -22f, 0f), "EchoHallWell", "Echo Hall Spirit Spring", false, crystal, mats); BuildSpiritSaveWell(root, new Vector3(355.5f, -43f, 0f), "DeepStageWell", "Sunken Stage Spirit Spring", false, crystal, mats);
            DrumCrossing(_valley.Find("EchoCaves").GetComponent<MeshCollider>(), 392.6f, -22f, 391.4f, 376.2f, -27f, -31.6f, Q, P(369.4f, -26f), P(364.8f, -24.9f), P(360.4f, -23.9f)); Pool(357.4f, 373f, -31.6f, 2.4f); GoldString(365f, -18.6f, 2); ClimbPole(348.6f, -42.9f, 22.5f, 1, 0f);
            SingingBridge(371.4f, -42.4f, 373.2f, 390.2f, -42.36f, -42.04f, Q); Pool(364.4f, 400.4f, -45.2f);
            Place(ValleyMeshes.Instrument(1), _vm["Prop"], new Vector3(384f, -37.6f, 2.6f), 0f, 4.6f).name = "SunkenBiwa"; Place(ValleyMeshes.Instrument(2), _vm["Prop"], new Vector3(368.7f, -40.75f, 2.5f), 0f, 1.7f).name = "SunkenTaiko"; Place(ValleyMeshes.Instrument(0), _vm["Prop"], new Vector3(394f, -35f, 3.8f), 0f, 3.4f).name = "SunkenFlute";
            ClimbPole(418.4f, -42.5f, 9.6f, 1, 0f); BeatStep(422f, -33.2f, 0, Q); BeatStep(418.2f, -30.8f, 1, Q); ClimbWall(424f, -30.4f, 8.4f, -1, false, true, Q);
            BuildAbilityShrine(root, new Vector3(435f, -22f, 0f), AbilityType.SpiritArc, "[E] Learn Spirit Arc", crystal, mats); HangingBell(420.2f, -14.4f, 6f, "cave_bell", "The bell opens the way back.", out var bell); Curtain(412.6f, -22f, bell, 5.6f); Wind(400.5f, -22f, 4.6f, 48.5f, 17f, "", (int)AbilityType.SpiritArc, BlueGlow);
            BuildBeastEnemy(root, new Vector3(407f, -22f, 0f), EnemyArchetype.LynxRonin, mats); BuildBeastEnemy(root, new Vector3(361f, -43f, 0f), EnemyArchetype.FerretNinja, mats); BuildBeastEnemy(root, new Vector3(393f, -42f, 0f), EnemyArchetype.WolfArcher, mats); BuildBeastEnemy(root, new Vector3(409f, -42.6f, 0f), EnemyArchetype.LynxRonin, mats); BuildBeastEnemy(root, new Vector3(429.5f, -22f, 0f), EnemyArchetype.LynxRonin, mats);
            foreach (var (x, y, c, r) in new[] { (400.5f, 14f, 1, 14f), (400.5f, 0f, 1, 14f), (400f, -16f, 1, 15f), (384f, -21f, 0, 10f), (355f, -20f, 0, 10f), (348.6f, -30f, 0, 12f), (354f, -40f, 1, 12f), (372f, -38f, 0, 14f), (384f, -35f, 1, 20f), (394f, -37f, 0, 14f), (410f, -40f, 0, 12f), (420f, -36f, 1, 12f), (420f, -20f, 0, 14f), (435f, -18f, 1, 14f), (412f, -19f, 0, 9f) }) { var k = c == 0 ? C(0.62f, 0.54f, 1f) : C(0.44f, 0.80f, 1f); Lamp(new Vector3(x, y, -1.8f), k, r, 5f); Lamp(new Vector3(x + 3f, y + 1f, 2.6f), k, r * 1.1f, 8f); MistSheet(_vm["ShaftCool"], x + 1f, y + 2f, 3.4f, 5f, 12f, 16f); }
            Hint(395f, 407f, 18f, "A *new skill* waits below. Drop in and hold [F] to *fall slowly*.", "cave_bell", -1); Hint(366.5f, 373.4f, -42.4f, "Five boards hang under the ceiling. The *lever* lets them down.", MokkinBridge.Flag); Hint(425f, 431f, -22f, "The round gate keeps an old biwa. Learn its *skill* with [E].", "", (int)AbilityType.SpiritArc, "The round gate keeps an old biwa. Learn its *skill* with [E]."); Hint(424f, 440f, -22f, "The way back is behind water. Send a *Spirit Arc* at the high bell with [K].", "cave_bell", (int)AbilityType.SpiritArc, ""); Hint(395f, 406f, -22f, "The wind has woken in the well. Stand in it and hold [F]: it lifts the *open hat*.", "bell_2", (int)AbilityType.SpiritArc, "");
        }

        private static DoGuide.Step S(DoGuide.Kind k, float fx, float fy, float tx, float ty, float x, float y, int g = 0) => new DoGuide.Step(k, fx, fy, tx, ty, x, y, g);

        private static void BuildCrown(Transform root, Mesh crystal, Dictionary<string, Material> mats)
        {
            const SanctuaryZone B = SanctuaryZone.BambooCrown;
            ClimbPole(680.4f, 26.2f, 10.4f, 0, 0.45f); Deck(671.5f, 34f, 9f, B); ClimbPole(664.6f, 34f, 11f, 0, 0.6f, 8f); Deck(673.5f, 42.6f, 10f, B); BeatStep(683f, 44.8f, 0, B); BeatStep(679f, 47.1f, 1, B); BeatStep(683.2f, 49.4f, 0, B); Deck(674.5f, 51.6f, 11f, B); Wind(665.6f, 49f, 5.6f, 15.5f, 15f, "", -1, C(0.70f, 1f, 0.60f)); Deck(675f, 61f, 12f, B); Way(664f, 668f, 60f, B);
            BuildBeastEnemy(root, new Vector3(670f, 34f, 0f), EnemyArchetype.FerretNinja, mats); BuildBeastEnemy(root, new Vector3(675f, 42.6f, 0f), EnemyArchetype.LynxRonin, mats); BuildBeastEnemy(root, new Vector3(671.5f, 51.6f, 0f), EnemyArchetype.WolfArcher, mats); GoldString(659.5f, 45.2f, 3); Deck(659.5f, 43f, 4f, B);
            Voice(NoteId.Sol, 677f, 61f, false, "", 687.4f, 25f, 46f); Wind(684f, 26f, 4.6f, 38f, -8f, "", -1, C(0.8f, 1f, 0.6f));
            for (int i = 0; i < 16; i++) { float x = 657f + i * 2.7f, z = 6.5f + i * 5 % 7, y = x < 664f || z > 7f ? 10f : 24f; Bamboo(x, y + i % 3 * 2f, z, i, (y < 20f ? 3.0f : 2.2f) + i % 4 * 0.35f); } foreach (float x in new[] { 670.2f, 675.6f }) Place(ValleyMeshes.ClimbPoleStem(35f), _vm["Prop"], new Vector3(x, 25.7f, 2.3f)); // they carry all four decks and end under the highest
            for (float y = 34f; y < 64f; y += 9f) { MistSheet(_looks[SanctuaryZone.BambooPass].mist, 674f, y, 11f, 52f, 16f); MistSheet(_vm["ShaftWarm"], 670f, y + 6f, 6f, 6f, 26f, 22f); Lamp(new Vector3(674f, y + 3f, -2.2f), C(0.90f, 1f, 0.56f), 13f, 4f); }
            Guide(new Rect(656f, 23f, 34f, 50f), NoteId.Sol, S(DoGuide.Kind.Go, 672f, 26f, 676f, 28f, 678.6f, 26.2f), S(DoGuide.Kind.Climb, 680.4f, 26.4f, 680.4f, 34.6f, 673.6f, 34f), S(DoGuide.Kind.Climb, 664.6f, 34f, 664.6f, 43.2f, 671f, 42.6f), S(DoGuide.Kind.Drum, 677.4f, 42.6f, 680f, 47f, 683f, 44.8f, 0), S(DoGuide.Kind.Drum, 683f, 44.8f, 681f, 49f, 679f, 47.1f, 1), S(DoGuide.Kind.Drum, 679f, 47.1f, 681f, 51f, 683.2f, 49.4f, 0), S(DoGuide.Kind.Go, 683.2f, 49.4f, 681f, 53.6f, 677.6f, 51.6f), S(DoGuide.Kind.Wind, 665.6f, 50.4f, 665.6f, 62.6f, 671.6f, 61f), S(DoGuide.Kind.Go, 671.6f, 61f, 674f, 63f, 677f, 61f), S(DoGuide.Kind.Fall, 684f, 61f, 684f, 50f, 686f, 26.2f));
            Hint(676f, 683f, 26f, "The voice sings in the *crown* of the bamboo."); // the pole, the cloth and the echoes say the rest
            Deck(663.6f, 49.3f, 8f, B); Place(ValleyMeshes.ClimbPoleStem(47f), _vm["Prop"], new Vector3(661.6f, 1.9f, 2.3f)); Hint(660f, 670.4f, 50f, "Wind lifts an *open hat*. Leap into it and hold [F]."); Streamer(669.7f, 51.6f, 0.75f, new Vector2(667.9f, 53.4f), 2.7f); // whoever misses the first wind lands under it
            Trail("trail_crown_", P(674.6f, 27.4f), P(677.6f, 27.4f), P(680.4f, 28.3f), P(680.4f, 30.3f), P(680.4f, 32.3f), P(680.4f, 34.3f), P(678.2f, 36.9f), P(675.8f, 36.5f), P(664.6f, 36.4f), P(664.6f, 38.4f), P(664.6f, 40.4f), P(664.6f, 42.4f), P(667.2f, 45.0f), P(669.8f, 44.6f), P(680.6f, 46.0f), P(683f, 46.6f), P(681f, 48.9f), P(679f, 48.9f), P(681.2f, 51.2f), P(683.2f, 51.2f), P(680.6f, 53.8f), P(672.4f, 52.9f), P(670.2f, 53.0f), P(665.6f, 52.6f), P(665.6f, 55.0f), P(665.6f, 57.4f), P(665.6f, 59.8f), P(666.4f, 62.4f), P(669.2f, 63.6f), P(671.8f, 62.6f));
        }

        private static void BuildMoonWall(Transform root, Mesh crystal, Dictionary<string, Material> mats)
        {
            const SanctuaryZone M = SanctuaryZone.MoonWall; var look = _looks[SanctuaryZone.SummitPath];
            var m = new CaveMaker { Step = 0.5f, Fade = 13f, Puff = 0.9f, PuffWide = 5f, Relief = 0.9f, Paint = Stone(C(0.34f, 0.32f, 0.48f), C(0.50f, 0.47f, 0.62f)) };
            m.Hull(892f, 14f, 950f, 90.6f, 0.8f).Room(884f, 55f, 914f, 62.4f, 1.8f).Room(909.6f, 55f, 918f, 79f, 1.6f).Room(884f, 72f, 911.4f, 79f, 1.8f).Stone(906f, 63f, 912.6f, 66.4f, 0.5f).Calm(890f, 38f, 893.4f, 55.4f).Calm(890f, 80.4f, 893.4f, 96f).Calm(916.4f, 54f, 919.4f, 68f);
            Carve(m, "MoonWall", new Rect(888f, 12f, 48f, 82f), look.rock, 12, 1);
            WallMoon(Face("MoonWall")); foreach (var (a, b, y) in new[] { (892f, 910f, 55f), (910f, 918f, 55f), (909.6f, 912.6f, 66.4f), (892f, 911f, 72f) }) Way(a, b, y, M);
            ClimbWall(892f, 42.3f, 12.7f, -1, false, true, M); ClimbWall(918f, 55f, 12.4f, -1, false, false, M); BeatStep(916f, 68.6f, 0, M); BeatStep(914f, 70.9f, 1, M); ClimbWall(892f, 81.8f, 9.6f, -1, false, true, M);
            Land(SanctuaryZone.SummitPath, true, 0.6f, P(880.5f, 73.4f), P(887f, 73.6f)); Wind(877f, 70f, 4.6f, 16f, 15f, "", -1, C(0.70f, 0.76f, 1f)); Land(SanctuaryZone.SummitPath, true, 0.6f, P(866f, 83f), P(874.4f, 83.2f)); Hint(874.4f, 881f, 73.4f, "Wind lifts an *open hat*. Leap into it and hold [F]."); BeatStep(879.6f, 84.4f, 0, M); BeatStep(885.2f, 85.4f, 1, M);
            BuildSpiritSaveWell(root, new Vector3(897f, 72f, 0f), "MoonLedgeWell", "Moon Ledge Spirit Spring", false, crystal, mats);
            Heart(ValleyMeshes.TempleBell, 903f, 74.4f, 1.0f, "moon_chime", "THE MOON BELL RINGS", "From now on the wind carries the fallen back up.", 7, C(0.72f, 0.80f, 1f), new[] { Lamp(new Vector3(886f, 60f, -3f), C(0.66f, 0.76f, 1f), 20f, 5f), Lamp(new Vector3(886f, 76f, -3f), C(0.66f, 0.76f, 1f), 20f, 5f) }); Wind(888.8f, 42.4f, 3.8f, 33f, 16f, "moon_chime", -1, C(0.70f, 0.78f, 1f));
            BuildBeastEnemy(root, new Vector3(900f, 55f, 0f), EnemyArchetype.LynxRonin, mats); BuildBeastEnemy(root, new Vector3(911f, 55f, 0f), EnemyArchetype.BoarBrute, mats); BuildBeastEnemy(root, new Vector3(870f, 83.1f, 0f), EnemyArchetype.WolfArcher, mats); GoldString(867.4f, 87.6f, 4);
            foreach (var (x, y, r) in new[] { (896f, 58f, 12f), (905f, 58f, 12f), (914f, 60f, 12f), (914f, 69f, 12f), (906f, 75f, 12f), (895f, 75f, 12f) }) { Lamp(new Vector3(x, y, -1.8f), C(0.66f, 0.70f, 1f), r, 5f); Lamp(new Vector3(x + 2f, y + 1f, 2.6f), C(0.80f, 0.70f, 1f), r * 1.1f, 8f); }
            Hint(886f, 892f, 42f, "The path is gone. The *Moon Wall* is not. Climb with [W|LS]."); Hint(891f, 896f, 72f, "Out over the clouds: rock, wind, drums, wall. Listen for the *beat*.");
        }
    }
}

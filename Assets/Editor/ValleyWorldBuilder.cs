using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arpeggio.Editor
{
    /// <summary>
    /// Builds the connected valley of 01_MountainSanctuary: courtyard, four towns and the summit path.
    /// Left to right, about 940 m. All walkable surfaces are on z = 0.
    /// </summary>
    public static partial class ArpeggioSceneBuilder
    {
        private class Look
        {
            public SanctuaryZone zone;
            public Material ground, rock, leaf, mist;
            public Color stone, deep, grassLow, grassHigh, leafShade, leafSun, lamp;
        }

        private static Transform _valley;
        private static ValleyRoute _route;
        private static readonly List<MapPainting.WaterSpan> _waters = new List<MapPainting.WaterSpan>();
        private static List<ValleyRoute.Step> _mapSteps;
        private static List<OriWorldMapUI.Mark> _mapMarks;
        private static Dictionary<string, Material> _vm;
        private static Dictionary<SanctuaryZone, Look> _looks;
        private static int _serial;

        private const float KoiWaterY = 1.0f;

        private static Color C(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);
        private static Vector2 P(float x, float y) => new Vector2(x, y);
        private static float Rnd(System.Random g, float a, float b) => a + (float)g.NextDouble() * (b - a);

        // ==================== MATERIALS ====================
        /// <summary>For the other factories.</summary>
        public static Material SharedMaterial(string name, string shader) => MakeMat(name, Shader.Find(shader), Color.white);

        private static Material Painted(string name, Color tint, Color moss, float strata, float fog = 1f, float rim = 0.45f)
        {
            var m = MakeMat("Valley_" + name, Shader.Find("Arpeggio/Painted"), tint);
            m.SetColor("_MossColor", moss); m.SetFloat("_Strata", strata); m.SetFloat("_FogAmount", fog); m.SetFloat("_RimStrength", rim);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Leaves(string name, string texture, Color tint, Color shade, float wind, float cutoff = 0.42f)
        {
            string path = $"Assets/Textures/Foliage/{texture}.png";
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!imp.mipMapsPreserveCoverage || imp.wrapMode != TextureWrapMode.Clamp)
            {
                imp.wrapMode = TextureWrapMode.Clamp; imp.alphaIsTransparency = true; imp.mipmapEnabled = true;
                imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = 0.42f; imp.SaveAndReimport();
            }
            var m = MakeMat("Valley_" + name, Shader.Find("Arpeggio/Foliage"), tint);
            m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            m.SetColor("_ShadeColor", shade); m.SetFloat("_Wind", wind); m.SetFloat("_Cutoff", cutoff);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Mist(string name, Color c, bool shaft = false)
        {
            var m = MakeMat("Valley_" + name, Shader.Find("Arpeggio/Mist"), c);
            m.SetFloat("_Shaft", shaft ? 1f : 0f); m.SetFloat("_Dst", shaft ? 1f : 10f); m.SetFloat("_Scale", 1.6f); m.SetFloat("_Speed", 0.10f);
            m.renderQueue = 3000 + (shaft ? 5 : 0);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void PrepareValleyMaterials()
        {
            _serial = 0;
            CharacterFactory.Begin();
            _vm = new Dictionary<string, Material>
            {
                ["Prop"] = Painted("Prop", Color.white, C(0.34f, 0.46f, 0.30f), 0f),
                ["Spirit"] = Painted("Spirit", Color.white, C(0.13f, 0.03f, 0.20f), 0f, 0f, 0.9f),
                ["Koi"] = Painted("Koi", Color.white, Color.black, 0f, 0.4f, 0.7f),
                ["Grass"] = Leaves("Grass", "Leaf_Grass", Color.white, C(0.50f, 0.52f, 0.68f), 0.20f, 0.40f),
                ["Sakura"] = Leaves("Sakura", "Leaf_Sakura", Color.white, C(0.66f, 0.46f, 0.72f), 0.13f),
                ["Green"] = Leaves("Green", "Leaf_Green", Color.white, C(0.40f, 0.48f, 0.62f), 0.13f),
                ["Bamboo"] = Leaves("Bamboo", "Leaf_Bamboo", Color.white, C(0.44f, 0.56f, 0.56f), 0.24f, 0.36f),
                ["Dread"] = Mist("Dread", C(0.06f, 0.02f, 0.11f, 0.80f)),
                ["ShaftWarm"] = Mist("ShaftWarm", C(1f, 0.80f, 0.56f, 0.20f), true),
                ["ShaftCool"] = Mist("ShaftCool", C(0.72f, 0.80f, 1f, 0.13f), true),
            };
            var water = MakeMat("Valley_Water", Shader.Find("Arpeggio/Water"), Color.white);
            water.SetColor("_Deep", C(0.06f, 0.10f, 0.24f, 0.94f)); water.SetColor("_Shallow", C(0.18f, 0.36f, 0.52f, 0.84f)); water.SetColor("_Sky", C(0.80f, 0.46f, 0.52f)); water.SetColor("_Foam", C(1f, 0.92f, 0.91f)); water.SetFloat("_Clear", 0.55f); water.SetFloat("_Calm", 0f); EditorUtility.SetDirty(water);
            _vm["Water"] = water;

            Look L(SanctuaryZone z, Color stone, Color moss, Color grassLow, Color grassHigh, string leaf, Color leafShade, Color leafSun, Color mist, Color lamp)
            {
                return new Look
                {
                    zone = z, stone = stone, deep = stone * 0.16f, grassLow = grassLow, grassHigh = grassHigh, leafShade = leafShade, leafSun = leafSun, lamp = lamp, leaf = _vm[leaf],
                    ground = Painted("Ground_" + z, Color.white, moss, 0.6f), rock = Painted("Rock_" + z, stone * 1.15f, moss, 0.55f), mist = Mist("Mist_" + z, mist)
                };
            }
            var pinkShade = C(0.80f, 0.56f, 0.76f); var pinkSun = C(1.08f, 0.96f, 0.98f);
            _looks = new Dictionary<SanctuaryZone, Look>
            {
                [SanctuaryZone.Courtyard] = L(SanctuaryZone.Courtyard, C(0.52f, 0.42f, 0.46f), C(0.46f, 0.52f, 0.27f), C(0.30f, 0.36f, 0.22f), C(0.86f, 0.86f, 0.46f), "Sakura", pinkShade, pinkSun, C(1f, 0.74f, 0.68f, 0.42f), C(1f, 0.72f, 0.38f)),
                [SanctuaryZone.KoiLanterns] = L(SanctuaryZone.KoiLanterns, C(0.44f, 0.38f, 0.52f), C(0.32f, 0.44f, 0.36f), C(0.22f, 0.32f, 0.30f), C(0.62f, 0.72f, 0.54f), "Sakura", C(0.68f, 0.48f, 0.76f), C(1f, 0.84f, 0.92f), C(0.78f, 0.60f, 0.80f, 0.40f), C(1f, 0.58f, 0.28f)),
                [SanctuaryZone.WaterfallTemple] = L(SanctuaryZone.WaterfallTemple, C(0.36f, 0.44f, 0.46f), C(0.30f, 0.52f, 0.30f), C(0.18f, 0.36f, 0.28f), C(0.66f, 0.88f, 0.48f), "Green", C(0.34f, 0.56f, 0.46f), C(0.82f, 1.0f, 0.56f), C(0.54f, 0.88f, 0.88f, 0.42f), C(1f, 0.80f, 0.46f)),
                [SanctuaryZone.BambooPass] = L(SanctuaryZone.BambooPass, C(0.42f, 0.44f, 0.36f), C(0.42f, 0.56f, 0.24f), C(0.24f, 0.36f, 0.18f), C(0.78f, 0.90f, 0.42f), "Green", C(0.40f, 0.56f, 0.34f), C(0.90f, 1.0f, 0.50f), C(0.72f, 0.92f, 0.70f, 0.40f), C(0.86f, 1f, 0.52f)),
                [SanctuaryZone.PillowTown] = L(SanctuaryZone.PillowTown, C(0.46f, 0.40f, 0.62f), C(0.52f, 0.46f, 0.74f), C(0.50f, 0.40f, 0.80f), C(1.25f, 1.05f, 1.7f), "Sakura", C(0.62f, 0.50f, 0.86f), C(1f, 0.86f, 1.0f), C(0.76f, 0.70f, 1f, 0.46f), C(1f, 0.76f, 0.56f)),
                [SanctuaryZone.SummitPath] = L(SanctuaryZone.SummitPath, C(0.40f, 0.38f, 0.54f), C(0.36f, 0.42f, 0.52f), C(0.42f, 0.44f, 0.66f), C(1.1f, 1.08f, 1.45f), "Sakura", C(0.66f, 0.50f, 0.80f), C(1f, 0.86f, 0.96f), C(0.64f, 0.62f, 0.92f, 0.44f), C(1f, 0.74f, 0.44f)),
            };
        }

        // ==================== BUILDING BLOCKS ====================
        private static GameObject Place(Mesh mesh, Material mat, Vector3 pos, float yaw = 0f, float scale = 1f, Transform parent = null, bool shadow = true)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent != null ? parent : _valley, false);
            go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        private static Light Lamp(Vector3 pos, Color c, float range = 9f, float power = 2.6f, Transform parent = null)
        {
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.SetParent(parent != null ? parent : _valley, false); l.transform.localPosition = pos;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = power * 0.62f; l.shadows = LightShadows.None;
            return l;
        }

        private static void Note(float x0, float x1, float y0, float y1, ValleyRoute.Kind kind, SanctuaryZone zone)
        {
            if (_route != null) _route.steps.Add(new ValleyRoute.Step { x0 = x0, x1 = x1, y0 = y0, y1 = y1, kind = kind, zone = zone });
        }

        private static BoxCollider Solid(string name, Vector3 center, Vector3 size, Transform parent = null)
        {
            var go = new GameObject(name); go.transform.SetParent(parent != null ? parent : _valley, false); go.transform.localPosition = center;
            var b = go.AddComponent<BoxCollider>(); b.size = size; return b;
        }

        private static void Tree(Look look, float x, float y, float z, int kind, float scale, float yaw)
        {
            // Six shapes are shared by the whole valley.
            float[] h = { 8.2f, 10.5f, 7.0f, 9.4f, 6.2f, 11.5f }, spread = { 3.6f, 4.6f, 3.4f, 3.2f, 2.8f, 5.2f }, lean = { 0.5f, -0.35f, 0.8f, -0.6f, 0.2f, 0.3f };
            int k = kind % 6; bool pink = look.leaf == _vm["Sakura"];
            int id = k + (pink ? 0 : 10);
            var (wood, leaves) = ValleyMeshes.Tree(id, h[k], spread[k], lean[k], C(0.34f, 0.23f, 0.24f, 0f), pink ? C(0.80f, 0.56f, 0.76f) : C(0.36f, 0.56f, 0.42f), pink ? C(1.08f, 0.96f, 0.98f) : C(0.86f, 1.0f, 0.54f));
            var t = Place(wood, _vm["Prop"], new Vector3(x, y, z), yaw, scale); t.name = "Tree";
            Place(leaves, look.leaf, Vector3.zero, 0f, 1f, t.transform);
        }

        private static void Bamboo(float x, float y, float z, int kind, float scale)
        {
            var (wood, leaves) = ValleyMeshes.Bamboo(kind % 4, BambooTall(kind % 4));
            var t = Place(wood, _vm["Prop"], new Vector3(x, y, z), 0f, scale); t.name = "Bamboo";
            Place(leaves, _vm["Bamboo"], Vector3.zero, 0f, 1f, t.transform);
        }

        private static float BambooTall(int kind) => 13f + kind;

        /// <summary>Stakes across the road that only Wind Dash breaks.</summary>
        private static void Barricade(float x, float y, int id)
        {
            var go = new GameObject($"WindBarricade_{id}"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, y, 0f); var wall = go.AddComponent<BoxCollider>(); wall.center = new Vector3(0f, 4.6f, 0f); wall.size = new Vector3(2.7f, 9.6f, 5f); var parts = new List<Transform>(); int n = id * 10;
            void S(float len, float px, float py, float pz, float lean) { var s = Place(ValleyMeshes.Stake(len, n++ % 5), _vm["Prop"], new Vector3(px, py, pz), 0f, 1f, go.transform); s.transform.localRotation = Quaternion.Euler(0f, 0f, lean); parts.Add(s.transform); }
            S(7.0f, -1.55f, -0.45f, -0.95f, -28f); S(6.7f, 1.50f, -0.45f, -1.25f, 29f); S(6.9f, -0.42f, -0.5f, 0f, -3f); S(6.5f, 0.38f, -0.5f, 0.32f, 4f); S(6.4f, -1.45f, -0.45f, 1.15f, -26f); S(6.8f, 1.52f, -0.45f, 1.45f, 28f);
            S(2.3f, 0.35f, 0.55f, -0.62f, 58f); S(2.3f, -0.35f, 0.95f, -0.50f, -58f); S(2.2f, 0.35f, 0.75f, 0.72f, 60f); S(2.2f, -0.35f, 0.45f, 0.80f, -60f);
            foreach (var (px, py, pz, k) in new[] { (0f, 2.42f, -1.10f, 1f), (0.02f, 2.45f, 1.30f, 1f), (0f, 0.85f, 0.10f, 1.25f), (-0.02f, 4.6f, 0.16f, 1.05f) }) parts.Add(Place(ValleyMeshes.Lashing, _vm["Prop"], new Vector3(px, py, pz), 0f, k, go.transform).transform);
            var rags = new Transform[3]; for (int i = 0; i < 3; i++) rags[i] = Place(ValleyMeshes.WindRag(i), _vm["Prop"], new[] { new Vector3(0.05f, 2.75f, -1.50f), new Vector3(-0.62f, 6.0f, -0.05f), new Vector3(1.10f, 4.95f, -1.0f) }[i], 0f, i == 0 ? 1f : 0.8f, go.transform, false).transform;
            Lamp(new Vector3(0f, 3.2f, -2.6f), C(0.55f, 0.90f, 1f), 6.5f, 2.2f, go.transform); go.AddComponent<WindBarricade>().Configure("barricade_" + id, wall, parts.ToArray(), rags);
        }

        private static GameObject Rock(Look look, Vector3 pos, Vector3 size, int kind, float yaw)
        {
            var r = Place(ValleyMeshes.Rock(kind % 7), look.rock, pos, yaw); r.transform.localScale = size * 0.5f; r.name = "Rock"; return r;
        }

        /// <summary>A rock whose summit, right under x and z, is exactly at top, so whatever stands there has ground.</summary>
        private static GameObject Crag(Look look, float x, float top, float z, Vector3 size, int kind, float yaw)
        {
            var verts = ValleyMeshes.Rock(kind % 7).vertices; float peak = verts[verts.Length - 1].y * size.y * 0.5f; return Rock(look, new Vector3(x, top - peak + 0.35f, z), size, kind, yaw);
        }

        /// <summary>One walkable piece of land with grass, trees and stones on it.</summary>
        private static float _landDepth = 24f; // how far a cliff reaches down
        private static float Land(SanctuaryZone zone, bool floating, float dress, params Vector2[] prof)
        {
            var look = _looks[zone]; int id = ++_serial; var g = new System.Random(id * 131 + 17);
            float x0 = prof[0].x, x1 = prof[prof.Length - 1].x, w = x1 - x0, back = floating ? 3.6f : 7.5f, depth = floating ? Mathf.Clamp(w * 0.62f, 5f, 11f) : _landDepth;
            var go = Place(ValleyMeshes.Cliff($"Cliff_{id}", prof, floating, depth, back, look.stone, look.deep), look.ground, Vector3.zero); go.name = $"Land_{zone}_{id}";
            go.AddComponent<MeshCollider>().sharedMesh = ValleyMeshes.CliffCollider($"CliffCol_{id}", prof, floating ? 1.6f : _landDepth - 4f);
            var grass = ValleyMeshes.Grass($"Grass_{id}", prof, back, look.grassLow, look.grassHigh, id, 1f);
            if (grass != null) Place(grass, _vm["Grass"], Vector3.zero, 0f, 1f, go.transform, false);
            Note(x0, x1, prof[0].y, prof[prof.Length - 1].y, ValleyRoute.Kind.Ground, zone);

            float Y(float x, float z) => ValleyMeshes.Height(prof, x) + (floating ? 0f : Mathf.Max(0f, z - 2.2f) * 0.13f);
            int before = _valley.childCount;
            if (dress > 0f)
            {
                // Rear hedge: stones, bushes and trees, dense enough that the land never ends in a bare edge.
                for (float x = x0 + 1.2f; x < x1 - 0.8f; x += Rnd(g, 1.9f, 3.6f) / dress)
                {
                    double roll = g.NextDouble(); float z = Rnd(g, 3.0f, back - 0.6f);
                    if (roll < 0.30) { float s = Rnd(g, 0.9f, floating ? 1.5f : 2.5f); Rock(look, new Vector3(x, Y(x, z) + s * 0.12f, z), new Vector3(s * Rnd(g, 1f, 1.5f), s, s), g.Next(7), Rnd(g, 0f, 360f)); }
                    else if (roll < 0.72) Place(ValleyMeshes.Bush(g.Next(3), look.leafShade, look.leafSun), look.leaf, new Vector3(x, Y(x, z) - 0.15f, z), Rnd(g, -30f, 30f), Rnd(g, 0.8f, 1.35f));
                }
                if (zone != SanctuaryZone.BambooPass)
                    for (float x = x0 + Rnd(g, 2f, 5f); x < x1 - 1.5f; x += Rnd(g, 7f, 12.5f) / dress)
                    { float z = floating ? 2.9f : Rnd(g, 3.8f, 6.6f); Tree(look, x, Y(x, z) - 0.1f, z, g.Next(6), Rnd(g, 0.72f, 1.05f) * (floating ? 0.72f : 1f), Rnd(g, -35f, 35f)); }
                else
                    for (float x = x0 + 1f; x < x1; x += Rnd(g, 4.5f, 8f)) { float z = Rnd(g, 3.4f, 7f); Bamboo(x, Y(x, z), z, g.Next(4), Rnd(g, 0.8f, 1.1f)); }
            }
            Scattered(before, back - 0.4f); return Y((x0 + x1) * 0.5f, 0f);
        }

        private static void StoneLamp(SanctuaryZone zone, float x, float y, float z = 2.0f)
        {
            Place(ValleyMeshes.StoneLantern, _vm["Prop"], new Vector3(x, y, z)); Lamp(new Vector3(x, y + 1.75f, z - 0.9f), _looks[zone].lamp, 8.5f, 5f);
        }

        private static void LanternRow(float x0, float x1, float y0, float y1, float z, int count, int seed, bool posts = true)
        {
            float span = x1 - x0; var s = Place(ValleyMeshes.LanternString(Mathf.Round(span), count, seed), _vm["Prop"], new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z));
            s.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(y1 - y0, span) * Mathf.Rad2Deg);
            if (posts) { Place(ValleyMeshes.Post(5f), _vm["Prop"], new Vector3(x0, y0 - 5f, z)); Place(ValleyMeshes.Post(5f), _vm["Prop"], new Vector3(x1, y1 - 5f, z)); }
            Lamp(new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f - span * 0.08f, z - 1f), C(1f, 0.60f, 0.32f), Mathf.Max(9f, span * 0.8f), 5f);
        }

        private static void House(float cx, float ridgeY, float width, int style, SanctuaryZone zone, float baseY)
        {
            float h = ridgeY - baseY;
            Place(ValleyMeshes.House(width, Mathf.Round(h), style), _vm["Prop"], new Vector3(cx, ridgeY, 0f)).name = "House";
            Solid("RoofRidge", new Vector3(cx, ridgeY - h * 0.5f, 0f), new Vector3(width, h, 2f));
            Lamp(new Vector3(cx, ridgeY - 3.0f, -4.2f), C(1f, 0.56f, 0.30f), 9f, 5f);
            Note(cx - width * 0.5f, cx + width * 0.5f, ridgeY, ridgeY, ValleyRoute.Kind.Roof, zone);
        }

        private static void Boat(float x, float phase, float drift)
        {
            var go = Place(ValleyMeshes.Boat, _vm["Prop"], new Vector3(x, KoiWaterY + 0.85f, 0f)); go.name = "Boat";
            Solid("Deck", new Vector3(0f, -0.25f, 0f), new Vector3(5.8f, 0.5f, 2f), go.transform);
            go.AddComponent<SwayingBoat>().Configure(drift, 0.14f, 0.75f, phase);
            Lamp(new Vector3(-1.75f, 1.9f, -0.2f), C(1f, 0.56f, 0.28f), 7.5f, 5f, go.transform);
            Note(x - 2.9f, x + 2.9f, KoiWaterY + 0.85f, KoiWaterY + 0.85f, ValleyRoute.Kind.Boat, SanctuaryZone.KoiLanterns);
        }

        private static CollapsingPlatform Raft(float cx, float y)
        {
            var go = new GameObject("BambooRaft"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(cx, y, 0f);
            var vis = new GameObject("Visual").transform; vis.SetParent(go.transform, false);
            Place(ValleyMeshes.Raft(7f), _vm["Prop"], Vector3.zero, 0f, 1f, vis);
            var col = Solid("Deck", new Vector3(0f, -0.25f, 0f), new Vector3(7f, 0.5f, 2f), go.transform);
            var c = go.AddComponent<CollapsingPlatform>(); c.Configure(vis, col, 1.0f);
            Note(cx - 3.5f, cx + 3.5f, y, y, ValleyRoute.Kind.Raft, SanctuaryZone.BambooPass);
            return c;
        }

        private static void Pad(bool drum, float x, float y, float velocity, int step, int style, SanctuaryZone zone)
        {
            var go = new GameObject(drum ? "WindDrum" : "Pillow"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, y, 0f);
            var vis = Place(drum ? ValleyMeshes.Drum : ValleyMeshes.Pillow(style), _vm["Prop"], Vector3.zero, 0f, 1f, go.transform);
            if (drum) { var wide = new GameObject("Scale").transform; wide.SetParent(go.transform, false); wide.localScale = new Vector3(1.4f, 1f, 1.15f); vis.transform.SetParent(wide, false); }
            float half = drum ? 2.15f : 2.7f;
            var t = go.AddComponent<BoxCollider>(); t.isTrigger = true; t.center = new Vector3(0f, 0.15f, 0f); t.size = new Vector3(half * 2f, 0.6f, 2.4f);
            Solid("Body", new Vector3(0f, -0.75f, 0f), new Vector3(half * 2f - 0.2f, 1.2f, 2f), go.transform);
            go.AddComponent<BouncePad>().Configure(velocity, step, vis.transform, drum ? C(0.6f, 1f, 0.72f) : C(1f, 0.84f, 0.95f));
            Lamp(new Vector3(0f, 1.6f, -1.6f), drum ? C(0.55f, 1f, 0.68f) : C(1f, 0.78f, 0.92f), 6f, 1.6f, go.transform);
            Note(x - half, x + half, y, y, ValleyRoute.Kind.Pad, zone);
        }

        private static void Hazard(float x0, float x1, float top, Color splash, bool gentle = false, float deep = 6f)
        {
            var b = Solid("Hazard", new Vector3((x0 + x1) * 0.5f, top - deep * 0.5f, 0f), new Vector3(x1 - x0, deep, 6f)); b.isTrigger = true;
            b.gameObject.AddComponent<HazardVolume>().Configure(splash, gentle);
        }

        private static void Water(float x0, float x1, float y, float left = 0f, float right = 0f)
        {
            var pen = new MeshPen(); float w = x1 - x0; const float shore = 9f; // uv.x of the surface is how solid it is
            for (float x = 0f; x < w - 0.01f; x += 20f)
            {
                float a = x, b = Mathf.Min(w, x + 20f);
                int i = pen.Vert(new Vector3(a, -14f, -3.6f), Vector3.back, null, new Vector2(0f, 0f)); pen.Vert(new Vector3(b, -14f, -3.6f), Vector3.back, null, new Vector2(1f, 0f)); pen.Vert(new Vector3(b, 0f, -3.6f), Vector3.back, null, new Vector2(1f, 1f)); pen.Vert(new Vector3(a, 0f, -3.6f), Vector3.back, null, new Vector2(0f, 1f));
                pen.Quad(i, i + 1, i + 2, i + 3);
            }
            void Sheet(float a, float b, float z0, float z1, float ka, float kb) { int i = pen.Vert(new Vector3(a, 0f, z0), Vector3.up, null, new Vector2(ka, 0f)); pen.Vert(new Vector3(b, 0f, z0), Vector3.up, null, new Vector2(kb, 0f)); pen.Vert(new Vector3(b, 0f, z1), Vector3.up, null, new Vector2(kb, 1f)); pen.Vert(new Vector3(a, 0f, z1), Vector3.up, null, new Vector2(ka, 1f)); pen.Quad(i, i + 1, i + 2, i + 3); }
            for (float x = 0f; x < w - 0.01f; x += 20f) { float b = Mathf.Min(w, x + 20f); Sheet(x, b, -3.6f, 46f, 1f, 1f); Sheet(x, b, -14f, -3.6f, 1f, 1f); }
            // Behind the shores the lake goes on, so it never ends in a straight edge.
            foreach (float side in new[] { -1f, 1f }) { float e = side < 0f ? 0f : w, reach = side < 0f ? left : right; if (reach <= 0f) continue; float mid = e + side * Mathf.Max(0f, reach - 10f), far = e + side * reach; if (side < 0f) { Sheet(mid, e, -3.6f, 46f, 1f, 1f); Sheet(far, mid, -3.6f, 46f, 0f, 1f); } else { Sheet(e, mid, -3.6f, 46f, 1f, 1f); Sheet(mid, far, -3.6f, 46f, 1f, 0f); } }
            Sheet(-shore, 0f, -14f, -3.6f, 0f, 1f); Sheet(w, w + shore, -14f, -3.6f, 1f, 0f);
            Place(ValleyMeshes.Get($"Water_{x0:F0}", () => pen), _vm["Water"], new Vector3(x0, y, 0f), 0f, 1f, null, false).name = "Water";
            Hazard(x0, x1, y - 0.35f, C(0.70f, 0.92f, 1f));
            _waters.Add(new MapPainting.WaterSpan { x0 = x0, x1 = x1, y = y });
        }

        private static void MistSheet(Material mat, float x, float y, float z, float w, float h, float roll = 0f)
        {
            var q = Prim(PrimitiveType.Quad, _valley, new Vector3(x, y, z), new Vector3(w, h, 1f), mat, false); q.name = "Mist";
            q.transform.localRotation = Quaternion.Euler(0f, 0f, roll); var r = q.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }

        private static void Fall(float x, float yTop, float yBottom, float z, float w)
        {
            var q = Prim(PrimitiveType.Quad, _valley, new Vector3(x, (yTop + yBottom) * 0.5f, z), new Vector3(w, yTop - yBottom, 1f), _sceneMats["AnimatedWaterfall"], false); q.name = "Waterfall"; q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>A far fall that comes out of its rock: the top bends back into the stone.</summary>
        private static void Spring(float x, float yTop, float yBottom, float z, float w)
        {
            float h = Mathf.Round(yTop - yBottom); w = Mathf.Round(w * 2f) * 0.5f;
            var mesh = ValleyMeshes.Get($"Spring_{w:F1}_{h:F0}", () =>
            {
                var pen = new MeshPen(); const int n = 26, m = 8;
                for (int i = 0; i < n; i++) for (int k = 0; k < m; k++)
                {
                    Vector3 At(int a, int b) { float v = a / (float)n, u = b / (float)m, up = Mathf.Clamp01((v * h - (h - 6f)) / 6f); return new Vector3((u - 0.5f) * w * (1f - 0.35f * up * up), v * h - up * up * up * 1.6f - (u - 0.5f) * (u - 0.5f) * up * 3f, up * up * up * 7f); }
                    int o = pen.V.Count; foreach (var (a, b) in new[] { (i, k), (i + 1, k), (i + 1, k + 1), (i, k + 1) }) { pen.V.Add(At(a, b)); pen.N.Add(Vector3.back); pen.C.Add(Color.white); pen.UV.Add(new Vector2(b / (float)m, a / (float)n)); } pen.T.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
                }
                return pen;
            });
            var q = Place(mesh, _sceneMats["AnimatedWaterfall"], new Vector3(x, yBottom, z), 0f, 1f, null, false); q.name = "Waterfall"; q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static ResonanceBellTarget GoldenBell(float x, float y, bool low, string flag, string message, float groundY)
        {
            var bell = new GameObject("GoldenBell"); bell.transform.SetParent(_valley, false); bell.transform.localPosition = new Vector3(x, y, 0f);
            var sc = bell.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 1.5f;
            var vis = Place(ValleyMeshes.TempleBell, _vm["Prop"], new Vector3(0f, 0f, 1.9f), 0f, 1.15f, bell.transform); Lamp(new Vector3(0f, -0.4f, -0.6f), C(1f, 0.82f, 0.40f), 8f, 1.6f, bell.transform);
            var b = bell.AddComponent<ResonanceBellTarget>(); b.Configure(vis.GetComponent<Renderer>(), NoteId.Mi); b.ConfigureBell(flag, low, message);
            Place(ValleyMeshes.BellFrame(Mathf.Round(y - groundY)), _vm["Prop"], new Vector3(x, y, 1.9f)).name = "BellFrame";
            return b;
        }

        private static void Curtain(float x, float groundY, ResonanceBellTarget bell, float tall = 17f)
        {
            var go = new GameObject("WaterCurtain"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, groundY, 0f);
            var wall = Solid("Wall", new Vector3(0f, 9f, 0f), new Vector3(1.1f, 20f, 5f), go.transform);
            var sheet = new GameObject("Sheet").transform; sheet.SetParent(go.transform, false); sheet.localPosition = new Vector3(0f, tall * 0.5f - 0.7f, 0f); sheet.localScale = new Vector3(3.2f, tall + 0.4f, 1f);
            foreach (float z in tall < 10f ? new[] { -0.8f, 0.4f, 1.6f } : new[] { -2.3f, -0.6f, 1.2f }) { var q = Prim(PrimitiveType.Quad, sheet, new Vector3(z * 0.08f, 0f, z), Vector3.one, _sceneMats["AnimatedWaterfall"], false); q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }
            var l = Lamp(new Vector3(-1f, 1.6f, -2.5f), C(0.45f, 0.95f, 1f), 9f, 2.6f, go.transform);
            go.AddComponent<WaterCurtain>().Configure(bell, wall, sheet, l);
            foreach (var (px, pz, ps) in new[] { (-1.3f, -1.4f, 0.30f), (0.2f, -2.2f, 0.36f), (1.4f, -1.2f, 0.28f), (-0.4f, 0.6f, 0.34f), (0.9f, 1.4f, 0.32f) }) { var foam = Place(ValleyMeshes.Cloud(Mathf.RoundToInt(x + px * 3f) & 3), _vm["Prop"], new Vector3(px, -0.55f, pz * (tall < 10f ? 0.6f : 1f)), px * 60f, ps, sheet.parent, false); foam.name = "Foam"; foam.transform.SetParent(sheet, true); }
            if (tall < 10f) return;
            // The rock mouth the water pours from
            var look = _looks[SanctuaryZone.WaterfallTemple]; Rock(look, new Vector3(0f, 0f, 0f), new Vector3(7f, 4.5f, 7f), 3, 40f).transform.position = new Vector3(x, groundY + 17.2f, 1.6f);
        }

        private static Mesh NoteMesh() => ValleyMeshes.Get("NoteGlyph3D", () =>
        {
            var pen = new MeshPen(); pen.Ink(MeshPen.Rgb(1f, 0.80f, 0.32f), 0.7f);
            pen.Ellipsoid(new Vector3(-0.2f, -0.45f, 0f), new Vector3(0.36f, 0.27f, 0.20f), 18, 12);
            pen.Rod(new Vector3(0.12f, -0.42f, 0f), new Vector3(0.12f, 0.78f, 0f), 0.06f, 0.06f, 10);
            pen.Tube(new[] { new Vector3(0.12f, 0.74f, 0f), new Vector3(0.34f, 0.60f, 0f), new Vector3(0.52f, 0.36f, 0f), new Vector3(0.46f, 0.08f, 0f) }, t => Mathf.Lerp(0.13f, 0.03f, t), 9, null, true, 0.6f);
            return pen;
        });

        internal static Renderer GlyphNote(Transform parent, Vector3 at, float size, Material mat)
        {
            var g = new GameObject("GlyphNote"); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localScale = Vector3.one * size; g.AddComponent<MeshFilter>().sharedMesh = NoteMesh(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; return r;
        }

        /// <summary>Teaching line shown while the cat stands between x0 and x1.</summary>
        private static void Hint(float x0, float x1, float y, string text, string doneFlag = "", int ability = -1, string locked = "")
        {
            var b = Solid("Hint", new Vector3((x0 + x1) * 0.5f, y + 5f, 0f), new Vector3(x1 - x0, 14f, 4f)); b.isTrigger = true;
            b.gameObject.AddComponent<HintSpot>().Configure(text, doneFlag, ability, locked);
        }

        private static SacredNotePickup Voice(NoteId note, float x, float groundY, bool sealedStart, string hint, float wallX = float.NaN, float wallY = 0f, float wallTall = 20f)
        {
            var go = new GameObject($"SacredNote_{note}"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, groundY + 1.7f, 0f);
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(1.8f, 14f, 3f); bc.center = new Vector3(0f, 4f, 0f); // tall: nobody jumps past a voice
            var body = Place(NoteMesh(), Gold(), Vector3.zero, 0f, 1.15f, go.transform, false);
            body.name = "Glyph"; Lamp(new Vector3(0f, 0f, -1f), C(1f, 0.84f, 0.42f), 10f, 7f, go.transform);
            GameObject seal = sealedStart ? Prim(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * 2.9f, _sceneMats["VioletSeal"], false) : null;
            var wall = Prim(PrimitiveType.Cube, _valley, float.IsNaN(wallX) ? new Vector3(x + 3.4f, groundY + 9f, 0f) : new Vector3(wallX, wallY + wallTall * 0.5f - 1f, 0f), new Vector3(0.35f, wallTall, 5f), _sceneMats["VioletBarrier"], true); wall.name = "SilenceWall"; wall.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var pick = go.AddComponent<SacredNotePickup>(); pick.Configure(note, sealedStart, seal, null); pick.ConfigureRoad(hint, wall);
            return pick;
        }

        private static void WindChime(float x, float y, int step)
        {
            var go = new GameObject("WindChime"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, y, 0f);
            var sc = go.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 2.9f;
            var body = Place(ValleyMeshes.WindChime, _vm["Prop"], Vector3.zero, 0f, 1.35f, go.transform, false);
            var halo = new GameObject("Halo").transform; halo.SetParent(go.transform, false); Lamp(Vector3.back * 1.2f, C(1f, 0.86f, 0.46f), 7f, 4.5f, go.transform);
            go.AddComponent<ChimeBounceBell>().Configure(step, body.GetComponent<Renderer>(), halo, 15.6f);
        }

        // ==================== DISTANCE ====================
        private static void Pillar(Look look, System.Random g, float x, float top, float z, float width, bool tree)
        {
            Crag(look, x, top, z, new Vector3(width, 32f, width * 0.8f), g.Next(7), Rnd(g, 0f, 360f));
            Rock(look, new Vector3(x + width * 0.35f, top - 19f, z - 1f), new Vector3(width * 0.8f, 30f, width * 0.7f), g.Next(7), Rnd(g, 0f, 360f));
            if (tree) Tree(look, x, top + 0.2f, z, g.Next(6), Rnd(g, 0.9f, 1.5f), Rnd(g, -40f, 40f));
        }

        private static void Distance(SanctuaryZone zone, float x0, float x1, System.Func<float, float> level, int seed)
        {
            var look = _looks[zone]; var g = new System.Random(seed);
            for (float x = x0; x < x1; x += Rnd(g, 11f, 19f))
            {
                float z = Rnd(g, 15f, 36f), y = level(x);
                if (zone == SanctuaryZone.KoiLanterns)
                {
                    if (g.NextDouble() < 0.6) { float ridge = KoiWaterY + 5f + g.Next(3); int st = g.Next(4); Place(ValleyMeshes.House(12f, 7f, st), _vm["Prop"], new Vector3(x, ridge, z), Rnd(g, -24f, 24f), 1.05f).name = "FarHouse"; }
                    else if (g.NextDouble() < 0.5) Place(ValleyMeshes.Pagoda(4), _vm["Prop"], new Vector3(x, KoiWaterY - 0.5f, z + 6f), Rnd(g, 0f, 40f), 1.15f);
                    else Pillar(look, g, x, KoiWaterY + Rnd(g, 2f, 5f), z + 4f, Rnd(g, 9f, 14f), true);
                    if (g.NextDouble() < 0.7) { var fb = Place(ValleyMeshes.Boat, _vm["Prop"], new Vector3(x + 6f, KoiWaterY + 0.8f, Rnd(g, 7f, 13f)), Rnd(g, -30f, 30f), 0.95f); fb.name = "FarBoat"; fb.AddComponent<SwayingBoat>().Scenery().Configure(0.2f, 0.07f, 0.6f, x); }
                    if (g.NextDouble() < 0.5) LanternRow(x - 8f, x + 8f, KoiWaterY + 7.5f, KoiWaterY + 8.5f, Rnd(g, 9f, 14f), 7, g.Next(3), false);
                }
                else if (zone == SanctuaryZone.BambooPass)
                {
                    Pillar(look, g, x, y - Rnd(g, 4f, 10f), z, Rnd(g, 9f, 15f), false);
                    for (int k = 0; k < 2; k++) { float bx = x + Rnd(g, -7f, 7f), bz = Rnd(g, 14f, 26f); Bamboo(bx, y - 15f, bz, g.Next(4), Rnd(g, 1.7f, 2.2f)); Crag(look, bx, y - 14.4f, bz, new Vector3(15f, 25f, 10f), g.Next(7), Rnd(g, 0f, 360f)); }
                }
                else if (zone == SanctuaryZone.PillowTown)
                {
                    for (int k = 0; k < 2; k++) Place(ValleyMeshes.Cloud(g.Next(4)), _vm["Prop"], new Vector3(x + Rnd(g, -7f, 7f), y - Rnd(g, 6f, 13f), Rnd(g, 8f, 30f)), Rnd(g, -20f, 20f), Rnd(g, 1.1f, 2.2f), null, false);
                    if (g.NextDouble() < 0.55) { float ry = y + Rnd(g, -3f, 4f); Place(ValleyMeshes.House(12f, 7f, 3), _vm["Prop"], new Vector3(x, ry, z), Rnd(g, -20f, 20f), 0.95f); Place(ValleyMeshes.Cloud(g.Next(4)), _vm["Prop"], new Vector3(x, ry - 8f, z - 3f), 0f, 1.8f, null, false); }
                    if (g.NextDouble() < 0.5) LanternRow(x - 7f, x + 9f, y + 7f, y + 9f, Rnd(g, 7f, 13f), 6, g.Next(3), false);
                }
                else
                {
                    Pillar(look, g, x, y + Rnd(g, -7f, 5f), z, Rnd(g, 8f, 15f), g.NextDouble() < 0.8);
                    if (g.NextDouble() < 0.35) { float py = y + Rnd(g, -5f, 1f); Place(ValleyMeshes.Pagoda(3 + g.Next(2)), _vm["Prop"], new Vector3(x + 7f, py, z + 5f), Rnd(g, 0f, 45f), 1.1f); Crag(look, x + 7f, py, z + 5f, new Vector3(17f, 30f, 14f), g.Next(7), Rnd(g, 0f, 360f)); }
                    if (zone == SanctuaryZone.WaterfallTemple) { float ft = y + Rnd(g, 6f, 14f), fw = Rnd(g, 4f, 8f); Spring(x + 5f, ft - 1.5f, y - 20f, z - 2.4f, fw * 0.62f); Crag(look, x + 5f, ft + 1.2f, z + 2.2f, new Vector3(fw * 2.6f, 44f, 9f), g.Next(7), Rnd(g, 0f, 360f)); }
                }
            }
            for (float x = x0; x < x1; x += 26f)
            {
                float y = level(x); MistSheet(look.mist, x, y - 5f, 11f, 60f, 15f); MistSheet(look.mist, x + 12f, y - 1f, 25f, 80f, 24f);
                bool cool = zone == SanctuaryZone.PillowTown || zone == SanctuaryZone.SummitPath;
                if (zone != SanctuaryZone.KoiLanterns) MistSheet(_vm[cool ? "ShaftCool" : "ShaftWarm"], x + 9f, y + 6f, 8f, 7f, 30f, 24f);
            }
        }

        // ==================== THE VALLEY ====================
        private static Dictionary<string, Material> _sceneMats;

        /// <summary>Points the building blocks at a scene root. The menu and the summit use the same kit.</summary>
        private static void UseValleyKit(Transform root, Dictionary<string, Material> mats)
        {
            _valley = root; _sceneMats = mats; _route = null;
        }

        private static SanctumGate BuildValley(Transform root, Mesh crystalMesh, Dictionary<string, Material> mats)
        {
            UseValleyKit(root, mats);
            _route = root.gameObject.AddComponent<ValleyRoute>();
            _waters.Clear(); _scatter.Clear();

            // ---- 1. Sakura Courtyard: play Do, the stones rise
            const SanctuaryZone A = SanctuaryZone.Courtyard;
            Land(A, false, 1f, P(-20f, 4.4f), P(-10f, 3.7f), P(0f, 3.2f), P(10f, 3.0f), P(18f, 3.2f), P(25f, 3.0f));
            BuildSpiritSaveWell(root, new Vector3(-3f, 3.4f, 0f), "CourtyardWell", "Courtyard Spirit Spring", true, crystalMesh, mats);
            Place(ValleyMeshes.Torii, _vm["Prop"], new Vector3(8.5f, 3.0f, 2.6f)); StoneLamp(A, 2.4f, 3.1f); StoneLamp(A, 17.6f, 3.2f);
            LanternRow(-14f, -6.2f, 8.5f, 8.2f, 2.6f, 5, 1);
            var stones = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float x = 29.2f + i * 5f; var s = Place(ValleyMeshes.SteppingStone(i), _looks[A].rock, new Vector3(x, 3.0f, 0f), i * 7f); s.name = $"DoStone_{i}"; stones[i] = s.transform;
                Solid("Top", new Vector3(0f, -1f, 0f), new Vector3(3.0f, 2f, 2f), s.transform).transform.localRotation = Quaternion.Euler(0f, -i * 7f, 0f);
                Note(x - 1.5f, x + 1.5f, 3f, 3f, ValleyRoute.Kind.Stone, A);
            }
            var doSpot = new GameObject("DoShrine"); doSpot.transform.SetParent(root, false); doSpot.transform.localPosition = new Vector3(21.5f, 3.1f, 0f);
            var dt = doSpot.AddComponent<BoxCollider>(); dt.isTrigger = true; dt.size = new Vector3(6.5f, 6f, 4f); dt.center = Vector3.up * 2f; 
            var bridge = doSpot.AddComponent<DoStoneBridge>(); bridge.Configure(stones, 4.6f);
            // The shore: a pedestal with a big golden Do, a closed edge, and notes glowing over the sleeping stones.
            Rock(_looks[A], new Vector3(22f, 3.2f, 1.7f), new Vector3(2.4f, 1.5f, 1.8f), 2, 20f);
            var bigNote = Place(NoteMesh(), Gold(), new Vector3(22f, 5.9f, 1.4f), 0f, 1.5f, null, false).transform; Lamp(new Vector3(22f, 5.6f, 0f), C(1f, 0.84f, 0.42f), 10f, 7f);
            var shore = Solid("ShoreWall", new Vector3(24.7f, 9f, 0f), new Vector3(0.4f, 16f, 5f));
            var ghosts = new Transform[4]; for (int i = 0; i < 4; i++) ghosts[i] = Place(NoteMesh(), Gold(), new Vector3(29.2f + i * 5f, 2.6f, 0f), 0f, 0.8f, null, false).transform;
            bridge.ConfigureGuide(shore, bigNote, ghosts);
            Hint(18f, 25f, 3f, "The path sleeps under the water. Play *Do* by the golden note.", DoStoneBridge.Flag);
            Water(24f, 50f, 1.2f, 46f, 16f);
            Land(A, false, 1f, P(48.6f, 3.0f), P(56f, 3.6f), P(64f, 4.3f), P(72f, 3.8f), P(78f, 3.4f));
            BuildBeastEnemy(root, new Vector3(55.5f, 3.6f, 0f), EnemyArchetype.LynxRonin, mats); StoneLamp(A, 51.5f, 3.2f);
            BuildElder(root, crystalMesh, mats);

            // ---- 2. Koi Lanterns: roofs, boats and the giant koi
            const SanctuaryZone K = SanctuaryZone.KoiLanterns;
            Water(76f, 286f, KoiWaterY, 13f, 20f);
            void PierAt(float cx, float len) { Place(ValleyMeshes.Pier(len), _vm["Prop"], new Vector3(cx, 3.2f, 0f)); Solid("PierDeck", new Vector3(cx, 2.7f, 0f), new Vector3(len, 1f, 2f)); Note(cx - len * 0.5f, cx + len * 0.5f, 3.2f, 3.2f, ValleyRoute.Kind.Ground, K); }
            PierAt(84f, 12f); BuildSpiritSaveWell(root, new Vector3(75.4f, 3.55f, 0f), "LanternPierWell", "Lantern Pier Spirit Spring", false, crystalMesh, mats); LanternRow(78.6f, 83.4f, 8.2f, 8.2f, 2.2f, 4, 2);
            House(99f, 5.6f, 12f, 0, K, -2f); House(115f, 7.4f, 12f, 1, K, -2f); House(131f, 6.2f, 12f, 2, K, -2f);
            LanternRow(105f, 109f, 7.6f, 9.0f, 1.6f, 3, 3, false); LanternRow(121f, 125f, 9.2f, 8.0f, 1.6f, 3, 4, false);
            BuildBeastEnemy(root, new Vector3(117f, 7.4f, 0f), EnemyArchetype.LynxRonin, mats);
            Boat(143.8f, 0f, 1.1f); Boat(152.7f, 2.1f, 1.1f); Boat(161.4f, 4.0f, 1.0f);
            Land(K, false, 1f, P(167f, 2.6f), P(173f, 3.3f), P(181f, 3.5f), P(189f, 3.0f));
            BuildSpiritSaveWell(root, new Vector3(169.4f, 2.88f, 0f), "LakeIslandWell", "Lake Island Spirit Spring", false, crystalMesh, mats);
            BuildAbilityShrine(root, new Vector3(182.2f, 3.42f, 0f), AbilityType.WindDash, "[E] Learn Wind Dash", crystalMesh, mats);
            _lakeNinja = BuildBeastEnemy(root, new Vector3(187.2f, 3.1f, 0f), EnemyArchetype.FerretNinja, mats); // Master Toker deals with this one
            House(201f, 5.6f, 12f, 3, K, -2f); House(221.5f, 7.0f, 12f, 1, K, -2f);
            BuildBeastEnemy(root, new Vector3(224f, 7.0f, 0f), EnemyArchetype.WolfArcher, mats);
            BuildTower(root, crystalMesh, mats);
            PierAt(258f, 14f); LanternRow(257.4f, 264.6f, 8.3f, 8.4f, 2.2f, 5, 5); BuildSpiritSaveWell(root, new Vector3(254f, 3.2f, 0f), "KoiPierWell", "Koi Pier Spirit Spring", false, crystalMesh, mats);
            Land(K, false, 1f, P(284f, 9.6f), P(292f, 10.0f), P(302f, 10.4f), P(312f, 11.0f));
            var koi = Place(ValleyMeshes.Koi, _vm["Koi"], new Vector3(268f, -12f, 0f)); koi.name = "GiantKoi"; var seat = new GameObject("Seat").transform; seat.SetParent(koi.transform, false); seat.localPosition = new Vector3(0.6f, -0.12f, 0f);
            Lamp(new Vector3(1f, 1.5f, -3f), C(1f, 0.70f, 0.50f), 11f, 4f, koi.transform);
            var ferry = Solid("KoiFerry", new Vector3(263.6f, 5.5f, 0f), new Vector3(2.4f, 5f, 4f)); ferry.isTrigger = true; ferry.gameObject.AddComponent<KoiFerry>().Configure(koi.transform, seat, new Vector3(289f, 10.4f, 0f), 268f, 280.6f, KoiWaterY, 7.5f);
            foreach (var (x, y, z, s, k) in new[] { (283.4f, 7.6f, 3.4f, 5.2f, 1), (281.6f, 4.2f, 4.6f, 6f, 4), (283.6f, 5.2f, -2.2f, 3.4f, 2), (282.2f, 2.4f, -1.6f, 3.6f, 5), (280.2f, 1.6f, 3f, 4f, 0) }) Crag(_looks[K], x, y, z, new Vector3(s, s * 2.1f, s), k, x * 40f);
            Voice(NoteId.Re, 296f, 10.2f, false, "");
            Distance(K, 88f, 280f, _ => 3f, 21);

            // ---- 3. Waterfall Temple: three golden bells, climbing
            const SanctuaryZone W = SanctuaryZone.WaterfallTemple;
            Place(ValleyMeshes.Torii, _vm["Prop"], new Vector3(302.9f, 10.4f, 2.4f), 0f, 0.86f); BuildSpiritSaveWell(root, new Vector3(309.2f, 10.85f, 0f), "TempleGateWell", "Temple Gate Spirit Spring", false, crystalMesh, mats);
            Land(W, true, 0.8f, P(316.5f, 13.0f), P(324f, 13.3f)); Land(W, true, 0.8f, P(328.5f, 15.4f), P(336f, 15.7f));
            Land(W, false, 1f, P(340f, 16.6f), P(350f, 16.9f), P(359f, 17.0f));
            var b1 = GoldenBell(349.5f, 18.9f, true, "bell_1", "Golden Bell 1/3. The water draws back.", 16.9f); Curtain(357.4f, 17f, b1); StoneLamp(W, 344f, 16.8f);
            Land(W, true, 0.8f, P(363f, 19.4f), P(370f, 19.6f)); Land(W, true, 0.8f, P(374.5f, 21.8f), P(381.5f, 22.0f));
            Land(W, false, 1f, P(386f, 23.2f), P(392f, 23.4f), P(398f, 23.5f)); Land(W, false, 1f, P(403f, 23.5f), P(411f, 23.6f)); BuildCaves(root, crystalMesh, mats);
            BuildSpiritSaveWell(root, new Vector3(388.3f, 23.26f, 0f), "HeartOfFallsWell", "Heart of the Falls Spirit Spring", false, crystalMesh, mats);
            BuildBeastEnemy(root, new Vector3(406.4f, 23.5f, 0f), EnemyArchetype.FerretNinja, mats);
            var b2 = GoldenBell(405.6f, 29.6f, false, "bell_2", "Golden Bell 2/3. The river moves again.", 23.5f); Curtain(409.4f, 23.6f, b2);
            WindChime(416.8f, 26.4f, 1); WindChime(424.6f, 28.2f, 3);
            Land(W, false, 1f, P(432f, 28.0f), P(442f, 28.3f), P(451f, 28.4f));
            BuildBeastEnemy(root, new Vector3(446f, 28.4f, 0f), EnemyArchetype.WolfArcher, mats);
            var b3 = GoldenBell(441f, 30.2f, true, "bell_3", "Golden Bell 3/3. The heart of the falls beats.", 28.3f); Curtain(449.4f, 28.4f, b3); StoneLamp(W, 436f, 28.1f);
            Land(W, false, 1f, P(455f, 29.4f), P(464f, 30.0f), P(476f, 30.0f), P(489f, 29.6f));
            Voice(NoteId.Mi, 459.4f, 29.7f, false, "");
            foreach (var (x, top, z, w) in new[] { (314f, 26f, 9f, 5f), (326f, 30f, 11f, 6f), (338f, 32f, 9f, 5f), (361f, 36f, 9f, 6f), (372f, 38f, 11f, 5f), (384f, 40f, 9f, 5f), (414f, 42f, 10f, 7f), (422f, 44f, 13f, 6f), (430f, 44f, 10f, 5f), (453f, 46f, 9f, 6f) }) { Fall(x, top, top - 38f, z, w); Lamp(new Vector3(x, top - 16f, z - 3f), C(0.45f, 0.92f, 1f), 15f, 4f); }
            float FallLevel(float x) => Mathf.Lerp(11f, 30f, Mathf.InverseLerp(312f, 455f, x));
            Distance(W, 306f, 472f, FallLevel, 33);
            Hazard(312.5f, 340f, 2f, C(0.6f, 0.95f, 1f)); Hazard(359.5f, 385.5f, 6f, C(0.6f, 0.95f, 1f)); Hazard(411.5f, 431.5f, 12f, C(0.6f, 0.95f, 1f)); Hazard(451.5f, 454.5f, 15f, C(0.6f, 0.95f, 1f));

            // ---- 4. Bamboo Pass: the hollow spirit hunts across falling rafts
            const SanctuaryZone B = SanctuaryZone.BambooPass;
            BuildSpiritSaveWell(root, new Vector3(480f, 29.9f, 0f), "BambooGateWell", "Bamboo Gate Spirit Spring", false, crystalMesh, mats); Place(ValleyMeshes.Torii, _vm["Prop"], new Vector3(486.0f, 29.7f, 2.4f), 0f, 0.86f);
            var run1 = new[] { Raft(496.5f, 29.8f), Raft(507.5f, 31.0f), Raft(518.5f, 30.0f), Raft(538f, 32.4f), Raft(549f, 31.2f), Raft(560f, 29.8f) };
            Pad(true, 527.5f, 28.6f, 19f, 2, 0, B);
            Land(B, false, 1f, P(567f, 28.6f), P(575f, 29.0f), P(585f, 28.6f)); BuildSpiritSaveWell(root, new Vector3(570.8f, 28.79f, 0f), "GroveIsletWell", "Quiet Grove Spirit Spring", false, crystalMesh, mats); StoneLamp(B, 574.6f, 28.95f);
            var run2 = new[] { Raft(592.5f, 28.6f), Raft(603.5f, 27.4f), Raft(614.5f, 28.4f), Raft(634f, 30.2f), Raft(645f, 28.8f), Raft(656f, 27.4f) };
            Pad(true, 623.5f, 26.6f, 19f, 3, 0, B);
            Land(B, false, 1f, P(663f, 26.4f), P(674f, 26.4f), P(686f, 26.0f), P(697f, 25.7f), P(710f, 25.6f));
            void Chaser(float from, float to, CollapsingPlatform[] rafts)
            {
                var go = new GameObject("HollowDragon"); go.transform.SetParent(root, false); var head = Place(ValleyMeshes.DragonHead, _vm["Spirit"], new Vector3(from, 10f, 0f), 0f, 1f, go.transform); var jaw = Place(ValleyMeshes.DragonJaw, _vm["Spirit"], new Vector3(-0.28f, -0.20f, 0f), 0f, 1f, head.transform); var legs = new Transform[4]; for (int i = 0; i < 4; i++) legs[i] = Place(ValleyMeshes.DragonLeg, _vm["Spirit"], Vector3.zero, 0f, 1f, go.transform).transform;
                Lamp(new Vector3(1.0f, -0.35f, -1.5f), C(0.86f, 0.36f, 1f), 6f, 3f, head.transform); Lamp(new Vector3(-3.5f, 2.6f, -3.6f), C(0.62f, 0.60f, 1f), 11f, 1.7f, head.transform); var shade = new Transform[2]; for (int i = 0; i < 2; i++) { var q = Prim(PrimitiveType.Quad, go.transform, Vector3.zero, new Vector3(12f, 8.5f, 1f), _vm["Dread"], false); q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; shade[i] = q.transform; }
                var dragon = go.AddComponent<HollowDragon>(); dragon.Configure(head.transform, jaw.transform, legs, shade, _vm["Spirit"]); go.AddComponent<SpiritChaser>().Configure(dragon, from, to, rafts);
            }
            Chaser(491f, 566.5f, run1); Chaser(587f, 662.5f, run2);
            BuildBeastEnemy(root, new Vector3(675f, 26.4f, 0f), EnemyArchetype.LynxRonin, mats);
            BuildCrown(root, crystalMesh, mats); BuildAbilityShrine(root, new Vector3(693f, 25.8f, 0f), AbilityType.ChordSmash, "[E] Learn Chord Smash", crystalMesh, mats); StoneLamp(B, 668.5f, 26.4f);
            for (float x = 492f; x < 662f; x += 9.7f) if (x < 566f || x > 586f) { float bz = 8.5f + (x * 7f % 6f); Bamboo(x, 11f, bz, Mathf.RoundToInt(x), 1.75f); Crag(_looks[B], x, 11.6f, bz, new Vector3(13f, 26f, 9f), Mathf.RoundToInt(x), x * 37f); // every grove grows out of a crag
                MistSheet(_looks[B].mist, x, 27f, 6.5f, 30f, 26f); }
            Distance(B, 480f, 700f, x => Mathf.Lerp(31f, 26f, Mathf.InverseLerp(500f, 690f, x)), 44);
            Hazard(489.5f, 566.5f, 17f, C(0.8f, 1f, 0.7f)); Hazard(585.5f, 662.5f, 14f, C(0.8f, 1f, 0.7f));

            // ---- 5. Pillow Town: bounce up through the clouds, wake three kittens
            const SanctuaryZone N = SanctuaryZone.PillowTown;
            BuildSpiritSaveWell(root, new Vector3(700.4f, 25.66f, 0f), "PillowGateWell", "Pillow Gate Spirit Spring", false, crystalMesh, mats);
            Pad(false, 716f, 25.0f, 20f, 0, 0, N); Land(N, true, 1f, P(721.5f, 30.0f), P(734f, 30.2f));
            Pad(false, 740f, 29.2f, 20f, 1, 1, N); Land(N, true, 1f, P(745.5f, 34.0f), P(758f, 34.2f)); BuildBeastEnemy(root, new Vector3(749f, 34.1f, 0f), EnemyArchetype.FerretNinja, mats);
            Land(N, true, 1f, P(762.5f, 33.6f), P(777f, 33.8f)); BuildSpiritSaveWell(root, new Vector3(765.2f, 33.64f, 0f), "CloudSquareWell", "Cloud Square Spirit Spring", false, crystalMesh, mats);
            Pad(false, 783f, 33.0f, 20f, 2, 2, N); Land(N, true, 1f, P(788.5f, 38.0f), P(801f, 38.2f));
            House(812.5f, 37.0f, 12f, 3, N, 31f); Place(ValleyMeshes.Cloud(1), _vm["Prop"], new Vector3(812.5f, 29.4f, -0.4f), 0f, 1.7f);
            Land(N, false, 1f, P(823f, 35.6f), P(835f, 35.4f), P(849f, 35.6f)); BuildBeastEnemy(root, new Vector3(836f, 35.4f, 0f), EnemyArchetype.BoarBrute, mats); StoneLamp(N, 826.5f, 35.6f); StoneLamp(N, 838f, 35.4f);
            var la = Voice(NoteId.La, 843f, 35.5f, true, "*La* sleeps with the kittens. Wake all three of them.");
            string[] flags = { "kitten_0", "kitten_1", "kitten_2" }; Vector3[] beds = { new Vector3(729f, 30.12f, 0f), new Vector3(754f, 34.15f, 0f), new Vector3(796f, 38.12f, 0f) };
            for (int i = 0; i < 3; i++)
            {
                var k = new GameObject($"Kitten_{i}"); k.transform.SetParent(root, false); k.transform.localPosition = beds[i]; var sc = k.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 2.2f;
                Place(ValleyMeshes.Cushion, _vm["Prop"], new Vector3(0f, 0f, 1.5f), 0f, 1f, k.transform); var s = Place(ValleyMeshes.Kitten(i, false), _vm["Prop"], new Vector3(0f, 0.2f, 1.5f), 0f, 1.25f, k.transform); var a = Place(ValleyMeshes.Kitten(i, true), _vm["Prop"], new Vector3(0f, 0.2f, 1.5f), 0f, 1.1f, k.transform);
                var sg = new GameObject("Asleep"); sg.transform.SetParent(k.transform, false); s.transform.SetParent(sg.transform, true); var ag = new GameObject("Awake"); ag.transform.SetParent(k.transform, false); a.transform.SetParent(ag.transform, true);
                Lamp(new Vector3(0f, 1.4f, -1.2f), C(1f, 0.80f, 0.56f), 5f, 1.6f, k.transform); k.AddComponent<SleepingKitten>().Configure(flags[i], sg, ag, la, flags);
            }
            LanternRow(723f, 733f, 35.5f, 35.2f, 2.6f, 6, 6); LanternRow(747f, 757f, 39.5f, 39.2f, 2.6f, 6, 7); LanternRow(769.8f, 776.2f, 38.9f, 38.9f, 2.6f, 4, 8); LanternRow(790f, 800f, 43.4f, 43.2f, 2.6f, 6, 9);
            // The raiders have closed the road in four places. Only the wind goes through.
            Barricade(258.2f, 3.2f, 1); Barricade(292.4f, 10.0f, 2); Barricade(704.1f, 25.65f, 3); Barricade(830.6f, 35.45f, 4);
            // What to do, said where it matters.
            Hint(-6f, 7f, 3f, "Walk with [A] [D] and jump with [Space]. Press [Space] again in the air.");
            Hint(51f, 61f, 3.5f, "Press [J] to strike. Every hit gives back *Energy*.");
            Hint(86f, 90.5f, 3f, "Jump *twice* to reach the roofs.");
            Hint(108.5f, 123f, 7f, "On the ground the hat is a *shield*. Raise it with [F] just before he strikes.", "learned_block");
            Hint(133f, 137.5f, 6f, "The boats drift. Jump when the next one comes closer.");
            Hint(179.4f, 188f, 3f, "An old flute floats in the round gate. Take it with [E] and learn a *new skill*.", "");
            Hint(260.8f, 262.4f, 3f, "Walk to the end of the pier. Someone is waiting in the water.");
            Hint(343f, 357f, 16f, "The water blocks the way. Strike the *golden bell* with [J].", "bell_1");
            Hint(403f, 409f, 26f, "This bell hangs too high for a sword. Send a *Spirit Arc* with [K].", "bell_2", (int)AbilityType.SpiritArc, "This bell hangs too high. Drop into the well: something below still *sings back*.");
            Hint(409.8f, 411.8f, 23f, "Jump, then press [Space] again at each *wind chime*.");
            Hint(434f, 448f, 28f, "One more *bell*. Press [J].", "bell_3");
            Hint(484f, 490f, 29f, "The rafts fall when you stand on them. *Keep running*, and land on the drum.");
            Hint(707f, 711f, 25f, "Land on the *pillows*. They throw you up.");
            Hint(722f, 733f, 30f, "A *kitten* sleeps here. Wake it with [E].", "kitten_0");
            Hint(838f, 847f, 35f, "Three *kittens* hold the voice of *La*. Wake them all, then come back.", "kitten_all");
            float CloudLevel(float x) => Mathf.Lerp(26f, 37f, Mathf.InverseLerp(705f, 800f, x));
            Distance(N, 706f, 850f, CloudLevel, 55);
            for (float x = 712f; x < 822f; x += 8f) Place(ValleyMeshes.Cloud(Mathf.RoundToInt(x) % 4), _vm["Prop"], new Vector3(x, CloudLevel(x) - 9.5f, Mathf.Sin(x) * 2f), x * 9f % 40f, 1.5f, null, false);
            Hazard(710.5f, 760f, 18f, C(0.9f, 0.85f, 1f)); Hazard(758.5f, 822.5f, 25f, C(0.9f, 0.85f, 1f));

            // ---- 6. Summit Path
            const SanctuaryZone S = SanctuaryZone.SummitPath;
            Land(S, true, 0.8f, P(853f, 37.6f), P(860f, 37.8f)); Land(S, true, 0.8f, P(864f, 39.8f), P(871f, 40.0f)); Land(S, false, 1f, P(875f, 42.0f), P(893f, 42.3f)); BuildMoonWall(root, crystalMesh, mats); BuildBeastEnemy(root, new Vector3(884f, 42.2f, 0f), EnemyArchetype.WolfArcher, mats);
            _landDepth = 9f; Land(S, false, 1f, P(892f, 91.4f), P(904f, 92.0f), P(916f, 92.3f), P(934f, 92.6f)); _landDepth = 24f; BuildSpiritSaveWell(root, new Vector3(897f, 91.7f, 0f), "SummitGateWell", "Summit Gate Spirit Spring", false, crystalMesh, mats);
            foreach (float x in new[] { 901.4f, 922.6f }) StoneLamp(S, x, ValleyMeshes.Height(new[] { P(892f, 91.4f), P(904f, 92.0f), P(916f, 92.3f), P(934f, 92.6f) }, x));
            Distance(S, 852f, 940f, x => Mathf.Lerp(37f, 44f, Mathf.InverseLerp(850f, 900f, x)), 66); Distance(S, 868f, 950f, _ => 68f, 67); Distance(S, 872f, 950f, _ => 88f, 68); Hazard(849.5f, 875.5f, 24f, C(0.85f, 0.85f, 1f));
            var gate = BuildSanctumGate(root, new Vector3(910f, 92.12f, 0f), mats); Place(ValleyMeshes.Torii, _vm["Prop"], new Vector3(916.4f, 92.25f, 1.5f), 0f, 0.92f);
            BuildSanctumPortal(root, new Vector3(916.4f, 94.2f, 0f), crystalMesh, mats);

            Distance(A, -26f, 82f, _ => 4f, 11);
            BuildInvisibleWall(root, "LeftBound", new Vector3(-16f, 8f, 0f)); BuildInvisibleWall(root, "RightBound", new Vector3(925f, 98f, 0f));

            void Zone(SanctuaryZone z, float x0, float x1, float y0 = -45f, float y1 = 120f) => BuildZoneTrigger(root, "Zone_" + z, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f), new Vector3(x1 - x0 - 2f, y1 - y0 - 2f, 8f), z);
            Zone(A, -20f, 57f); Zone(A, 57f, 78f, -10f, 10f); Zone(SanctuaryZone.ElderSakura, 50f, 92f, 11f, 80f); Zone(K, 78f, 231f, -45f, 10.5f); Zone(K, 92f, 231f, 10f, 80f); Zone(SanctuaryZone.LanternPagoda, 231f, 249.5f); Zone(K, 249.5f, 302f);
            Zone(W, 302f, 474f, -3f, 110f); Zone(SanctuaryZone.EchoCaves, 338f, 458f, -60f, -7f); Zone(B, 474f, 657f); Zone(B, 657f, 688f, -45f, 31f); Zone(B, 688f, 700f); Zone(SanctuaryZone.BambooCrown, 655f, 688f, 32f, 90f); Zone(N, 700f, 851f);
            Zone(S, 851f, 893f, -45f, 47f); Zone(SanctuaryZone.MoonWall, 860f, 922f, 49f, 89f); Zone(S, 892f, 940f, 90f, 140f);
            Populate(root, mats); Tidy(root); Untangle(root); RootBamboo(root);
            CollectMapData(gate);
            return gate;
        }

        /// <summary>The map is drawn from what was really built, so the two can never disagree.</summary>
        private static void CollectMapData(SanctumGate gate)
        {
            _mapSteps = new List<ValleyRoute.Step>(_route.steps);
            _mapMarks = new List<OriWorldMapUI.Mark>();
            void Add(OriWorldMapUI.MarkKind kind, Vector3 p, string id, string label, int index = 0, float travelY = 0f) =>
                _mapMarks.Add(new OriWorldMapUI.Mark { kind = kind, x = p.x, y = p.y, id = id, label = label, index = index, travelY = travelY });
            foreach (var w in _valley.GetComponentsInChildren<SpiritSaveWell>()) Add(OriWorldMapUI.MarkKind.Well, w.transform.position, w.WellId, w.WellDisplayName, 0, w.RespawnPosition.y);
            foreach (var s in _valley.GetComponentsInChildren<AbilityShrine>()) Add(OriWorldMapUI.MarkKind.Shrine, s.transform.position, "", "", (int)s.GrantsAbility);
            foreach (var n in _valley.GetComponentsInChildren<SacredNotePickup>()) Add(OriWorldMapUI.MarkKind.Voice, n.transform.position + Vector3.down * 1.2f, "", "", (int)n.NoteId);
            foreach (var b in _valley.GetComponentsInChildren<ResonanceBellTarget>()) Add(OriWorldMapUI.MarkKind.Bell, b.transform.position, b.Flag, "");
            foreach (var k in _valley.GetComponentsInChildren<SleepingKitten>()) Add(OriWorldMapUI.MarkKind.Kitten, k.transform.position, k.Flag, "");
            Add(OriWorldMapUI.MarkKind.Gate, gate.transform.position, "", "");
        }

        private static OriWorldMapUI BuildOriWorldMap(Transform canvasT, bool isBossScene)
        {
            var root = MakeImage("OriWorldMapRoot", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.070f, 0.034f, 0.050f, 1f)).gameObject;
            var ui = root.AddComponent<OriWorldMapUI>();
            ui.SetData(root, isBossScene, MapBaker.TileList(), _mapMarks, _mapSteps.ConvertAll(s => new Vector2((s.x0 + s.x1) * 0.5f, (s.y0 + s.y1) * 0.5f)));
            return ui;
        }

        // ==================== PEOPLE AND THEIR TROUBLES ====================
        private static BeastEnemyController _lakeNinja;
        private static void Person(VillagerId who, float x, float y, int place = 0)
        {
            var cast = who == VillagerId.Toma ? CharacterFactory.Cast.Master : who == VillagerId.Ponta ? CharacterFactory.Cast.LanternMaker : who == VillagerId.Hane ? CharacterFactory.Cast.Courier : who == VillagerId.Kame ? CharacterFactory.Cast.Monk : who == VillagerId.Gama ? CharacterFactory.Cast.Drummer : CharacterFactory.Cast.MotherCat;
            var go = new GameObject("Villager_" + who); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, y, 0.9f); go.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            CharacterFactory.Build(cast, go.transform, out _, out _);
            var t = go.AddComponent<BoxCollider>(); t.isTrigger = true; t.center = new Vector3(0f, 1.2f, 0f); t.size = new Vector3(5f, 3.2f, 4.4f);
            var mark = Place(NoteMesh(), Gold(), Vector3.up * 2.8f, 0f, 0.42f, go.transform, false); mark.name = "QuestMark"; Lamp(Vector3.back * 1.4f, C(1f, 0.82f, 0.40f), 6f, 3.4f, mark.transform);
            Lamp(new Vector3(-1.2f, 2.0f, 1.0f), C(1f, 0.86f, 0.68f), 5f, 2.2f, go.transform);
            go.AddComponent<Villager>().Configure(who, place, who == VillagerId.Hane ? 2.25f : who == VillagerId.Toma ? 2.1f : 1.75f);
            if (who == VillagerId.Toma && place == 1) go.AddComponent<MasterStrike>().Configure(_lakeNinja, new Vector3(182.2f, 7.32f, 2.25f));
        }

        private static void Crystal(float x, float y, int id, int value = 15)
        {
            var go = new GameObject("EchoCrystal"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, y, 0f); var c = go.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = 0.9f; c.center = Vector3.up * 0.7f;
            Place(ValleyMeshes.Get("EchoCrystal", () =>
            {
                var pen = new MeshPen(); var g = new System.Random(3); Color a = MeshPen.Rgb(0.86f, 0.36f, 0.10f), b = MeshPen.Rgb(1f, 0.80f, 0.38f);
                for (int i = 0; i < 7; i++) { float an = i / 7f * Mathf.PI * 2f, h = i == 0 ? 1.45f : Rnd(g, 0.55f, 1.0f), r = i == 0 ? 0.20f : Rnd(g, 0.10f, 0.15f); pen.M = Matrix4x4.TRS(i == 0 ? Vector3.zero : new Vector3(Mathf.Cos(an) * 0.24f, 0f, Mathf.Sin(an) * 0.20f), Quaternion.Euler(Mathf.Sin(an) * 28f, 0f, i == 0 ? 6f : -Mathf.Cos(an) * 32f), Vector3.one); pen.Lathe(new[] { new Vector2(r * 0.6f, -0.1f), new Vector2(r, h * 0.55f), new Vector2(r * 0.8f, h * 0.80f), new Vector2(0f, h) }, 6, true, y => { var q = Color.Lerp(a, b, y / h); q.a = 0.18f; return q; }); }
                return pen;
            }), _vm["Prop"], Vector3.zero, id * 40f, 1f, go.transform); Lamp(new Vector3(0f, 0.9f, -0.9f), C(1f, 0.62f, 0.26f), 5f, 1.5f, go.transform); go.AddComponent<EchoCrystal>().Configure("echo_" + id, value);
        }

        private static void Letter(float x, float y, int id)
        {
            var go = new GameObject("SongLetter"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, y, 0f); var c = go.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = 1.1f;
            Place(ValleyMeshes.Get("SongLetter", () => { var pen = new MeshPen(); pen.Ink(MeshPen.Rgb(0.98f, 0.95f, 0.86f), 0.35f); pen.Box(Vector3.zero, new Vector3(0.62f, 0.42f, 0.03f), 0.01f); pen.Ink(MeshPen.Rgb(0.80f, 0.74f, 0.62f)); pen.Tube(new[] { new Vector3(-0.30f, 0.20f, -0.02f), new Vector3(0f, -0.03f, -0.022f), new Vector3(0.30f, 0.20f, -0.02f) }, _ => 0.008f, 5); pen.Ink(MeshPen.Rgb(0.36f, 0.66f, 1f), 0.8f); pen.Ellipsoid(new Vector3(0f, -0.03f, -0.025f), new Vector3(0.060f, 0.060f, 0.02f), 14, 8); return pen; }), _vm["Prop"], Vector3.zero, 0f, 1.1f, go.transform, false);
            Lamp(new Vector3(0f, 0f, -0.8f), C(0.50f, 0.78f, 1f), 6f, 4.5f, go.transform); go.AddComponent<SongLetter>().Configure("letter_" + id);
        }

        private static void DarkLantern(float x, float groundY, int id, int pitch)
        {
            var post = Place(ValleyMeshes.Post(3f), _vm["Prop"], new Vector3(x + 0.7f, groundY, 1.6f)); post.name = "LanternPost"; var go = new GameObject("SleepingLantern"); go.transform.SetParent(_valley, false); go.transform.localPosition = new Vector3(x, groundY + 2.9f, 1.1f);
            Place(ValleyMeshes.Get("LanternArm", () => { var pen = new MeshPen(); pen.Ink(MeshPen.Rgb(0.24f, 0.15f, 0.13f)); pen.Tube(new[] { new Vector3(0.7f, 0f, 0.5f), new Vector3(0.3f, 0.12f, 0.2f), new Vector3(0f, 0f, 0f) }, _ => 0.05f, 7); return pen; }), _vm["Prop"], new Vector3(x, groundY + 2.95f, 1.1f));
            var c = go.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = 0.9f; c.center = new Vector3(0f, -1.0f, -1.1f);
            Mesh Make(string n, Color k, bool grey) => ValleyMeshes.Get(n, () => { var pen = new MeshPen(); ValleyMeshes.Lantern(pen, Vector3.zero, 0.52f, k); if (grey) for (int i = 0; i < pen.C.Count; i++) { var q = pen.C[i]; float l = q.r * 0.3f + q.g * 0.5f + q.b * 0.2f; pen.C[i] = new Color(l * 0.42f, l * 0.44f, l * 0.56f, 0f); } return pen; });
            var dark = Place(Make("LanternDark", MeshPen.Rgb(1f, 0.5f, 0.3f), true), _vm["Prop"], Vector3.zero, 0f, 1f, go.transform); var lit = Place(Make("LanternLit", MeshPen.Rgb(1f, 0.50f, 0.22f), false), _vm["Prop"], Vector3.zero, 0f, 1f, go.transform); var l2 = Lamp(new Vector3(0f, -0.9f, -1.2f), C(1f, 0.58f, 0.28f), 11f, 7f, go.transform);
            go.AddComponent<SleepingLantern>().Configure("dark_lantern_" + id, pitch, dark, lit, l2);
        }

        private static void StoneChoir(float x0, float y)
        {
            var root = new GameObject("SongStones"); root.transform.SetParent(_valley, false); root.transform.localPosition = new Vector3(x0 + 4.4f, y, 0f); var list = new SongStone[5]; Color[] tint = SongStones.Tints;
            for (int i = 0; i < 5; i++)
            {
                int n = i; float h = 2.1f - i * 0.22f; var go = new GameObject("SongStone_" + i); go.transform.SetParent(root.transform, false); go.transform.localPosition = new Vector3(-4.4f + i * 2.2f, 0f, 1.35f); var c = go.AddComponent<BoxCollider>(); c.isTrigger = true; c.center = new Vector3(0f, 1f, -1.35f); c.size = new Vector3(1.0f, 2f, 1.6f);
                var vis = Place(ValleyMeshes.Get("SongStone_" + i, () =>
                {
                    var pen = new MeshPen(); var s = new Sculpt(); Color st = MeshPen.Rgb(0.56f, 0.58f, 0.62f); s.Limb(new Vector3(0f, 0f, 0f), new Vector3(0f, h - 0.35f, 0f), 0.46f, 0.32f, st, 0.1f, (p, q) => q * (1f + MeshPen.Noise(p * 3f) * 0.24f)).Ball(new Vector3(0f, h * 0.55f, -0.42f), new Vector3(0.27f, 0.27f, 0.12f), st * 0.7f, 0.05f); s.Into(pen, 0.045f); for (int k = 0; k < pen.UV.Count; k++) pen.UV[k] = new Vector2(Mathf.Clamp01(pen.N[k].y * 0.9f), 0f);
                    var col = tint[n]; pen.Ink(new Color(col.r, col.g, col.b, 0f), 0.8f); float cy = h * 0.55f; pen.Ellipsoid(new Vector3(-0.05f, cy - 0.10f, -0.62f), new Vector3(0.095f, 0.070f, 0.03f), 14, 8); pen.Box(new Vector3(0.03f, cy + 0.06f, -0.62f), new Vector3(0.030f, 0.32f, 0.03f)); pen.Box(new Vector3(0.09f, cy + 0.18f, -0.62f), new Vector3(0.12f, 0.045f, 0.03f)); return pen;
                }), _vm["Prop"], Vector3.zero, 0f, 1f, go.transform); var l = Lamp(new Vector3(0f, 1.2f, -1.3f), tint[i], 5.5f, 1f, go.transform); var st2 = go.AddComponent<SongStone>(); st2.Configure(i, vis.GetComponent<Renderer>(), l); list[i] = st2;
            }
            root.AddComponent<SongStones>().Configure(list);
        }

        private static void Populate(Transform root, Dictionary<string, Material> mats)
        {
            Person(VillagerId.Toma, 14.5f, 3.08f, 0); Person(VillagerId.Hane, 81.2f, 3.2f); Person(VillagerId.Ponta, 87.8f, 3.2f); Person(VillagerId.Toma, 176.6f, 3.4f, 1); Person(VillagerId.Toma, 395.5f, 23.45f, 2);
            Person(VillagerId.Kame, 465.8f, 30.0f); StoneChoir(467.4f, 30.0f); Person(VillagerId.Gama, 578.6f, 28.9f); Person(VillagerId.Koto, 707.8f, 25.6f); Person(VillagerId.Toma, 772.6f, 33.74f, 3); Person(VillagerId.Toma, 905.6f, 92.04f, 4);
            DarkLantern(95.5f, 5.6f, 0, 0); DarkLantern(128f, 6.2f, 1, 1); DarkLantern(186.8f, 3.1f, 2, 3); DarkLantern(204f, 5.6f, 3, 4);
            Letter(118f, 9.0f, 0); Letter(334f, 18.4f, 1); Letter(538f, 36.4f, 2); Letter(698.6f, 29.2f, 3); Letter(756f, 38.2f, 4); new GameObject("DrumRun").AddComponent<DrumRun>().Configure(586f, 663f); GameObject.Find("DrumRun").transform.SetParent(root, false);
            (float x, float y)[] crystals = { (-14f, 3.95f), (61.6f, 14.05f), (103f, 5.6f), (134.5f, 6.2f), (185.2f, 3.27f), (226f, 7f), (288f, 9.8f), (322.2f, 13.25f), (342f, 16.65f), (380.4f, 21.95f), (391.8f, 23.4f), (433.6f, 28.05f), (488.4f, 29.65f), (583.8f, 28.65f), (679f, 26.2f), (725.4f, 30.05f), (750.4f, 34.05f), (768.9f, 33.7f), (792.6f, 38.1f), (816f, 37f), (846f, 35.55f), (870f, 39.95f), (911f, 92.15f), (61.4f, 40.5f), (79f, 33f), (234.2f, 10f), (238.4f, 24f), (409f, -22f), (354.4f, -23f), (395.5f, -42f), (442f, -22f), (668f, 34f), (669.5f, 61f), (911f, 55f), (907f, 72f) };
            for (int i = 0; i < crystals.Length; i++) Crystal(crystals[i].x, crystals[i].y - 0.05f, i, i % 5 == 4 ? 30 : 15);
            BuildBeastEnemy(root, new Vector3(131.5f, 6.2f, 0f), EnemyArchetype.FerretNinja, mats); BuildBeastEnemy(root, new Vector3(345f, 16.75f, 0f), EnemyArchetype.LynxRonin, mats); BuildBeastEnemy(root, new Vector3(437f, 28.2f, 0f), EnemyArchetype.LynxRonin, mats); BuildBeastEnemy(root, new Vector3(688f, 25.95f, 0f), EnemyArchetype.FerretNinja, mats); BuildBeastEnemy(root, new Vector3(828f, 35.5f, 0f), EnemyArchetype.LynxRonin, mats); BuildBeastEnemy(root, new Vector3(867f, 39.9f, 0f), EnemyArchetype.FerretNinja, mats);
        }

        /// <summary>Title screen: Kuro-Neko plays by the lantern lake.</summary>
        private static CinemaSet BuildLake(Dictionary<string, Material> mats, float at, bool finale)
        {
            var root = new GameObject("TitleStage").transform; root.position = new Vector3(at, 0f, 0f); UseValleyKit(root, mats); Water(-60f, 70f, -0.9f); Land(SanctuaryZone.KoiLanterns, false, 0f, P(1.6f, 0.7f), P(5f, 1.15f), P(10f, 1.3f), P(18f, 1.2f));
            Tree(_looks[SanctuaryZone.KoiLanterns], 7.9f, 1.1f, 3.4f, 1, 0.95f, 24f); Place(ValleyMeshes.Bush(1, C(0.68f, 0.48f, 0.76f), C(1f, 0.84f, 0.92f)), _vm["Sakura"], new Vector3(10.2f, 1.0f, 1.8f)); StoneLamp(SanctuaryZone.KoiLanterns, 16.6f, 1.2f, 3.4f);
            var hero = new GameObject("TitleKuroNeko"); hero.transform.SetParent(root, false); hero.transform.localPosition = new Vector3(3.9f, 0.96f, -1.5f); hero.transform.localScale = Vector3.one * 1.42f; hero.transform.localRotation = Quaternion.Euler(0f, 196f, 0f); var mo = CharacterFactory.Build(CharacterFactory.Cast.KuroNeko, hero.transform, out _, out _); mo.playsFlute = true; mo.turnToCamera = 0f; if (mo.weapon != null) mo.weapon.gameObject.SetActive(false);
            GiveFlute(mo);
            hero.AddComponent<FluteNotes>(); Lamp(new Vector3(3.4f, 2.7f, -2.6f), C(1f, 0.80f, 0.56f), 7f, 4f);
            foreach (var (x, z, s) in new[] { (-1.5f, 7f, 0.9f), (13f, 9f, 1f), (-9f, 12f, 1f), (3f, 16f, 1f) }) { var b = Place(ValleyMeshes.Boat, _vm["Prop"], new Vector3(x, -0.1f, z), x * 13f, s); b.AddComponent<SwayingBoat>().Scenery().Configure(0.5f, 0.10f, 0.5f, x); Lamp(new Vector3(-1.75f, 1.9f, -0.4f), C(1f, 0.56f, 0.28f), 9f, 5f, b.transform); }
            foreach (var (x, z, st) in new[] { (15f, 22f, 0), (-6f, 27f, 2), (4f, 33f, 1), (-22f, 24f, 3), (27f, 30f, 2) }) Place(ValleyMeshes.House(12f, 7f, st), _vm["Prop"], new Vector3(x, 5.0f, z), x * 1.3f, 1f); Place(ValleyMeshes.Pagoda(4), _vm["Prop"], new Vector3(-13f, -1.2f, 36f), 20f, 1.3f);
            LanternRow(-14f, 2f, 6.2f, 6.6f, 11f, 8, 1, false); LanternRow(5f, 21f, 7.4f, 6.6f, 13f, 8, 2, false); for (float x = -40f; x < 50f; x += 26f) { MistSheet(_looks[SanctuaryZone.KoiLanterns].mist, x, 1f, 18f, 60f, 10f); MistSheet(_looks[SanctuaryZone.KoiLanterns].mist, x + 9f, 4f, 30f, 80f, 20f); }
            var koi = Place(ValleyMeshes.Koi, _vm["Koi"], new Vector3(-6f, -8f, 6f), 0f, 0.7f, null, true); koi.name = "Koi"; koi.AddComponent<TitleKoi>();
            LakeParty(finale); if (finale) hero.SetActive(false);
            var set = root.gameObject.AddComponent<CinemaSet>(); set.Configure("lake", Painting(1), C(0.78f, 0.70f, 0.98f), false, SanctuaryZone.KoiLanterns, !finale); return set;
        }

        private static void ConfigureSummitBackdrop(ParallaxBackdropRig rig)
        {
            var moon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Backdrops/Bg_03_MoonlitBossSummit.jpg");
            rig.ConfigureRegions(new[]
            {
                new ParallaxBackdropRig.Region { startX = SummitConcert.StartX, endX = -24f, centerY = 0f, painting = moon, tint = C(0.90f, 0.84f, 1.02f), mirror = true },
                new ParallaxBackdropRig.Region { startX = -24f, endX = 40f, centerY = 4f, painting = moon, tint = C(1f, 1f, 1f) }
            });
        }

        /// <summary>
        /// The stage of the five voices: an old temple floor on a floating rock. Its five bells hang around the place where the strings of light
        /// will be, and the bridge to the arena stays invisible until the song has been played.
        /// </summary>
        private static void BuildSummitStage(Transform root, Collider door)
        {
            const SanctuaryZone Z = SanctuaryZone.SummitPath; const float G = SummitConcert.Ground, CX = SummitConcert.CenterX; var go = new GameObject("SummitStage"); go.transform.SetParent(root, false); var concert = go.AddComponent<SummitConcert>(); var keep = _valley; _valley = go.transform; var look = _looks[Z];
            Land(Z, true, 0.7f, P(-66f, G + 0.5f), P(-58f, G + 0.2f), P(-44.6f, G)); Land(Z, true, 0f, P(-45.4f, G), P(-22.8f, G));
            BuildInvisibleWall(go.transform, "StageStart", new Vector3(-65.2f, 8f, 0f)); var edge = BuildInvisibleWall(go.transform, "StageEnd", new Vector3(-22.9f, 8f, 0f));
            Place(ValleyMeshes.Torii, _vm["Prop"], new Vector3(-50.6f, G, 1.9f)); StoneLamp(Z, -61.4f, G + 0.3f, 2.4f); StoneLamp(Z, -54.8f, G + 0.1f, 2.4f); StoneLamp(Z, -45.4f, G, 2.5f); StoneLamp(Z, -24.6f, G, 2.5f);

            // The bells hang in the open around the strings, each on a rock of its own.
            (float x, float y, float z, float s)[] at = { (-9.6f, 1.0f, 10f, 1.05f), (-9.4f, 2.6f, 24f, 1.35f), (0f, 5.6f, 40f, 2.3f), (9.4f, 2.6f, 24f, 1.35f), (9.6f, 1.0f, 10f, 1.05f) }; var bells = new VoiceBell[5];
            for (int i = 0; i < 5; i++)
            {
                var (x, y, z, s) = at[i]; Color tint = VoiceBell.Tints[i]; var b = new GameObject("VoiceBell_" + i); b.transform.SetParent(go.transform, false); b.transform.localPosition = new Vector3(CX + x, G + y, z);
                var body = Place(ValleyMeshes.TempleBell, _vm["Prop"], Vector3.zero, 0f, 1.10f * s, b.transform); Place(ValleyMeshes.BellFrame(2f), _vm["Prop"], Vector3.zero, 0f, s, b.transform).name = "BellFrame"; var note = Place(NoteMesh(), Gold(), new Vector3(0f, 2.7f * s, -0.4f), 0f, 0.7f * s, b.transform, false); var l = Lamp(new Vector3(0f, 0f, -1.6f * s), tint, 8f * s, 4f, b.transform);
                b.AddComponent<VoiceBell>().Configure(i, body.GetComponent<Renderer>(), note.transform, l); bells[i] = b.GetComponent<VoiceBell>();
                Crag(look, CX + x, G + y - 2f * s, z, new Vector3(5.4f * s, 9f * s, 4.6f * s), i + 2, i * 71f);
            }

            // Five slabs and one even slope under them: nobody has to jump here any more.
            Vector3 a = new Vector3(-23.3f, G, 0f), e = new Vector3(-9.4f, 2.62f, 0f); float len = (e - a).magnitude, tilt = Mathf.Atan2(e.y - a.y, e.x - a.x) * Mathf.Rad2Deg; var stones = new Transform[5];
            for (int i = 0; i < 5; i++)
            {
                var s = new GameObject("BridgeStone_" + i).transform; s.SetParent(go.transform, false); s.localPosition = Vector3.Lerp(a, e, (i + 0.5f) / 5f); s.localRotation = Quaternion.Euler(0f, 0f, tilt); Place(ValleyMeshes.SongSlab(2.8f, i % 3), _vm["Prop"], Vector3.zero, 0f, 1f, s); Lamp(new Vector3(0f, 1.4f, -1.4f), VoiceBell.Tints[i], 6f, 2.6f, s); stones[i] = s;
            }
            var walk = Solid("BridgeWalk", (a + e) * 0.5f, new Vector3(len + 0.4f, 0.5f, 3f)); walk.transform.localRotation = Quaternion.Euler(0f, 0f, tilt); walk.transform.localPosition += walk.transform.localRotation * Vector3.down * 0.25f;
            Hazard(-70f, -9f, -16f, C(0.85f, 0.85f, 1f), true);
            var greatFlute = Place(ValleyMeshes.GreatFlute, _vm["Prop"], new Vector3(CX, SummitConcert.Ring(0).y, SummitConcert.Ring(0).z)); greatFlute.SetActive(false);
            concert.Configure(bells, stones, walk, door, edge, new Vector3(-60f, G + 0.7f, 0f), AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Backdrops/Bg_03_MoonlitBossSummit.jpg"), greatFlute);

            Distance(Z, -84f, -56f, _ => G - 2f, 311); var g2 = new System.Random(12);
            for (float x = -72f; x < -12f; x += Rnd(g2, 8f, 12f)) Place(ValleyMeshes.Cloud(g2.Next(4)), _vm["Prop"], new Vector3(x, G - Rnd(g2, 13f, 17f), Rnd(g2, 9f, 18f)), 0f, Rnd(g2, 1.2f, 2.0f), null, false);
            foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 4; k++) Place(ValleyMeshes.Cloud(k), _vm["Prop"], new Vector3(CX + s * Rnd(g2, 13f, 26f), G - 7f + k * 1.2f, 20f + k * 9f), 0f, 2.2f + k * 0.5f, null, false);
            for (float x = -80f; x < -14f; x += 26f) MistSheet(look.mist, x, G - 12f, 6f, 60f, 12f);
            _valley = keep;
        }

        private static void ConfigureValleyBackdrop(ParallaxBackdropRig rig)
        {
            Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Backdrops/{n}.jpg");
            ParallaxBackdropRig.Region G(float a, float b, float y, string t, Color tint, bool mirror = false) => new ParallaxBackdropRig.Region { startX = a, endX = b, centerY = y, painting = T(t), tint = tint, mirror = mirror };
            rig.ConfigureRegions(new[]
            {
                G(-20f, 78f, 6f, "Bg_01_SanctuaryValley", C(1f, 0.99f, 0.98f)), G(78f, 302f, 6f, "Bg_01_SanctuaryValley", C(0.78f, 0.70f, 0.98f), true),
                G(302f, 474f, 21f, "Bg_02_ChimeGorgeWaterfall", C(1f, 1f, 1f)), G(474f, 700f, 30f, "Bg_02_ChimeGorgeWaterfall", C(0.92f, 1.04f, 0.78f), true),
                G(700f, 851f, 34f, "Bg_03_MoonlitBossSummit", C(1.06f, 0.98f, 1.10f)), G(851f, 940f, 43f, "Bg_03_MoonlitBossSummit", C(0.96f, 0.96f, 1.06f))
            });
        }
    }
}

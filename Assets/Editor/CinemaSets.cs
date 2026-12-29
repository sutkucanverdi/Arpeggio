using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Arpeggio.Editor
{
    /// <summary>Builds the small film locations, their actors and their instruments.</summary>
    public static partial class ArpeggioSceneBuilder
    {
        private static readonly List<CinemaSet> _films = new List<CinemaSet>();

        private static Texture2D Painting(int n) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Backdrops/" + new[] { "Bg_01_SanctuaryValley", "Bg_02_ChimeGorgeWaterfall", "Bg_03_MoonlitBossSummit" }[n - 1] + ".jpg");

        private static Transform FilmSet(string id, float x, int painting, Color tint, bool mirror, SanctuaryZone mood, Dictionary<string, Material> mats)
        {
            var root = new GameObject("Film_" + id).transform; root.position = new Vector3(x, 0f, 0f); UseValleyKit(root, mats);
            var s = root.gameObject.AddComponent<CinemaSet>(); s.Configure(id, Painting(painting), tint, mirror, mood, false); _films.Add(s); return root;
        }

        // ==================== ACTORS ====================
        private static CharacterMotion Actor(string name, CharacterFactory.Cast who, Vector3 pos, float yaw, bool emptyHands = true)
        {
            var go = new GameObject(name); go.transform.SetParent(_valley, false); go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var mo = CharacterFactory.Build(who, go.transform, out _, out _); mo.turnToCamera = 0f; mo.filmActor = true;
            if (emptyHands) foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name.Contains("DrumStick") || t.name.Contains("Cane") || t.name.Contains("HandLantern")) t.gameObject.SetActive(false);
            return mo;
        }

        private static GameObject Hold(Mesh mesh, string name, Transform joint, Vector3 pos, Vector3 euler)
        {
            var go = Place(mesh, _vm["Prop"], pos, 0f, 1f, joint); go.name = name; go.transform.localRotation = Quaternion.Euler(euler); return go;
        }

        private static Mesh FluteMesh() => ValleyMeshes.Get("Flute", () =>
        {
            var pen = new MeshPen(); pen.Tube(new[] { new Vector3(-0.16f, 0f, 0f), new Vector3(0.74f, -0.05f, 0f) }, _ => 0.024f, 9, t => Mathf.Repeat(t * 4f, 1f) < 0.06f ? MeshPen.Rgb(0.46f, 0.30f, 0.12f) : MeshPen.Rgb(0.88f, 0.70f, 0.36f));
            pen.Ink(MeshPen.Rgb(0.14f, 0.08f, 0.05f)); for (int i = 0; i < 5; i++) pen.Ellipsoid(new Vector3(0.24f + i * 0.085f, -0.006f - i * 0.005f, 0.021f), new Vector3(0.012f, 0.012f, 0.006f), 8, 5); return pen;
        });

        private static void GiveFlute(CharacterMotion who) => Hold(FluteMesh(), "Flute", who.head, new Vector3(0f, 0.085f, 0.285f), Vector3.zero);

        /// <summary>Two-string viola of the temple, held upright and bowed.</summary>
        private static void GiveViola(CharacterMotion who)
        {
            Hold(ValleyMeshes.Get("Viola", () =>
            {
                var p = new MeshPen(); p.Ink(MeshPen.Rgb(0.46f, 0.20f, 0.12f)); p.Box(new Vector3(0f, 0f, 0f), new Vector3(0.20f, 0.19f, 0.10f), 0.02f); p.Ink(MeshPen.Rgb(0.93f, 0.86f, 0.70f)); p.Box(new Vector3(0f, 0f, 0.052f), new Vector3(0.165f, 0.155f, 0.012f), 0.004f);
                p.Ink(MeshPen.Rgb(0.24f, 0.11f, 0.08f)); p.Rod(new Vector3(0f, -0.20f, 0f), new Vector3(0f, 0.60f, 0f), 0.014f, 0.012f, 8); foreach (float y in new[] { 0.48f, 0.55f }) p.Rod(new Vector3(-0.08f, y, 0f), new Vector3(0.06f, y, 0f), 0.011f, 0.008f, 7);
                p.Ink(MeshPen.Rgb(1f, 0.94f, 0.76f), 0.25f); foreach (float x in new[] { -0.012f, 0.012f }) p.Rod(new Vector3(x, -0.05f, 0.072f), new Vector3(x * 0.4f, 0.56f, 0.018f), 0.0028f, 0.0028f, 4); return p;
            }), "Viola", who.torso, new Vector3(-0.13f, 0.06f, 0.30f), new Vector3(-8f, 0f, 8f));
            Hold(ValleyMeshes.Get("ViolaBow", () =>
            {
                var p = new MeshPen(); p.Ink(MeshPen.Rgb(0.40f, 0.20f, 0.12f)); p.Tube(new[] { new Vector3(-0.42f, 0f, 0f), new Vector3(0f, 0.055f, 0f), new Vector3(0.40f, 0f, 0f) }, _ => 0.009f, 6); p.Ink(MeshPen.Rgb(0.98f, 0.95f, 0.86f)); p.Rod(new Vector3(-0.41f, 0f, 0f), new Vector3(0.39f, 0f, 0f), 0.005f, 0.005f, 4); return p;
            }), "Bow", who.torso, new Vector3(0.02f, 0.10f, 0.40f), new Vector3(0f, 0f, -6f));
        }

        private static void GiveStrings(CharacterMotion who) => Hold(ValleyMeshes.Get("Shamisen", () =>
        {
            var p = new MeshPen(); p.Ink(MeshPen.Rgb(0.38f, 0.16f, 0.10f)); p.Box(Vector3.zero, new Vector3(0.27f, 0.25f, 0.09f), 0.035f); p.Ink(MeshPen.Rgb(0.95f, 0.90f, 0.78f)); p.Box(new Vector3(0f, 0f, 0.047f), new Vector3(0.225f, 0.205f, 0.012f), 0.004f);
            p.Ink(MeshPen.Rgb(0.20f, 0.09f, 0.07f)); p.Rod(new Vector3(0f, 0.10f, 0f), new Vector3(0f, 0.82f, 0f), 0.019f, 0.015f, 8); foreach (float y in new[] { 0.70f, 0.755f, 0.81f }) p.Rod(new Vector3(-0.075f, y, 0f), new Vector3(0.075f, y, 0f), 0.010f, 0.010f, 7);
            p.Ink(MeshPen.Rgb(1f, 0.95f, 0.80f), 0.3f); foreach (float x in new[] { -0.018f, 0f, 0.018f }) p.Rod(new Vector3(x, -0.09f, 0.064f), new Vector3(x * 0.5f, 0.80f, 0.022f), 0.0026f, 0.0026f, 4); return p;
        }), "Shamisen", who.torso, new Vector3(0.10f, 0.13f, 0.27f), new Vector3(-6f, 0f, 58f));

        /// <summary>Long table harp. It lies on the ground in front of the player.</summary>
        private static void PlaceHarp(Vector3 pos, float yaw)
        {
            var go = Place(ValleyMeshes.Get("Koto", () =>
            {
                var p = new MeshPen(); p.Tube(new[] { new Vector3(-0.95f, 0.34f, 0f), new Vector3(-0.3f, 0.39f, 0f), new Vector3(0.95f, 0.33f, 0f) }, t => Mathf.Lerp(0.20f, 0.17f, t), 12, t => MeshPen.Rgb(0.62f, 0.38f, 0.20f) * (0.92f + 0.10f * Mathf.Sin(t * 46f)), true, 0.9f);
                p.Ink(MeshPen.Rgb(0.30f, 0.14f, 0.09f)); foreach (float x in new[] { -0.72f, 0.72f }) p.Box(new Vector3(x, 0.10f, 0f), new Vector3(0.09f, 0.20f, 0.30f), 0.02f); p.Ink(MeshPen.Rgb(0.86f, 0.22f, 0.26f)); foreach (float x in new[] { -0.93f, 0.93f }) p.Ellipsoid(new Vector3(x, 0.335f, 0f), new Vector3(0.045f, 0.20f, 0.19f), 12, 8);
                p.Ink(MeshPen.Rgb(1f, 0.95f, 0.82f), 0.3f); for (int i = 0; i < 7; i++) { float z = -0.12f + i * 0.04f, y = 0.575f - Mathf.Abs(z) * 0.35f; p.Rod(new Vector3(-0.86f, y - 0.03f, z), new Vector3(0.86f, y - 0.045f, z), 0.0035f, 0.0035f, 4); p.Box(new Vector3(-0.35f + i * 0.13f, y - 0.012f, z), new Vector3(0.022f, 0.05f, 0.026f), 0.004f); } return p;
            }), _vm["Prop"], pos, yaw); go.name = "Koto";
        }

        /// <summary>A voice glows by itself: it keeps its color even in silence.</summary>
        private static Material Gold() { var m = SharedMaterial("Valley_Voice", "Universal Render Pipeline/Unlit"); m.SetColor("_BaseColor", new Color(1.30f, 0.74f, 0.17f)); EditorUtility.SetDirty(m); return m; }

        private static Transform VoiceGlyph(string name, Vector3 pos, float scale = 0.42f)
        {
            var go = Place(NoteMesh(), Gold(), pos, 0f, scale, null, false); go.name = name; go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; Lamp(new Vector3(0f, 0f, 1.0f), C(1f, 0.74f, 0.34f), 4.5f, 2.2f, go.transform); return go.transform;
        }

        // ==================== LOCATIONS ====================
        /// <summary>Lantern town: Ponta and the flute.</summary>
        private static void LanternTown(float x, Dictionary<string, Material> mats)
        {
            FilmSet("koi", x, 1, C(0.78f, 0.70f, 0.98f), true, SanctuaryZone.KoiLanterns, mats); const SanctuaryZone K = SanctuaryZone.KoiLanterns;
            Water(-43f, 45f, -0.9f); Land(K, false, 0f, P(-7f, 0f), P(0f, 0.1f), P(6f, 0.05f)); StoneLamp(K, 1.9f, 0.1f, 1.3f); LanternRow(-9f, 7f, 4.4f, 4.9f, 4.5f, 8, 1, false); Tree(_looks[K], -4.8f, 0.1f, 3.4f, 2, 0.8f, 10f);
            foreach (var (hx, hz, st) in new[] { (7f, 13f, 1), (-9f, 17f, 0), (18f, 19f, 2) }) { Place(ValleyMeshes.House(12f, 7f, st), _vm["Prop"], new Vector3(hx, 4.2f, hz), hx, 1f); Lamp(new Vector3(hx, 1.6f, hz - 4.5f), C(1f, 0.56f, 0.30f), 9f, 5f); }
            foreach (var (bx, bz) in new[] { (8f, 5f), (-1f, 10f) }) Place(ValleyMeshes.Boat, _vm["Prop"], new Vector3(bx, -0.1f, bz), bx * 9f).AddComponent<SwayingBoat>().Scenery().Configure(0.4f, 0.10f, 0.5f, bx);
            var ponta = Actor("Player", CharacterFactory.Cast.LanternMaker, new Vector3(0f, 0.1f, 0f), 196f); GiveFlute(ponta); ponta.act = CharacterMotion.Act.Flute; VoiceGlyph("Voice", new Vector3(-0.7f, 2.3f, 0f));
        }

        private static void FourTowns(float x, Dictionary<string, Material> mats)
        {
            LanternTown(x, mats);

            // Waterfall temple: Kame and the viola
            FilmSet("temple", x + 100f, 2, C(1f, 1f, 1f), false, SanctuaryZone.WaterfallTemple, mats); const SanctuaryZone W = SanctuaryZone.WaterfallTemple;
            Land(W, false, 0.8f, P(-11f, 0f), P(0f, 0.1f), P(11f, 0.4f)); Place(ValleyMeshes.Torii, _vm["Prop"], new Vector3(3.6f, 0.2f, 4.4f), -14f, 0.8f); Fall(-6f, 17f, -2f, 12f, 4.5f); Fall(9f, 17f, -2f, 15f, 5.5f); StoneLamp(W, -2.2f, 0.1f, 1.5f); MistSheet(_looks[W].mist, 0f, 1f, 9f, 34f, 9f);
            var bell = Place(ValleyMeshes.TempleBell, _vm["Prop"], new Vector3(-4.6f, 3.2f, 2.4f), 0f, 0.9f); bell.name = "Bell"; Place(ValleyMeshes.BellFrame(3f), _vm["Prop"], new Vector3(-4.6f, 3.2f, 2.4f));
            var kame = Actor("Player", CharacterFactory.Cast.Monk, new Vector3(0f, 0.1f, 0f), 168f); GiveViola(kame); kame.act = CharacterMotion.Act.Bow; VoiceGlyph("Voice", new Vector3(0.7f, 2.4f, 0f));

            // Bamboo pass: Gama and the strings
            FilmSet("bamboo", x + 200f, 2, C(0.92f, 1.04f, 0.78f), true, SanctuaryZone.BambooPass, mats); const SanctuaryZone B = SanctuaryZone.BambooPass;
            Land(B, false, 0.9f, P(-11f, 0f), P(0f, 0.1f), P(11f, 0f)); for (int i = 0; i < 9; i++) Bamboo(-10f + i * 2.6f, -1f, 8f + (i * 7 % 5) * 2.2f, i, 1.1f + 0.12f * (i % 3)); foreach (float dx in new[] { -2.7f, 4.4f }) Place(ValleyMeshes.Drum, _vm["Prop"], new Vector3(dx, 1.05f, 1.9f), dx * 8f, 0.7f); StoneLamp(B, 1.7f, 0.1f, 2.5f); MistSheet(_looks[B].mist, 0f, 1.5f, 8f, 34f, 9f); MistSheet(_vm["ShaftWarm"], 2f, 6f, 6f, 9f, 16f, 24f);
            var gama = Actor("Player", CharacterFactory.Cast.Drummer, new Vector3(0f, 0.1f, 0f), 190f); GiveStrings(gama); gama.act = CharacterMotion.Act.Pluck; VoiceGlyph("Voice", new Vector3(-0.8f, 2.3f, 0f));

            // Pillow town: Koto and the harp
            FilmSet("pillow", x + 300f, 3, C(1.06f, 0.98f, 1.10f), false, SanctuaryZone.PillowTown, mats); const SanctuaryZone L = SanctuaryZone.PillowTown;
            Land(L, false, 0.7f, P(-11f, 0f), P(0f, 0.1f), P(11f, 0.2f)); for (int i = 0; i < 7; i++) Place(ValleyMeshes.Cloud(i % 4), _vm["Prop"], new Vector3(-15f + i * 5f, -2.5f + (i * 5 % 3), 11f + (i * 3 % 4) * 3f), i * 17f, 1.5f, null, false); Place(ValleyMeshes.House(12f, 7f, 3), _vm["Prop"], new Vector3(-8f, 6.4f, 15f), 14f, 0.95f); StoneLamp(L, 2.6f, 0.1f, 1.7f); MistSheet(_looks[L].mist, 0f, 1f, 9f, 34f, 9f);
            var koto = Actor("Player", CharacterFactory.Cast.MotherCat, new Vector3(0f, 0.1f, 0.35f), 176f); koto.seat = 1f; koto.act = CharacterMotion.Act.Harp; PlaceHarp(new Vector3(0f, 0.08f, -0.42f), 0f); VoiceGlyph("Voice", new Vector3(0.8f, 2.0f, 0f));
            foreach (var (kx, kz, n) in new[] { (-1.9f, 0.5f, 0), (1.9f, 0.1f, 1), (-3.5f, -0.1f, 2) }) { Place(ValleyMeshes.Cushion, _vm["Prop"], new Vector3(kx, 0.12f, kz), 0f, 0.62f); Place(ValleyMeshes.Kitten(n, false), _vm["Prop"], new Vector3(kx, 0.24f, kz), kx > 0f ? 160f : 10f, 0.72f).name = "Kitten" + n; }
        }

        private static void SummitSet(float x, Dictionary<string, Material> mats)
        {
            FilmSet("summit", x, 3, C(0.84f, 0.80f, 1.0f), false, SanctuaryZone.BossSanctum, mats); const SanctuaryZone S = SanctuaryZone.SummitPath;
            Land(S, false, 0f, P(-14f, -0.6f), P(-3f, 0f), P(3f, 0.6f), P(6.5f, 0.6f), P(7.5f, -0.4f)); Tree(_looks[S], -4.6f, -0.1f, 4.4f, 3, 0.95f, 12f); Rock(_looks[S], new Vector3(4.9f, 0.7f, 2.4f), new Vector3(2.6f, 1.6f, 2f), 2, 30f); MistSheet(_looks[S].mist, 0f, -1f, 10f, 46f, 10f); MistSheet(_vm["Dread"], 3f, 0.4f, 5f, 16f, 5f); MistSheet(_vm["Dread"], 2f, -0.2f, -1.6f, 15f, 2.6f);
            Actor("Guardian", CharacterFactory.Cast.Guardian, new Vector3(3.2f, 0.6f, 0f), 210f); Lamp(new Vector3(5.2f, 3.4f, 2.2f), C(0.72f, 0.42f, 1f), 10f, 6f); Lamp(new Vector3(1.0f, 2.2f, -2.4f), C(0.50f, 0.56f, 1f), 7f, 1.8f);
        }

        private static void CliffSet(float x, Dictionary<string, Material> mats)
        {
            FilmSet("cliff", x, 1, C(1f, 0.99f, 0.98f), false, SanctuaryZone.Courtyard, mats); const SanctuaryZone A = SanctuaryZone.Courtyard;
            Land(A, false, 0f, P(-18f, 2.0f), P(-6f, 1.7f), P(0f, 1.5f), P(3.4f, 1.55f), P(4.0f, 1.2f)); Tree(_looks[A], -4.2f, 1.7f, 3.0f, 1, 0.95f, -20f); StoneLamp(A, -1.6f, 1.55f, 2.0f); Place(ValleyMeshes.Bush(1, _looks[A].leafShade, _looks[A].leafSun), _looks[A].leaf, new Vector3(-6.8f, 1.6f, 1.6f)); Distance(A, 8f, 60f, _ => -5f, 21); MistSheet(_looks[A].mist, 16f, -3f, 14f, 60f, 12f); MistSheet(_looks[A].mist, 26f, 0f, 30f, 90f, 18f); MistSheet(_vm["ShaftWarm"], 9f, 8f, 9f, 12f, 22f, 28f);
            var k = Actor("Kuro", CharacterFactory.Cast.KuroNeko, new Vector3(-5.5f, 1.65f, 0f), 90f); k.name = "Kuro";
        }

        /// <summary>Everyone at the lake. In the first film one of them sleeps; in the last one nobody does.</summary>
        private static void LakeParty(bool finale)
        {
            var home = _valley; var party = new GameObject("Party").transform; party.SetParent(_valley, false); _valley = party;
            var ponta = Actor("Ponta", CharacterFactory.Cast.LanternMaker, new Vector3(3.0f, 0.92f, -0.3f), 168f); GiveFlute(ponta); ponta.act = CharacterMotion.Act.Flute;
            var kame = Actor("Kame", CharacterFactory.Cast.Monk, new Vector3(4.7f, 1.10f, -0.7f), 176f); GiveViola(kame); kame.act = CharacterMotion.Act.Bow;
            var gama = Actor("Gama", CharacterFactory.Cast.Drummer, new Vector3(9.3f, 1.28f, -0.6f), 200f); GiveStrings(gama); gama.act = CharacterMotion.Act.Pluck;
            var koto = Actor("Koto", CharacterFactory.Cast.MotherCat, new Vector3(11.3f, 1.30f, -0.1f), 200f); koto.seat = 1f; koto.act = CharacterMotion.Act.Harp; PlaceHarp(new Vector3(11.05f, 1.26f, -0.85f), 18f);
            for (int i = 0; i < 4; i++) VoiceGlyph("Voice_" + i, new Vector3(new[] { 3f, 4.7f, 9.3f, 11.2f }[i], 3.4f, -0.4f));
            var kuro = Actor("Kuro", CharacterFactory.Cast.KuroNeko, finale ? new Vector3(6.6f, 1.22f, -1.2f) : new Vector3(6.35f, 1.20f, 0.95f), finale ? 182f : 206f); GiveFlute(kuro); if (kuro.weapon != null) kuro.weapon.gameObject.SetActive(false);
            if (!finale)
            {
                Hold(FluteMesh(), "LapFlute", kuro.torso, new Vector3(-0.32f, 0.02f, 0.30f), new Vector3(0f, 4f, 8f)); VoiceGlyph("Do", new Vector3(6.0f, 2.0f, -0.1f), 0.26f);
            }
            else
            {
                Actor("Toma", CharacterFactory.Cast.Master, new Vector3(13.2f, 1.3f, 0.3f), 210f); Actor("Hane", CharacterFactory.Cast.Courier, new Vector3(1.5f, 0.75f, 0.9f), 150f);
                var g = Actor("Guardian", CharacterFactory.Cast.Guardian, new Vector3(8.0f, 1.25f, 1.5f), 186f); g.seat = 1f; g.weapon.gameObject.SetActive(false);
                foreach (var (kx, kz, n) in new[] { (5.6f, -1.5f, 0), (4.26f, -1.5f, 1), (14.5f, -0.2f, 2) }) Place(ValleyMeshes.Kitten(n, true), _vm["Prop"], new Vector3(kx, 1.16f + (kx - 5f) * 0.03f, kz), n * 20f - 10f, 0.62f).name = "Kitten" + n;
            }
            party.gameObject.SetActive(false); _valley = home;
        }

        private static void ArenaActors(Dictionary<string, Material> mats)
        {
            FilmSet("arena", 0f, 3, C(1f, 1f, 1f), false, SanctuaryZone.BossSanctum, mats);
            var k = Actor("Kuro", CharacterFactory.Cast.KuroNeko, new Vector3(3.5f, SampleBossY(3.5f), 0f), 90f); GiveFlute(k); k.head.Find("Flute").gameObject.SetActive(false);
            Actor("Guardian", CharacterFactory.Cast.Guardian, new Vector3(17.5f, SampleBossY(17.5f), 0f), 236f); Lamp(new Vector3(19.4f, SampleBossY(18f) + 3.6f, 2.2f), C(0.74f, 0.42f, 1f), 11f, 5f).name = "Aura";
            // The armor of silence: a staff of five lines, with no note on it.
            var cold = SharedMaterial("Valley_Silence", "Universal Render Pipeline/Unlit"); cold.SetColor("_BaseColor", new Color(0.80f, 0.42f, 1.7f)); EditorUtility.SetDirty(cold);
            var shield = Place(ValleyMeshes.Get("SilenceStaff", () =>
            {
                var p = new MeshPen(); p.Ink(Color.white); const int n = 56;
                for (int l = 0; l < 5; l++) { var ring = new List<Vector3>(); for (int i = 0; i <= n; i++) { float a = i / (float)n * Mathf.PI * 2f, rad = 1.72f + 0.10f * Mathf.Sin(a * 3f); ring.Add(new Vector3(Mathf.Cos(a) * rad, (l - 2) * 0.17f + Mathf.Sin(a * 2f + 0.6f) * 0.26f, Mathf.Sin(a) * rad)); } p.Tube(ring, _ => 0.016f, 6, null, false); }
                return p;
            }), cold, new Vector3(17.5f, SampleBossY(17.5f) + 1.45f, 0f), 0f, 1f, null, false); shield.name = "Shield"; shield.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < 5; i++) VoiceGlyph("Voice_" + i, new Vector3(10f, 6f, 0f), 0.26f);
        }

        private static VolumeProfile LensProfile()
        {
            string path = $"{SettingsDir}/ArpeggioCinemaProfile.asset"; var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p == null) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path); }
            if (!p.Has<DepthOfField>())
            {
                var d = p.Add<DepthOfField>(); d.mode.overrideState = d.focusDistance.overrideState = d.focalLength.overrideState = d.aperture.overrideState = true; d.mode.value = DepthOfFieldMode.Bokeh; d.aperture.value = 4f; d.focalLength.value = 85f; d.focusDistance.value = 7f; AssetDatabase.AddObjectToAsset(d, p);
                var g = p.Add<ColorAdjustments>(); g.postExposure.overrideState = g.saturation.overrideState = true; AssetDatabase.AddObjectToAsset(g, p);
            }
            EditorUtility.SetDirty(p); return p;
        }

        private static CinemaDirector BuildCinema(Action<Dictionary<string, Material>> locations, Dictionary<string, Material> mats, params CinemaSet[] already)
        {
            _films.Clear(); _films.AddRange(already); locations?.Invoke(mats);
            var d = new GameObject("_Cinema").AddComponent<CinemaDirector>(); var home = _valley; _valley = d.transform; var note = VoiceGlyph("Voice", Vector3.zero, 0.34f); _valley = home; note.gameObject.SetActive(false); d.Configure(_films.ToArray(), LensProfile(), note);
            foreach (var s in _films) { Untangle(s.transform); if (!s.AlwaysOn) s.gameObject.SetActive(false); }
            return d;
        }
    }
}

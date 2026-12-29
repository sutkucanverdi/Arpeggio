using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// The films of Arpeggio, written as cues. One bar of the lullaby is 3 seconds, and the cuts fall on the bars.
    /// The story: the valley laughs at a wrong note and plays on, one listener cannot, and takes every voice.
    /// In the end it is that wrong note he remembers.
    /// </summary>
    public static class StoryFilms
    {
        private const string SeenGuardian = "film_guardian";
        private static readonly string[] Towns = { "koi", "temple", "bamboo", "pillow" };

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static ArpeggioMusicManager Music => ArpeggioMusicManager.Instance;

        public static IEnumerator<float> For(CutsceneId id, CinemaDirector d)
        {
            switch (id)
            {
                case CutsceneId.Intro: return DemoTour.On ? ShortPrologue(d) : Prologue(d);
                case CutsceneId.PreBoss: return AtTheSummit(d);
                case CutsceneId.HeHearsIt: return HeHearsIt(d);
                default: return Finale(d);
            }
        }

        // ---------- small helpers ----------
        private static void Float(CinemaDirector d, Transform voice, float seconds, float rise, float size)
        {
            Vector3 home = voice.localPosition;
            d.Over(seconds, k =>
            {
                float s = k * seconds; voice.localPosition = home + V(Mathf.Sin(s * 1.7f) * 0.10f, k * rise + Mathf.Sin(s * 2.6f) * 0.06f, 0f);
                voice.localScale = Vector3.one * size * UiKit.Ease(s / 0.7f); voice.localRotation = Quaternion.Euler(0f, Mathf.Sin(s * 1.9f) * 38f, 0f);
                if (k >= 1f) voice.localPosition = home;
            });
        }

        private static void Face(Transform who, float yaw, CinemaDirector d, float seconds)
        {
            Quaternion a = who.localRotation, b = Quaternion.Euler(0f, yaw, 0f); d.Over(seconds, k => who.localRotation = Quaternion.Slerp(a, b, UiKit.Ease(k)));
        }

        private static void Walk(Transform who, Vector3 to, CinemaDirector d, float seconds)
        {
            Vector3 a = who.localPosition; d.Over(seconds, k => who.localPosition = Vector3.Lerp(a, to, k));
        }

        private static void Hop(Transform who, CinemaDirector d, float delay, float height, int times)
        {
            float y = who.localPosition.y; float len = delay + times * 0.30f;
            d.Over(len, k => { float s = k * len - delay; var p = who.localPosition; p.y = y + (s > 0f && k < 1f ? Mathf.Abs(Mathf.Sin(s / 0.30f * Mathf.PI)) * height : 0f); who.localPosition = p; });
        }

        private static void TownShot(CinemaDirector d, int i, float seconds, float closer = 1f)
        {
            float side = i % 2 == 0 ? -1f : 1f; float eye = i == 3 ? 1.0f : 1.45f;
            d.Shot(seconds, V(side * 2.9f, eye + 0.35f, -6.6f * closer), V(side * 0.35f, eye - 0.05f, 0f), V(side * 1.7f, eye + 0.15f, -5.3f * closer), V(side * 0.10f, eye, 0f), 36f, 34f);
            var head = d.Set.Actor("Player").head; d.Focus(() => head.position, 75f);
        }

        // ==================== 1. PROLOGUE ====================
        private static IEnumerator<float> Prologue(CinemaDirector d)
        {
            d.FadeTo(1f, 0.6f); Music.FilmMix(2f, 0f, 0f, 0f, 0f, 0f); yield return 0.8f;

            // The lake at night
            var lake = d.Go("lake"); lake.Part("TitleKuroNeko").gameObject.SetActive(false); var party = lake.Part("Party").gameObject; party.SetActive(false);
            Music.RestartSong(0.02f); Music.FilmMix(3f, 0.95f, 0f, 0f, 0f, 0f); d.FadeTo(0f, 1.8f);
            d.Shot(6.6f, V(-12f, 1.3f, -6f), V(-5f, 2.6f, 14f), V(-7.5f, 5.6f, -11f), V(-2f, 4.6f, 20f), 40f, 46f);
            yield return 1.2f; d.Say("In this valley, the night used to begin with a song.", 4.6f); yield return 4.8f;

            // Four towns, four voices: every cut brings the next instrument in
            string[] lines = { "The lantern town gave it a *flute*.", "The waterfall temple, a *viola*.", "The bamboo pass gave its *strings*.", "And the pillow town, a *harp*." };
            float[][] mix = { new[] { 0.60f, 1f, 0f, 0f, 0f }, new[] { 0.60f, 0.55f, 1f, 0f, 0f }, new[] { 0.60f, 0.55f, 0.55f, 1f, 0f }, new[] { 0.60f, 0.55f, 0.55f, 0.55f, 1f } };
            for (int i = 0; i < 4; i++)
            {
                var town = d.Go(Towns[i]); town.Actor("Player").sway = 1f; Float(d, town.Part("Voice"), 3f, 0.7f, 0.42f); TownShot(d, i, 3.2f);
                Music.FilmMix(5f, mix[i][0], mix[i][1], mix[i][2], mix[i][3], mix[i][4]); d.Say(lines[i], 2.9f); yield return 3f;
            }

            // Together at the lake, and one wrong note
            d.Go("lake"); party.SetActive(true); var kuro = lake.Actor("Kuro"); kuro.seat = 1f; kuro.act = CharacterMotion.Act.Sleep; kuro.head.Find("Flute").gameObject.SetActive(false); lake.Part("Do").gameObject.SetActive(false);
            string[] players = { "Ponta", "Kame", "Gama", "Koto" }; foreach (var p in players) lake.Actor(p).sway = 1f; for (int i = 0; i < 4; i++) Float(d, lake.Part("Voice_" + i), 6f, 1.2f, 0.36f);
            Music.FilmMix(3f, 0.9f, 0.9f, 0.9f, 0.9f, 0.9f); d.Focus(null, 0f); d.Shot(6.2f, V(5.0f, 2.6f, -13.5f), V(6.6f, 2.5f, 0f), V(7.0f, 2.7f, -10.5f), V(7.0f, 2.4f, 0f), 42f, 40f);
            yield return 2.2f; var gama = lake.Actor("Gama"); Music.PlayMiss(); gama.act = CharacterMotion.Act.None; gama.sway = 0f; gama.Hurt(); d.Say("When someone missed a note, they laughed, and played on.", 3.6f);
            yield return 0.55f; foreach (var p in players) if (p != "Koto") Hop(lake.Part(p), d, p.Length * 0.03f, 0.16f, 4); Hop(lake.Part("Koto"), d, 0.1f, 0.05f, 4);
            yield return 1.25f; gama.act = CharacterMotion.Act.Pluck; gama.sway = 1f; yield return 2f;

            // The one who does not laugh
            var top = d.Go("summit"); var guard = top.Actor("Guardian"); Music.FilmMix(1.2f, 0.45f, 0.35f, 0.35f, 0.35f, 0.35f); Music.SetWind(0.5f); d.SetGrade(-0.15f, -10f);
            d.Shot(6.2f, V(-4.6f, 0.9f, -9.4f), V(1.2f, 3.0f, 2f), V(-1.6f, 1.2f, -6.6f), V(2.4f, 2.9f, 0f), 44f, 38f); d.Focus(() => guard.head.position, 60f);
            yield return 1f; d.Say("On the summit, one listener did not laugh.", 3.6f); yield return 2.8f; Face(guard.transform, 252f, d, 0.8f); d.Over(1.5f, k => guard.Windup = UiKit.Ease(k)); yield return 1.4f;
            guard.Strike(2, 0.5f); Music.PlayHush(1.1f); d.Shake(0.10f); yield return 0.25f; d.Flash(new Color(0.55f, 0.36f, 0.95f, 0.75f), 0.55f); yield return 0.55f;

            // Four voices taken, on the beat: the song loses one instrument per cut
            float[] left = { 0.55f, 0.55f, 0.55f, 0.55f }; d.SetGrade(0f, 0f); int[] order = { 3, 2, 1, 0 };
            foreach (int i in order)
            {
                var town = d.Go(Towns[i]); var who = town.Actor("Player"); var voice = town.Part("Voice"); TownShot(d, i, 1.7f, 0.92f); left[i] = 0f;
                Hush.Inside = true; Hush.Gray = 0.95f; Hush.Softness = 1.6f; Hush.Center = who.transform.position + Vector3.up * 1.4f; d.Over(1.4f, k => Hush.Radius = Mathf.Lerp(-1f, 60f, k * k * k * k + k * 0.06f));
                Vector3 from = voice.localPosition; voice.localScale = Vector3.one * 0.42f; d.Over(1.5f, k => { voice.localPosition = from + V(k * k * 9f, k * k * 7f + Mathf.Sin(k * 20f) * 0.06f, k * 5f); voice.localRotation = Quaternion.Euler(0f, k * 900f, k * 60f); });
                Music.PlayHush(0.9f); Music.FilmMix(6f, i == 0 ? 0.5f : 0.6f, left[0], left[1], left[2], left[3]); yield return 0.32f; who.act = CharacterMotion.Act.None; who.sway = 0f; who.LookAt = voice; yield return 1.18f;
            }
            Music.FilmMix(1.6f, 0f, 0f, 0f, 0f, 0f);

            // No sound at all
            d.Go("lake"); lake.Part("Koi").gameObject.SetActive(false); Hush.Inside = false; Hush.Radius = -5f; for (int i = 0; i < 4; i++) lake.Part("Voice_" + i).gameObject.SetActive(false); foreach (var p in players) { var a = lake.Actor(p); a.act = CharacterMotion.Act.None; a.sway = 0f; a.kneel = 0f; }
            d.Focus(null, 0f); d.Shot(5.4f, V(-9f, 2.2f, -9f), V(1.5f, 2.6f, 10f), V(-7.6f, 2.0f, -9.4f), V(2.5f, 2.4f, 10f), 42f, 42f, true); Music.SetWind(0.9f);
            yield return 1.2f; d.Say("By morning, even the river had forgotten its song.", 3.8f); yield return 4f;

            // One small cat
            var lap = lake.Part("LapFlute"); d.Shot(6.4f, V(4.6f, 2.3f, -5.6f), V(6.3f, 1.75f, 0.9f), V(5.6f, 1.95f, -2.9f), V(6.3f, 1.72f, 0.9f), 36f, 33f); d.Focus(() => kuro.head.position, 80f); foreach (var p in players) lake.Part(p).gameObject.SetActive(false);
            yield return 0.8f; d.Say("One small cat had slept through all of it.", 3.6f); yield return 4.4f; kuro.act = CharacterMotion.Act.None; kuro.Hurt(); yield return 1.0f;

            // Do was asleep in his flute
            var doVoice = lake.Part("Do"); doVoice.gameObject.SetActive(true); doVoice.position = lap.position + Vector3.up * 0.1f; doVoice.localScale = Vector3.zero; Float(d, doVoice, 4.6f, 0.75f, 0.24f); kuro.LookAt = doVoice; Hush.Center = lap.position; Hush.Softness = 0.35f; d.Over(2f, k => Hush.Radius = Mathf.Lerp(-0.4f, 0.55f, k));
            d.Shot(4.8f, V(5.35f, 2.0f, -2.5f), V(6.2f, 1.72f, 0.8f), V(5.5f, 2.05f, -2.3f), V(6.2f, 1.80f, 0.8f), 34f, 31f); yield return 0.7f; d.Say("And in his flute, *Do* was still asleep.", 3.4f); yield return 3.7f;

            // The first honest note
            Vector3 asleep = doVoice.position; d.Over(1.1f, k => { doVoice.position = Vector3.Lerp(asleep, kuro.head.position + V(-0.1f, 0.1f, -0.3f), UiKit.Ease(k)); doVoice.localScale = Vector3.one * 0.24f * (1f - k * k); });
            lap.gameObject.SetActive(false); kuro.head.Find("Flute").gameObject.SetActive(true); kuro.act = CharacterMotion.Act.Flute; kuro.LookAt = null; d.Over(0.9f, k => kuro.seat = 1f - UiKit.Ease(k)); Music.SetWind(0.25f); Hush.Softness = 1.3f; Vector3 mouth = kuro.transform.position + V(0f, 1.3f, -0.3f); Hush.Center = mouth;
            d.Shot(3f, V(5.0f, 2.1f, -4.2f), V(6.3f, 2.2f, 0.9f), V(5.4f, 2.2f, -3.6f), V(6.3f, 2.3f, 0.9f), 36f, 36f); yield return 1.2f;
            Music.PlayNoteTone(NoteId.Do, 1.5f); Hush.Edge = 1.6f; d.Over(1.8f, k => Hush.Radius = Mathf.Lerp(0.3f, 3.6f, UiKit.Ease(k))); yield return 1.8f;
            Music.RestartSong(0.02f); Music.FilmMix(1.2f, 0.9f, 0f, 0f, 0f, 0f); d.Focus(null, 0f); d.Shot(5.2f, V(3.0f, 3.4f, -10f), V(6.0f, 2.8f, 2f), V(-2.0f, 7.4f, -16f), V(3.0f, 4.6f, 8f), 40f, 46f); d.Over(4.2f, k => { Hush.Radius = Mathf.Lerp(3.6f, 190f, k * k * k); Hush.Softness = Mathf.Lerp(1.3f, 9f, k); Hush.Edge = 1.6f * (1f - k); });
            lake.Part("Koi").gameObject.SetActive(true); lake.Part("Koi").GetComponent<TitleKoi>().Leap(); yield return 0.4f; d.Say("It was only one note. It was enough to begin.", 4f); yield return 4.6f;

            // The road
            Hush.Clear(); var cliff = d.Go("cliff"); var hero = cliff.Actor("Kuro"); Music.SetWind(0.15f); Walk(hero.transform, V(2.7f, 1.55f, 0f), d, 3.6f);
            d.Shot(8.5f, V(-4.6f, 3.4f, -7.4f), V(3.0f, 2.6f, 4f), V(-1.4f, 3.0f, -6.6f), V(5.6f, 2.9f, 6f), 42f, 40f); d.Focus(() => hero.head.position, 45f);
            yield return 1f; d.Say("Four voices were out there, somewhere in the quiet.", 3.6f); yield return 3.8f; d.Title("ARPEGGIO", "The Song the Valley Forgot", 3.6f); yield return 2.4f; d.FadeTo(1f, 1.4f); yield return 1.5f;
        }

        // ==================== 1b. THE SAME STORY IN FORTY SECONDS, FOR THE SHORT DEMO ====================
        private static IEnumerator<float> ShortPrologue(CinemaDirector d)
        {
            // Everyone plays at the lake
            d.FadeTo(1f, 0.6f); Music.FilmMix(2f, 0f, 0f, 0f, 0f, 0f); yield return 0.8f;
            var lake = d.Go("lake"); lake.Part("TitleKuroNeko").gameObject.SetActive(false); lake.Part("Party").gameObject.SetActive(true); lake.Part("Do").gameObject.SetActive(false); var kuro = lake.Actor("Kuro"); kuro.seat = 1f; kuro.act = CharacterMotion.Act.Sleep; kuro.head.Find("Flute").gameObject.SetActive(false);
            string[] players = { "Ponta", "Kame", "Gama", "Koto" }; foreach (var p in players) lake.Actor(p).sway = 1f; for (int i = 0; i < 4; i++) Float(d, lake.Part("Voice_" + i), 7f, 1.2f, 0.36f);
            Music.RestartSong(0.02f); Music.FilmMix(3f, 0.9f, 0.8f, 0.8f, 0.8f, 0.8f); d.FadeTo(0f, 1.2f); d.Shot(6.4f, V(3.4f, 3.0f, -15.5f), V(6.2f, 2.7f, 0f), V(7.0f, 2.7f, -10.5f), V(7.0f, 2.4f, 0f), 44f, 40f);
            yield return 0.9f; d.Say("In this valley, four towns shared one song.", 4.4f); yield return 5.1f;

            // The one who could not bear it
            var top = d.Go("summit"); var guard = top.Actor("Guardian"); Music.FilmMix(1.2f, 0.45f, 0.35f, 0.35f, 0.35f, 0.35f); Music.SetWind(0.5f); d.SetGrade(-0.15f, -10f);
            d.Shot(4.8f, V(-4.6f, 0.9f, -9.4f), V(1.2f, 3.0f, 2f), V(-1.6f, 1.2f, -6.6f), V(2.4f, 2.9f, 0f), 44f, 38f); d.Focus(() => guard.head.position, 60f); yield return 0.4f; d.Say("The *Guardian of Silence* took every voice of it.", 5.4f);
            yield return 1.4f; Face(guard.transform, 252f, d, 0.7f); d.Over(1.3f, k => guard.Windup = UiKit.Ease(k)); yield return 1.3f; guard.Strike(2, 0.5f); Music.PlayHush(1.1f); d.Shake(0.10f); yield return 0.25f; d.Flash(new Color(0.55f, 0.36f, 0.95f, 0.75f), 0.55f); yield return 0.55f;
            float[] left = { 0.55f, 0.55f, 0.55f, 0.55f }; float[] cut = { 0.95f, 0.95f, 0.95f, 1.5f }; d.SetGrade(0f, 0f); int n = 0;
            foreach (int i in new[] { 3, 2, 1, 0 })
            {
                float len = cut[n++]; var town = d.Go(Towns[i]); var who = town.Actor("Player"); var voice = town.Part("Voice"); TownShot(d, i, len + 0.2f, 0.92f); left[i] = 0f; who.act = CharacterMotion.Act.None; who.sway = 0f; who.LookAt = voice;
                Hush.Inside = true; Hush.Gray = 0.95f; Hush.Softness = 1.6f; Hush.Center = who.transform.position + Vector3.up * 1.4f; d.Over(len, k => Hush.Radius = Mathf.Lerp(-1f, 60f, k * k * k * k + k * 0.06f));
                Vector3 from = voice.localPosition; voice.localScale = Vector3.one * 0.42f; d.Over(len, k => { voice.localPosition = from + V(k * k * 9f, k * k * 7f, k * 5f); voice.localRotation = Quaternion.Euler(0f, k * 900f, k * 60f); });
                Music.PlayHush(0.8f); Music.FilmMix(6f, i == 0 ? 0f : 0.5f, left[0], left[1], left[2], left[3]); yield return len;
            }
            Music.FilmMix(1.6f, 0f, 0f, 0f, 0f, 0f);

            // The one he missed
            d.Go("lake"); lake.Part("Koi").gameObject.SetActive(false); Hush.Inside = false; for (int i = 0; i < 4; i++) lake.Part("Voice_" + i).gameObject.SetActive(false); foreach (var p in players) lake.Part(p).gameObject.SetActive(false);
            var lap = lake.Part("LapFlute"); var doVoice = lake.Part("Do"); doVoice.gameObject.SetActive(true); doVoice.position = lap.position + Vector3.up * 0.1f; doVoice.localScale = Vector3.zero; Hush.Center = lap.position; Hush.Softness = 0.35f; Hush.Radius = -5f; Music.SetWind(0.9f); kuro.act = CharacterMotion.Act.None;
            d.Focus(() => kuro.head.position, 80f); d.Shot(5.4f, V(4.8f, 2.2f, -4.8f), V(6.3f, 1.75f, 0.9f), V(5.5f, 2.0f, -2.6f), V(6.2f, 1.78f, 0.8f), 36f, 32f); yield return 0.5f; d.Say("Only *Do* was left, asleep in the flute of one small cat.", 4.8f);
            yield return 1.2f; Float(d, doVoice, 4.4f, 0.75f, 0.24f); kuro.LookAt = doVoice; d.Over(2f, k => Hush.Radius = Mathf.Lerp(-0.4f, 0.55f, k)); yield return 3.7f;

            // One note is enough to begin
            Vector3 asleep = doVoice.position; d.Over(1.1f, k => { doVoice.position = Vector3.Lerp(asleep, kuro.head.position + V(-0.1f, 0.1f, -0.3f), UiKit.Ease(k)); doVoice.localScale = Vector3.one * 0.24f * (1f - k * k); });
            lap.gameObject.SetActive(false); kuro.head.Find("Flute").gameObject.SetActive(true); kuro.act = CharacterMotion.Act.Flute; kuro.LookAt = null; d.Over(0.9f, k => kuro.seat = 1f - UiKit.Ease(k)); Music.SetWind(0.25f); Hush.Softness = 1.3f; Hush.Center = kuro.transform.position + V(0f, 1.3f, -0.3f);
            d.Shot(2.6f, V(5.0f, 2.1f, -4.2f), V(6.3f, 2.2f, 0.9f), V(5.4f, 2.2f, -3.6f), V(6.3f, 2.3f, 0.9f), 36f, 36f); yield return 1.2f; Music.PlayNoteTone(NoteId.Do, 1.5f); Hush.Edge = 1.6f; d.Over(1.3f, k => Hush.Radius = Mathf.Lerp(0.3f, 3.6f, UiKit.Ease(k))); yield return 1.35f;
            Music.RestartSong(0.02f); Music.FilmMix(1.2f, 0.9f, 0f, 0f, 0f, 0f); d.Focus(null, 0f); d.Shot(4.6f, V(3.0f, 3.4f, -10f), V(6.0f, 2.8f, 2f), V(-2.0f, 7.4f, -16f), V(3.0f, 4.6f, 8f), 40f, 46f); d.Over(3.8f, k => { Hush.Radius = Mathf.Lerp(3.6f, 190f, k * k * k); Hush.Softness = Mathf.Lerp(1.3f, 9f, k); Hush.Edge = 1.6f * (1f - k); });
            lake.Part("Koi").gameObject.SetActive(true); lake.Part("Koi").GetComponent<TitleKoi>().Leap(); yield return 0.4f; d.Say("It was only one note. It was enough to begin.", 3.8f); yield return 4.1f;

            // The road
            Hush.Clear(); var cliff = d.Go("cliff"); var hero = cliff.Actor("Kuro"); Music.SetWind(0.15f); Walk(hero.transform, V(2.7f, 1.55f, 0f), d, 3.6f); d.Shot(5.4f, V(-4.6f, 3.4f, -7.4f), V(3.0f, 2.6f, 4f), V(-1.4f, 3.0f, -6.6f), V(5.6f, 2.9f, 6f), 42f, 40f); d.Focus(() => hero.head.position, 45f);
            yield return 0.6f; d.Title("ARPEGGIO", "The Song the Valley Forgot", 3.8f); yield return 3.0f; d.FadeTo(1f, 1.1f); yield return 1.2f;
        }

        // ==================== 1c. ONE VOICE IS HOME, AND HE HEARS IT: THE END OF THE SHORT DEMO ====================
        private static IEnumerator<float> HeHearsIt(CinemaDirector d)
        {
            d.FadeTo(1f, 0.8f); Music.FilmMix(1.2f, 0.25f, 0.2f, 0f, 0f, 0f); yield return 0.9f;

            // The lantern town gets its flute back
            var town = d.Go("koi"); var ponta = town.Actor("Player"); var voice = town.Part("Voice"); Vector3 home = voice.localPosition; ponta.act = CharacterMotion.Act.None; ponta.LookAt = voice; TownShot(d, 0, 6.6f);
            Hush.Inside = false; Hush.Gray = 0.95f; Hush.Center = ponta.transform.position + Vector3.up * 1.5f; Hush.Softness = 1.2f; Hush.Radius = -3f; Hush.Edge = 1.3f; voice.localScale = Vector3.one * 0.42f; voice.localPosition = home + V(-5f, 6f, 3f);
            d.FadeTo(0f, 0.9f); yield return 0.7f; d.Over(1.5f, k => voice.localPosition = home + V(-(1f - k) * 5f, (1f - k) * (1f - k) * 6f, (1f - k) * 3f)); d.Say("That night the lantern town heard its *flute* again.", 4.6f); yield return 1.45f;
            ponta.act = CharacterMotion.Act.Flute; ponta.sway = 1f; Music.PlayNoteTone(NoteId.Re, 0.9f); Music.FilmMix(2.5f, 0.75f, 1f, 0f, 0f, 0f); d.Over(3f, k => Hush.Radius = Mathf.Lerp(0f, 90f, k * k * k)); yield return 4.4f;

            // Far up, where it should be quiet
            Hush.Clear(); var top = d.Go("summit"); var guard = top.Actor("Guardian"); Vector3 g = guard.transform.localPosition; guard.kneel = 1f; guard.transform.localRotation = Quaternion.Euler(0f, 156f, 0f); d.SetGrade(-0.15f, -10f); Music.FilmMix(1.3f, 0.06f, 0f, 0f, 0f, 0f); Music.SetWind(0.7f);
            Hush.Inside = true; Hush.Gray = 0.9f; Hush.Softness = 2.2f; Hush.Center = guard.transform.position + Vector3.up * 1.5f; Hush.Radius = 7f;
            d.Shot(6.4f, V(-4.6f, 0.9f, -9.4f), V(1.2f, 3.0f, 2f), V(-1.8f, 1.2f, -7.0f), V(2.3f, 2.3f, 0f), 44f, 38f); d.Focus(() => guard.head.position, 60f); yield return 0.9f; d.Say("And on the summit, the silence had a hole in it.", 4.2f);
            yield return 1.5f; Music.PlayNoteTone(NoteId.Re, 0.28f); Music.FilmMix(2.6f, 0.05f, 0.34f, 0f, 0f, 0f); yield return 3.2f;

            // He lifts his head
            Face(guard.transform, 214f, d, 1.2f); d.Over(1.8f, k => guard.kneel = 1f - UiKit.Ease(k)); d.Shot(7.6f, g + V(-3.4f, 1.0f, -5.2f), g + V(-0.1f, 1.75f, 0f), g + V(-2.2f, 1.5f, -3.9f), g + V(0f, 2.0f, 0f), 38f, 33f); d.Focus(() => guard.head.position, 78f);
            yield return 1.5f; guard.Talking = true; d.Say("*Guardian:*  A flute. I left no flutes.", 2.9f); yield return 2.3f; guard.Talking = false; yield return 0.8f; guard.Talking = true; d.Say("*Guardian:*  So somebody down there still listens.", 3.3f); yield return 2.7f; guard.Talking = false; yield return 0.5f;

            // One stroke, and it is quiet again
            Face(guard.transform, 252f, d, 0.7f); d.Shot(3.4f, V(-4.2f, 1.0f, -8.8f), V(1.4f, 2.8f, 1f), V(-3.2f, 1.1f, -7.8f), V(1.9f, 2.7f, 0f), 42f, 39f); d.Focus(() => guard.head.position, 60f); d.Over(1.1f, k => guard.Windup = UiKit.Ease(k)); yield return 1.1f;
            guard.Strike(2, 0.5f); Music.PlayHush(1.1f); d.Shake(0.10f); yield return 0.25f; d.Flash(new Color(0.55f, 0.36f, 0.95f, 0.75f), 0.55f); Music.FilmMix(0.5f, 0f, 0f, 0f, 0f, 0f); yield return 0.9f; d.FadeTo(1f, 0.8f); yield return 1.0f;
            Music.SetWind(0.2f); Music.RestartSong(0.02f); Music.FilmMix(1.4f, 0.5f, 0.8f, 0f, 0f, 0f); d.Title("THE JOURNEY GOES ON", "One voice is home. Three are still out there.", 4.4f); yield return 4.5f;
        }

        // ==================== 2. THE GUARDIAN ====================
        private static IEnumerator<float> AtTheSummit(CinemaDirector d)
        {
            if (ArpeggioSession.HasFlag(SeenGuardian)) yield break; // a second try goes straight to the duel
            ArpeggioSession.SetFlag(SeenGuardian);
            d.FadeTo(1f, 0f); var arena = d.Go("arena"); var kuro = arena.Actor("Kuro"); var guard = arena.Actor("Guardian"); var shield = arena.Part("Shield"); shield.gameObject.SetActive(false); var voices = new Transform[5]; for (int i = 0; i < 5; i++) { voices[i] = arena.Part("Voice_" + i); voices[i].localScale = Vector3.zero; }
            Vector3 g = guard.transform.localPosition, start = V(5.5f, kuro.transform.localPosition.y, 0f), stop = V(12.2f, g.y - 0.08f, 0f); kuro.transform.localPosition = start; guard.kneel = 1f; Hush.Inside = true; Hush.Gray = 0.9f; Hush.Softness = 2.2f; Hush.Center = guard.transform.position + Vector3.up * 1.5f; Hush.Radius = 5.2f;
            Music.FilmMix(0.8f, 0f, 0f, 0f, 0f, 0f, 0.35f); Music.SetWind(0.8f); yield return 0.3f;

            d.FadeTo(0f, 1.6f); Walk(kuro.transform, stop, d, 6.8f); d.Shot(6.6f, g + V(-9f, 9f, -15f), g + V(-2f, 10f, 30f), g + V(-7f, 3.2f, -12f), g + V(-2.4f, 1.9f, 0f), 46f, 42f); yield return 6.4f;

            d.Shot(4.8f, g + V(-3.6f, 1.0f, -5.4f), g + V(-0.2f, 1.7f, 0f), g + V(-2.8f, 1.2f, -4.6f), g + V(-0.1f, 1.9f, 0f), 38f, 35f); d.Focus(() => guard.head.position, 75f);
            yield return 0.6f; guard.Talking = true; d.Say("*Guardian:*  Five voices. I can hear them breathing in your pack.", 3.9f); yield return 3.6f; guard.Talking = false; yield return 0.5f;

            // The voices rise from the pack, one after another
            Vector3 k0 = stop; d.Shot(4.6f, k0 + V(3.4f, 1.5f, -4.4f), k0 + V(0.1f, 1.35f, 0f), k0 + V(2.6f, 1.6f, -4.0f), k0 + V(0f, 1.5f, 0f), 36f, 34f); d.Focus(() => kuro.head.position, 75f); Face(kuro.transform, 112f, d, 0.6f);
            NoteId[] scale = { NoteId.Do, NoteId.Re, NoteId.Mi, NoteId.Sol, NoteId.La };
            for (int i = 0; i < 5; i++)
            {
                int n = i; var v = voices[i]; float born = i * 0.45f; d.Over(30f, k => { float s = k * 30f, a = (s + born) * 0.9f + n * 72f * Mathf.Deg2Rad; v.localPosition = kuro.transform.localPosition + V(Mathf.Cos(a) * 1.05f, 1.75f + Mathf.Sin(a * 2f) * 0.12f, Mathf.Sin(a) * 0.75f); v.localScale = Vector3.one * 0.19f * UiKit.Ease(s / 0.6f); });
                Music.PlayNoteTone(scale[i], 0.9f); yield return 0.45f;
            }
            yield return 2.2f;

            // He stands up
            d.Over(2.2f, k => { guard.kneel = 1f - UiKit.Ease(k); Hush.Radius = Mathf.Lerp(5.2f, 8.5f, UiKit.Ease(k)); }); d.Shot(8.4f, g + V(-4.4f, 0.55f, -6.4f), g + V(0f, 1.7f, 0f), g + V(-3.2f, 0.75f, -5.4f), g + V(0f, 2.3f, 0f), 42f, 40f); d.Focus(() => guard.head.position, 65f); Music.FilmMix(0.6f, 0f, 0f, 0f, 0f, 0f, 0.6f);
            yield return 0.9f; guard.Talking = true; d.Say("*Guardian:*  Every song has a wrong note in it.", 3.0f); yield return 3.3f; d.Say("*Guardian:*  I gave them a night without one.", 3.2f); yield return 2.2f; guard.Talking = false;
            shield.gameObject.SetActive(true); Vector3 full = shield.localScale; d.Over(0.9f, k => shield.localScale = Vector3.Lerp(full * 3.2f, full, UiKit.Ease(k))); d.Over(12f, k => shield.localRotation = Quaternion.Euler(Mathf.Sin(k * 9f) * 4f, k * 260f, Mathf.Sin(k * 7f) * 5f)); Music.PlayHush(1.2f); d.Shake(0.09f); yield return 1.9f;

            // No answer, only a flute
            kuro.head.Find("Flute").gameObject.SetActive(true); kuro.weapon.gameObject.SetActive(false); kuro.act = CharacterMotion.Act.Flute; Face(kuro.transform, 128f, d, 0.8f); d.Shot(5f, k0 + V(-2.6f, 1.6f, -7.6f), k0 + V(1.6f, 1.7f, 0f), k0 + V(-1.4f, 1.7f, -6.4f), k0 + V(1.7f, 1.7f, 0f), 40f, 38f); d.Focus(() => kuro.head.position, 45f);
            yield return 0.4f; d.Say("Kuro-Neko has no answer. He has a song.", 3.4f); Music.FilmMix(0.8f, 0.4f, 0f, 0f, 0f, 0f, 0.15f); Music.SetWind(0f); yield return 3.4f; d.FadeTo(1f, 0.7f); yield return 0.8f;
        }

        // ==================== 3. FINALE ====================
        private static IEnumerator<float> Finale(CinemaDirector d)
        {
            d.Flash(new Color(1f, 0.96f, 0.88f, 1f), 1.6f); var arena = d.Go("arena"); var kuro = arena.Actor("Kuro"); var guard = arena.Actor("Guardian"); arena.Part("Shield").gameObject.SetActive(false); for (int i = 0; i < 5; i++) arena.Part("Voice_" + i).localScale = Vector3.zero;
            Vector3 g = guard.transform.localPosition, k0 = V(14.1f, g.y - 0.04f, 0f); kuro.transform.localPosition = k0; kuro.act = CharacterMotion.Act.None; kuro.weapon.gameObject.SetActive(true); kuro.head.Find("Flute").gameObject.SetActive(false); guard.kneel = 1f; guard.weapon.gameObject.SetActive(false); guard.transform.localRotation = Quaternion.Euler(0f, 236f, 0f); kuro.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Hush.Inside = false; Hush.Gray = 0.92f; Hush.Radius = -6f; Hush.Softness = 0.8f; Hush.Center = arena.transform.position + k0 + Vector3.up; Music.FilmMix(2f, 0f, 0f, 0f, 0f, 0f); Music.SetWind(0.8f);

            d.Shot(7.4f, g + V(-6.6f, 2.0f, -10.5f), g + V(-1.8f, 1.6f, 0f), g + V(-4.4f, 1.7f, -8.4f), g + V(-1.8f, 1.5f, 0f), 42f, 40f); yield return 2.4f; d.Say("The armor broke. The silence did not.", 3.8f); yield return 4.6f;

            // He puts the sword away and sits down
            kuro.weapon.gameObject.SetActive(false); Face(kuro.transform, 142f, d, 0.8f); d.Over(1.1f, k => kuro.seat = UiKit.Ease(k)); d.Shot(5.6f, k0 + V(-1.8f, 1.5f, -5.6f), k0 + V(0.5f, 0.95f, 0f), k0 + V(-1.0f, 1.3f, -4.6f), k0 + V(0.5f, 0.95f, 0f), 38f, 36f); d.Focus(() => kuro.head.position, 65f);
            d.Say("He could have struck once more.", 2.6f); yield return 2.9f; kuro.head.Find("Flute").gameObject.SetActive(true); kuro.act = CharacterMotion.Act.Flute; d.Say("He sat down and played instead.", 2.8f); yield return 1.1f;
            Music.PlayNoteTone(NoteId.Do, 1.3f); Music.SetWind(0.2f); Hush.Edge = 1.4f; Hush.Softness = 0.7f; d.Over(5f, k => Hush.Radius = Mathf.Lerp(-0.2f, 2.3f, UiKit.Ease(k))); yield return 1.6f; Music.RestartSong(0.02f); Music.FilmMix(0.9f, 0.7f, 0.9f, 0f, 0f, 0f); kuro.sway = 0.7f;

            // The gold reaches him
            d.Shot(10.6f, g + V(-3.4f, 1.2f, -4.8f), g + V(-0.1f, 1.75f, 0f), g + V(-2.2f, 1.5f, -3.7f), g + V(0f, 1.85f, 0f), 36f, 31f); d.Focus(() => guard.head.position, 80f); yield return 1.6f; d.Over(3.4f, k => Hush.Radius = Mathf.Lerp(2.3f, 6.4f, UiKit.Ease(k))); guard.LookAt = kuro.head; yield return 1.0f;
            guard.Talking = true; d.Say("*Guardian:*  There was a wrong note in it. In the old song.", 3.8f); yield return 3.9f; guard.Talking = false; yield return 0.3f; guard.Talking = true; d.Say("*Guardian:*  I had forgotten that it was my favorite part.", 3.8f); yield return 2.6f; guard.Talking = false; guard.eyesClosed = true; yield return 1.2f;

            // The voices go home
            float[] back = { 0.9f, 0f, 0f, 0f };
            for (int i = 0; i < 4; i++)
            {
                var town = d.Go(Towns[i]); var who = town.Actor("Player"); var voice = town.Part("Voice"); var act = who.act; Vector3 home = voice.localPosition; who.act = CharacterMotion.Act.None; who.LookAt = voice; back[i] = 0.95f; TownShot(d, i, 3.1f);
                Hush.Center = who.transform.position + Vector3.up * 1.5f; Hush.Softness = 1.2f; Hush.Radius = -3f; Hush.Edge = 1.3f; voice.localScale = Vector3.one * 0.42f; d.Over(1.0f, k => voice.localPosition = home + V(-(1f - k) * 5f, (1f - k) * (1f - k) * 6f, (1f - k) * 3f));
                yield return 0.95f; who.act = act; who.sway = 1f; Music.PlayNoteTone((NoteId)i, 0.8f); Music.FilmMix(2.5f, 0.8f, back[0], back[1], back[2], back[3]); d.Over(1.9f, k => Hush.Radius = Mathf.Lerp(0f, 90f, k * k * k)); yield return 2.05f;
            }
            Hush.Clear();

            // Everyone, badly, loudly, together
            var lake = d.Go("lake"); lake.Part("Party").gameObject.SetActive(true); foreach (var p in new[] { "Ponta", "Kame", "Gama", "Koto", "Kuro", "Guardian", "Toma", "Hane" }) lake.Actor(p).sway = 1f; lake.Actor("Kuro").act = CharacterMotion.Act.Flute; for (int i = 0; i < 4; i++) Float(d, lake.Part("Voice_" + i), 24f, 3.4f, 0.32f);
            Music.FilmMix(2f, 1f, 1f, 1f, 1f, 1f); d.Focus(null, 0f); d.Shot(12.4f, V(1.0f, 2.6f, -12.5f), V(6.4f, 2.5f, 0f), V(7.6f, 2.9f, -10.8f), V(7.4f, 2.5f, 0f), 42f, 42f); for (int n = 0; n < 3; n++) Hop(lake.Part("Kitten" + n), d, 0.4f * n, 0.20f, 34);
            yield return 1.0f; d.Say("That night the valley played badly, loudly, and together.", 4.2f); yield return 4.8f; Music.PlayMiss(); foreach (var p in new[] { "Ponta", "Kame", "Gama", "Toma", "Hane", "Guardian" }) Hop(lake.Part(p), d, p.Length * 0.03f, p == "Guardian" ? 0.07f : 0.15f, 4);
            yield return 0.6f; d.Say("Nobody asked the Guardian to leave. He laughed first.", 4.4f); yield return 5.6f;

            if (DemoTour.On) { d.FadeTo(1f, 1.4f); Music.FilmMix(0.4f, 0.5f, 0f, 0f, 0f, 0f); yield return 1.5f; yield break; } // the short demo ends on its own page, the credits wait on the title screen

            d.Shot(32f, V(7.6f, 2.9f, -10.8f), V(7.4f, 2.5f, 0f), V(-3f, 13f, -17f), V(-4f, 15f, 24f), 42f, 50f); yield return 3.4f; d.Over(3f, k => d.SetGrade(-0.95f * k, 0f));
            d.Credits("<size=84>ARPEGGIO</size>\n*The Song the Valley Forgot*\n\n\n*Game design, story and development*\nSemih Utku Canverdi\nElif Beliz Özçimen\n\n*Made for*\nSENG216, Group 6\n\n*Lullaby*\nValley Nocturne\nElif Beliz Özçimen, made with OpenAI Codex\n\n*Instruments*\nFluidSynth and the TimGM6mb soundfont\n\n*Region themes and effects*\nComposed in code with a generative AI tool\n\n*Nature models*\nQuaternius\n\n*Made in*\nUnity 6\n\n\n\nThank you for listening.\n*Wrong notes included.*", 25f);
            yield return 24.2f; d.FadeTo(1f, 2f); Music.FilmMix(0.4f, 0.5f, 0f, 0f, 0f, 0f); yield return 2.1f;
        }

        // ==================== A VOICE COMES HOME ====================
        public static IEnumerator<float> VoiceComesHome(CinemaDirector d, NoteId note, SamuraiCatController cat)
        {
            string[] name = { "Re", "Mi", "Sol", "La", "Do" }, voice = { "The voice of the *lantern town*. The flute is playing again.", "The voice of the *waterfall temple*. The viola is playing again.", "The voice of the *bamboo pass*. The strings are playing again.", "The voice of the *pillow town*. The harp is playing again.", "" };
            int i = Mathf.Clamp((int)note, 0, 4); var motion = cat.GetComponent<CharacterMotion>(); Vector3 c = cat.transform.position, eye = d.Cam.transform.position; float fov = d.Cam.fieldOfView, pitch = Mathf.Tan(4.5f * Mathf.Deg2Rad); Vector3 near = c + V(1.9f * cat.FacingSign, 2.05f, -7.4f), ahead = V(0f, -pitch * 10f, 10f);
            var mix = new float[4]; for (int n = 0; n < 4; n++) mix[n] = ArpeggioSession.NotesInSack[n] ? 0.35f : 0f; mix[i] = 1f; Music.FilmMix(1.4f, 0.4f, mix[0], mix[1], mix[2], mix[3]); // the new instrument steps forward
            d.Shot(1.3f, eye, eye + ahead, near, near + ahead, fov, 36f); motion.act = CharacterMotion.Act.Reach; if (motion.weapon != null) motion.weapon.gameObject.SetActive(false); var gold = d.Voice; gold.gameObject.SetActive(true); d.Over(4.3f, k => { float s = k * 4.3f; gold.position = c + V(0f, Mathf.Lerp(3.3f, 2.25f, UiKit.Ease(s / 1.2f)) + Mathf.Sin(s * 2.4f) * 0.05f, -0.15f); gold.localScale = Vector3.one * 0.30f * UiKit.Ease(s / 0.5f) * UiKit.Ease((4.3f - s) / 0.5f); gold.rotation = Quaternion.Euler(0f, Mathf.Sin(s * 1.8f) * 40f, 0f); }); Hush.Center = c + Vector3.up * 1.8f; Hush.Softness = 0.7f; d.Over(2.6f, k => { Hush.Radius = Mathf.Lerp(0f, 34f, k * k); Hush.Edge = 1.7f * (1f - k); Hush.Softness = Mathf.Lerp(0.7f, 4f, k); });
            GameFeelManager.Instance?.SpawnSparkBurst(c + Vector3.up * 2.1f, new Color(1f, 0.86f, 0.40f), 26, 4.2f); yield return 0.5f; d.Title(name[i], "", 4.2f); d.Say(voice[i], 4.4f); yield return 3.7f;
            motion.act = CharacterMotion.Act.None; if (motion.weapon != null) motion.weapon.gameObject.SetActive(true); Vector3 now = d.Cam.transform.position; d.Shot(0.95f, now, now + ahead, eye, eye + ahead, 36f, fov); yield return 0.95f; Hush.Clear();
        }
    }
}

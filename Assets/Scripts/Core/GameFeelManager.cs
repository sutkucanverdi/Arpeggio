using System.Collections;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Everything that answers a blow: hit-stop, sparks, rings of sound, petals, dust and small notes.
    /// All of it runs through seven shared particle systems, so a big fight costs no garbage.
    /// </summary>
    public class GameFeelManager : MonoBehaviour
    {
        public static GameFeelManager Instance { get; private set; }
        private static Shader _shader;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Instance = null; _shader = null; }

        private ParticleSystem _sparks, _motes, _stars, _rings, _petals, _dust, _notes;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _sparks = MakeSystem("Sparks", ProceduralUiIcons.Streak, 2.6f, 0.85f, 1.1f, Shrink(), 700);
            var sr = _sparks.GetComponent<ParticleSystemRenderer>(); sr.renderMode = ParticleSystemRenderMode.Stretch; sr.velocityScale = 0.045f; sr.lengthScale = 1.6f;
            var drag = _sparks.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 3.2f; drag.multiplyDragByParticleSize = false; drag.multiplyDragByParticleVelocity = false;

            _motes = MakeSystem("Motes", ProceduralUiIcons.SoftGlow, 1.9f, 0.9f, -0.10f, Shrink(), 400); Drift(_motes, 0.55f);
            _stars = MakeSystem("Stars", ProceduralUiIcons.Star, 1.7f, 0.85f, 0f, Curve(0.35f, 1f, 0.7f), 60);
            _rings = MakeSystem("Rings", ProceduralUiIcons.SoundRing, 1.8f, 0.75f, 0f, new AnimationCurve(new Keyframe(0f, 0.10f, 0f, 3.4f), new Keyframe(1f, 1f, 0f, 0f)), 60);
            _petals = MakeSystem("Petals", ProceduralUiIcons.Petal, 1.05f, 0f, 0.22f, Curve(0.6f, 1f, 0.5f), 300); Drift(_petals, 1.1f);
            var spin = _petals.rotationOverLifetime; spin.enabled = true; spin.z = new ParticleSystem.MinMaxCurve(-3.4f, 3.4f);
            _dust = MakeSystem("Dust", ProceduralUiIcons.SoftGlow, 0.95f, 0f, -0.03f, Curve(0.45f, 0.9f, 1.25f), 160);
            var slow = _dust.limitVelocityOverLifetime; slow.enabled = true; slow.drag = 2.6f; slow.multiplyDragByParticleSize = false; slow.multiplyDragByParticleVelocity = false;
            _notes = MakeSystem("Notes", ProceduralUiIcons.NoteGlyph, 1.7f, 0.35f, -0.06f, Curve(0.3f, 1f, 0.75f), 60); Drift(_notes, 0.35f);
        }

        /// <summary>A material of light or see-through paint in the game's own effect shader.</summary>
        public static Material FxMaterial(Texture tex, float boost, float add)
        {
            if (_shader == null) _shader = Resources.Load<Shader>("Shaders/ArpeggioFx");
            var m = new Material(_shader); if (tex != null) m.SetTexture("_MainTex", tex); m.SetFloat("_Boost", boost); m.SetFloat("_Add", add); return m;
        }

        private static AnimationCurve Shrink() => new AnimationCurve(new Keyframe(0f, 1f, 0f, -0.2f), new Keyframe(1f, 0f, -1.8f, 0f));
        private static AnimationCurve Curve(float a, float b, float c) => new AnimationCurve(new Keyframe(0f, a), new Keyframe(0.28f, b), new Keyframe(1f, c));

        private ParticleSystem MakeSystem(string name, Sprite shape, float boost, float add, float gravity, AnimationCurve size, int max)
        {
            var go = new GameObject("Fx_" + name); go.transform.SetParent(transform, false); var p = go.AddComponent<ParticleSystem>(); p.Stop();
            var main = p.main; main.loop = true; main.playOnAwake = true; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = max; main.gravityModifier = gravity; main.startSpeed = 0f; main.scalingMode = ParticleSystemScalingMode.Shape;
            var em = p.emission; em.enabled = false; var sh = p.shape; sh.enabled = false;
            var sz = p.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, size);
            var col = p.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.35f), new GradientAlphaKey(0f, 1f) }); col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = FxMaterial(shape.texture, boost, add); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 3f;
            p.Play(); return p;
        }

        private static void Drift(ParticleSystem p, float strength) { var n = p.noise; n.enabled = true; n.strength = strength; n.frequency = 0.6f; n.scrollSpeed = 0.4f; n.quality = ParticleSystemNoiseQuality.Medium; }

        private static void Emit(ParticleSystem p, Vector3 pos, Vector3 vel, float size, float life, Color c, float spin = 0f)
        {
            if (p == null) return; float m = Mathf.Max(1f, Mathf.Max(c.r, Mathf.Max(c.g, c.b))); c = new Color(c.r / m, c.g / m, c.b / m, Mathf.Clamp01(c.a));
            p.Emit(new ParticleSystem.EmitParams { position = pos, velocity = vel, startSize = size, startLifetime = life, startColor = c, rotation = spin, applyShapeToPosition = false }, 1);
        }

        // ---------------- time
        private Coroutine _time; private bool _slow; private float _stopUntil;

        /// <summary>The world holds its breath. A longer stop is never cut short by a shorter one.</summary>
        public void HitStop(float duration = 0.045f)
        {
            if (_slow) return; _stopUntil = Mathf.Max(_stopUntil, Time.unscaledTime + duration);
            if (_time == null) _time = StartCoroutine(HitStopCo());
        }

        private IEnumerator HitStopCo()
        {
            Time.timeScale = 0.08f; while (Time.unscaledTime < _stopUntil) yield return null;
            Normal(); _time = null;
        }

        /// <summary>For the last blow of a duel.</summary>
        public void SlowMotion(float scale, float seconds) { if (_time != null) StopCoroutine(_time); _time = StartCoroutine(SlowCo(scale, seconds)); }

        /// <summary>The world runs slowly on purpose, and everybody in it. A hit-stop does not count.</summary>
        public static bool InSlowMotion => Instance != null && Instance._slow;

        public void EndSlowMotion() { if (!_slow || _time == null) return; StopCoroutine(_time); _time = null; _slow = false; Normal(); }

        private IEnumerator SlowCo(float scale, float seconds)
        {
            _slow = true; for (float t = 0f; t < seconds * 0.6f; t += Rested) { Time.timeScale = Resting ? 0f : scale; yield return null; } // a pause menu stays a pause
            for (float t = 0f; t < seconds * 0.4f; t += Rested) { Time.timeScale = Resting ? 0f : Mathf.Lerp(scale, 1f, t / (seconds * 0.4f)); yield return null; }
            _slow = false; Normal(); _time = null;
        }

        private static float Rested => Resting ? 0f : Time.unscaledDeltaTime;
        private static bool Resting => GameManager.Instance != null && (GameManager.Instance.IsMenuOpen || GameManager.Instance.IsMapOpen);
        private static void Normal() => Time.timeScale = Resting ? 0f : 1f;
        private void OnDisable() { if (_time != null) Time.timeScale = 1f; }

        // ---------------- light
        public void SpawnSparkBurst(Vector3 pos, Color color, int count = 12, float speed = 4.5f, float size = 0.14f)
        {
            pos.z -= 0.35f; float turn = Random.Range(0f, 6.28f);
            for (int i = 0; i < count; i++)
            {
                float a = turn + (i + Random.Range(-0.4f, 0.4f)) / count * Mathf.PI * 2f; var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a) + 0.25f, Random.Range(-0.3f, 0.3f));
                Emit(_sparks, pos + dir * 0.12f, dir * speed * Random.Range(0.8f, 2.1f), size * Random.Range(0.55f, 1.05f), Random.Range(0.22f, 0.50f), Color.Lerp(color, Color.white, Random.Range(0f, 0.35f)));
            }
            for (int i = 0; i < count / 2; i++) Emit(_motes, pos + Random.insideUnitSphere * 0.25f, Random.insideUnitSphere * speed * 0.32f + Vector3.up * 0.5f, size * Random.Range(0.9f, 1.8f), Random.Range(0.6f, 1.25f), color);
            Emit(_motes, pos, Vector3.zero, size * 9f, 0.18f, Fade(color, 0.16f));
        }

        public void SpawnSoundRing(Vector3 pos, Color color, float maxRadius = 2.6f, float duration = 0.42f)
        {
            pos.z -= 0.30f; Emit(_rings, pos, Vector3.zero, maxRadius * 2.1f, duration * 1.25f, color); Emit(_rings, pos, Vector3.zero, maxRadius * 1.45f, duration * 1.05f, Fade(color, 0.45f));
        }

        /// <summary>A blade meets something: a star where it lands and sparks that fly on in its direction.</summary>
        public void Hit(Vector3 pos, float side, Color color, bool heavy = false)
        {
            pos.z -= 0.55f; int n = heavy ? 22 : 12; float power = heavy ? 1.45f : 1f;
            Emit(_stars, pos, Vector3.zero, 2.1f * power, heavy ? 0.18f : 0.12f, Fade(Color.Lerp(color, Color.white, 0.25f), 0.85f), Random.Range(-0.5f, 0.5f)); Emit(_motes, pos, Vector3.zero, 1.5f * power, 0.14f, Fade(color, 0.26f));
            for (int i = 0; i < n; i++)
            {
                float a = Random.Range(-52f, 60f) * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Cos(a) * side, Mathf.Sin(a), Random.Range(-0.25f, 0.25f));
                Emit(_sparks, pos, dir * Random.Range(5f, 15f) * power, Random.Range(0.07f, 0.15f) * power, Random.Range(0.18f, 0.42f), Color.Lerp(color, Color.white, Random.Range(0f, 0.5f)));
            }
            if (heavy) SpawnSoundRing(pos, color, 2.2f, 0.28f);
        }

        /// <summary>Light runs over a drawn weapon: the blow comes now.</summary>
        public void Glint(Vector3 pos, Color color, float size = 1f)
        {
            pos.z -= 0.7f; Emit(_stars, pos, Vector3.zero, 1.7f * size, 0.24f, Color.Lerp(color, Color.white, 0.45f), 0.35f); Emit(_motes, pos, Vector3.zero, 0.9f * size, 0.20f, Fade(color, 0.35f));
        }

        /// <summary>Blossom petals carried off by a blow.</summary>
        public void Petals(Vector3 pos, int count, float speed = 3.6f, float side = 0f)
        {
            pos.z -= 0.3f;
            for (int i = 0; i < count; i++)
            {
                var v = new Vector3(Random.Range(-1f, 1f) + side * 0.9f, Random.Range(-0.1f, 1.25f), Random.Range(-0.4f, 0.4f)) * speed * Random.Range(0.45f, 1f);
                Emit(_petals, pos + Random.insideUnitSphere * 0.4f, v, Random.Range(0.13f, 0.26f), Random.Range(0.9f, 1.9f), Color.Lerp(new Color(1f, 0.62f, 0.80f), new Color(1f, 0.92f, 0.95f), Random.value), Random.Range(0f, 6.28f));
            }
        }

        /// <summary>One petal or leaf that a steady wind carries along.</summary>
        public void Drift(Vector3 pos, Vector3 vel, Color tint)
        {
            Emit(_petals, pos, vel * Random.Range(0.7f, 1.1f) + new Vector3(Random.Range(-0.6f, 0.6f), 0f, 0f), Random.Range(0.14f, 0.28f), Random.Range(0.8f, 1.5f), Color.Lerp(tint, Color.white, Random.Range(0f, 0.4f)), Random.Range(0f, 6.28f));
            if (Random.value < 0.35f) Emit(_sparks, pos + Vector3.forward * 0.4f, vel * 1.6f, 0.10f, 0.35f, Fade(tint, 0.35f));
        }

        /// <summary>Dust that rolls along the ground. side 0 = both ways.</summary>
        public void Dust(Vector3 pos, float side, int count = 6, float size = 0.55f, float speed = 2.2f)
        {
            pos.z -= 0.35f;
            for (int i = 0; i < count; i++)
            {
                float s = side != 0f ? side : (i % 2 == 0 ? 1f : -1f);
                Emit(_dust, pos + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.04f, 0.16f), 0f), new Vector3(s * Random.Range(0.4f, 1f) * speed, Random.Range(0.1f, 0.7f), 0f), size * Random.Range(0.7f, 1.3f), Random.Range(0.35f, 0.75f), new Color(0.86f, 0.80f, 0.92f, Random.Range(0.16f, 0.34f)));
            }
        }

        /// <summary>Speed lines behind somebody who rushes past.</summary>
        public void Streak(Vector3 pos, float side, Color color)
        {
            for (int i = 0; i < 3; i++) Emit(_sparks, pos + new Vector3(Random.Range(-0.5f, 0.1f) * side, Random.Range(-0.7f, 0.7f), -0.3f), new Vector3(side * Random.Range(9f, 17f), 0f, 0f), Random.Range(0.10f, 0.17f), Random.Range(0.10f, 0.20f), Fade(color, 0.55f));
            Emit(_motes, pos + Vector3.back * 0.2f, Vector3.zero, 1.2f, 0.14f, Fade(color, 0.12f));
        }

        /// <summary>Small notes that rise from a blow in time.</summary>
        public void Notes(Vector3 pos, Color color, int count = 1)
        {
            pos.z -= 0.6f; for (int i = 0; i < count; i++) Emit(_notes, pos + new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(0f, 0.4f), 0f), new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(1.6f, 2.8f), 0f), Random.Range(0.34f, 0.50f), Random.Range(0.7f, 1.1f), color, Random.Range(-0.25f, 0.25f));
        }

        private static Color Fade(Color c, float a) { c.a *= a; return c; }
    }
}

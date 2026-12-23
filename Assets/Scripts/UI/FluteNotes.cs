using UnityEngine;

namespace Arpeggio
{
    /// <summary>Golden notes that rise from the flute on the beat of the lullaby.</summary>
    public class FluteNotes : MonoBehaviour
    {
        private ParticleSystem _ps; private float _beat;
        private void Start()
        {
            var go = new GameObject("FluteNotes"); go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(-0.55f, 1.5f, 0.45f); _ps = go.AddComponent<ParticleSystem>(); _ps.Stop();
            var m = _ps.main; m.loop = false; m.startLifetime = 4.5f; m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.20f, 0.32f); m.startColor = new Color(1f, 0.82f, 0.42f); m.simulationSpace = ParticleSystemSimulationSpace.World; var e = _ps.emission; e.enabled = false; var s = _ps.shape; s.enabled = false;
            var v = _ps.velocityOverLifetime; v.enabled = true; v.x = new ParticleSystem.MinMaxCurve(-0.75f, -0.30f); v.y = new ParticleSystem.MinMaxCurve(0.35f, 0.70f); v.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f); var n = _ps.noise; n.enabled = true; n.strength = 0.35f; n.frequency = 0.5f;
            var c = _ps.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.90f, 0.62f), 0f), new GradientColorKey(new Color(1f, 0.70f, 0.36f), 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) }); c.color = g;
            var r = _ps.GetComponent<ParticleSystemRenderer>(); var mat = new Material(Shader.Find("Sprites/Default")); mat.mainTexture = ProceduralUiIcons.NoteGlyph.texture; r.material = mat; _ps.Play();
        }
        private void Update() { _beat -= Time.deltaTime; if (_beat > 0f) return; _beat = 0.75f; _ps.Emit(1); }
    }
}

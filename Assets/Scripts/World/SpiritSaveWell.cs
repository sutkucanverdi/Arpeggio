using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Ori-style Spirit Well / Resonance Save Shrine.
    /// Pressing [E] near a Spirit Well kindles it as the active respawn checkpoint,
    /// restores full Life and Energy, and saves all collected Notes & Abilities to disk.
    /// </summary>
    public class SpiritSaveWell : MonoBehaviour, IInteractable
    {
        [SerializeField] private string wellId = "CourtyardWell";
        [SerializeField] private string wellDisplayName = "Courtyard Spirit Spring";
        [SerializeField] private bool isDefaultStartingWell;
        [SerializeField] private Renderer water;
        [SerializeField] private Renderer lamps;
        [SerializeField] private Light wellLight;

        private bool _isActiveCheckpoint;
        private MaterialPropertyBlock _mpb; private ParticleSystem _motes; private LineRenderer _spout; private float _glow, _drop;

        public string WellId => wellId;
        public string WellDisplayName => wellDisplayName;
        public bool IsDefaultStartingWell => isDefaultStartingWell;
        public bool IsActiveCheckpoint => _isActiveCheckpoint;
        public Vector3 RespawnPosition => new Vector3(transform.position.x, transform.position.y + 0.55f, 0f);

        public void Configure(string id, string displayName, bool defaultStart, Renderer waterDisc, Renderer paperLamps, Light pointLight)
        {
            wellId = id;
            wellDisplayName = displayName;
            isDefaultStartingWell = defaultStart;
            water = waterDisc;
            lamps = paperLamps;
            wellLight = pointLight;
        }

        private void Start()
        {
            BuildWater();

            bool matchesSaved = ArpeggioSession.HasCheckpoint && ArpeggioSession.CheckpointWellId == wellId;
            if (matchesSaved || (!ArpeggioSession.HasCheckpoint && isDefaultStartingWell))
            {
                SetVisualActive(true);
                if (!ArpeggioSession.HasCheckpoint && isDefaultStartingWell)
                {
                    ArpeggioSession.SetInitialCheckpoint(
                        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                        wellId,
                        wellDisplayName,
                        RespawnPosition);
                }
            }
            else
            {
                SetVisualActive(false);
            }
        }

        /// <summary>The thread of water from the spout and the lights that rise from the bowl.</summary>
        private void BuildWater()
        {
            _spout = new GameObject("Spout").AddComponent<LineRenderer>(); _spout.transform.SetParent(transform, false); _spout.useWorldSpace = false; _spout.sharedMaterial = GameFeelManager.FxMaterial(ProceduralUiIcons.Streak.texture, 1.1f, 0.5f);
            _spout.positionCount = 6; for (int i = 0; i < 6; i++) { float t = i / 5f; _spout.SetPosition(i, new Vector3(0.36f - 0.20f * t, Mathf.Lerp(1.16f, 0.76f, t * t), 1.62f - 0.06f * t)); } _spout.startWidth = 0.09f; _spout.endWidth = 0.13f; _spout.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var go = new GameObject("Lights"); go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(0f, 0.85f, 1.5f); _motes = go.AddComponent<ParticleSystem>(); _motes.Stop();
            var m = _motes.main; m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3f); m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.20f); m.startColor = new Color(1f, 0.86f, 0.48f, 0.9f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 40;
            var e = _motes.emission; e.rateOverTime = 9f; var s = _motes.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(1.5f, 0.05f, 1.0f); var v = _motes.velocityOverLifetime; v.enabled = true; v.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f); v.y = new ParticleSystem.MinMaxCurve(0.45f, 1.0f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var c = _motes.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) }); c.color = g;
            _motes.GetComponent<ParticleSystemRenderer>().sharedMaterial = GameFeelManager.FxMaterial(ProceduralUiIcons.GlowOrb.texture, 1.5f, 0.8f);
        }

        private void Update()
        {
            _glow = Mathf.MoveTowards(_glow, _isActiveCheckpoint ? 1f : 0f, Time.deltaTime * 1.4f); float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f); _mpb ??= new MaterialPropertyBlock();
            Color cool = new Color(0.16f, 0.34f, 0.46f), warm = new Color(1f, 0.78f, 0.36f) * (0.95f + 0.25f * breath), now = Color.Lerp(cool, warm, _glow);
            if (water != null) { _mpb.SetColor("_BaseColor", now); water.SetPropertyBlock(_mpb); }
            if (lamps != null) { _mpb.SetColor("_BaseColor", Color.Lerp(new Color(0.34f, 0.32f, 0.42f), Color.white * (1.05f + 0.10f * breath), _glow)); lamps.SetPropertyBlock(_mpb); }
            if (_spout != null) { Color w = Color.Lerp(new Color(0.60f, 0.84f, 1f, 0.55f), new Color(1f, 0.88f, 0.60f, 0.8f), _glow); _spout.startColor = _spout.endColor = w; _spout.widthMultiplier = 1f + 0.12f * Mathf.Sin(Time.time * 17f); }
            if (_motes != null && _motes.isPlaying != _isActiveCheckpoint) { if (_isActiveCheckpoint) _motes.Play(); else _motes.Stop(); }
            if (wellLight != null) { wellLight.color = Color.Lerp(new Color(0.45f, 0.80f, 1f), new Color(1f, 0.78f, 0.42f), _glow); wellLight.intensity = Mathf.Lerp(1.1f, 3.4f + 0.4f * breath, _glow); wellLight.range = Mathf.Lerp(6f, 11f, _glow); }
        }

        public void SetVisualActive(bool active) => _isActiveCheckpoint = active;

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<SamuraiCatController>(out var cat))
            {
                string prompt = _isActiveCheckpoint
                    ? "Press [E] to *rest and save*"
                    : "Press [E] to wake the *Spirit Spring* and save";
                cat.SetNearbyInteractable(this, prompt);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<SamuraiCatController>(out var cat))
            {
                cat.ClearNearbyInteractable(this);
            }
        }

        public void Interact(SamuraiCatController player)
        {
            GameManager.Instance?.ActivateSpiritWell(this);
            if (player != null)
            {
                player.SetNearbyInteractable(this, "Press [E] to *rest and save*");
            }
        }
    }
}

using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Controls Ori-inspired value separation and soft atmospheric mood:
    /// deep misty twilight backgrounds with warm cherry-blossom sunlight that gradually blooms
    /// brighter and warmer as the Samurai Cat collects Sacred Notes into his backpack sack.
    /// </summary>
    public class AtmosphereManager : MonoBehaviour
    {
        public static AtmosphereManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => Instance = null;

        [Header("Scene Lighting References")]
        [SerializeField] private Light directionalLight;
        [SerializeField] private Material skyMaterial;
        [SerializeField] private ParticleSystem sakuraPetals;

        private SanctuaryZone _currentZone = SanctuaryZone.Courtyard;
        private int _awakenedNotes;
        private bool _fullBloom;

        private Color _curFog;
        private Color _curAmbient;
        private Color _curSkyTop;
        private Color _curSkyMid;
        private Color _curSkyHorizon;
        private Color _curSunColor;
        private float _curSunIntensity = 1.15f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Configure(Light sun, Material skyMat, ParticleSystem petals)
        {
            directionalLight = sun;
            skyMaterial = skyMat;
            sakuraPetals = petals;
        }

        private void Start()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 16f;
            RenderSettings.fogEndDistance = 72f;

            GetTargets(out _curFog, out _curAmbient, out _curSkyTop, out _curSkyMid, out _curSkyHorizon, out _curSunColor, out _curSunIntensity);
            ApplyColors();
        }

        public void SetZone(SanctuaryZone zone) => _currentZone = zone;

        public void OnNoteAwakened(int noteCount)
        {
            _awakenedNotes = Mathf.Clamp(noteCount, 0, 4);
            if (sakuraPetals != null)
            {
                var em = sakuraPetals.emission;
                em.rateOverTime = 14f + _awakenedNotes * 8f;
            }
        }

        public void TriggerFullBloom()
        {
            _fullBloom = true;
            if (sakuraPetals != null)
            {
                var em = sakuraPetals.emission;
                em.rateOverTime = 65f;
            }
        }

        private void Update()
        {
            GetTargets(out var tFog, out var tAmb, out var tTop, out var tMid, out var tHor, out var tSun, out float tInt);
            float s = Time.deltaTime * 1.4f;
            _curFog = Color.Lerp(_curFog, tFog, s);
            _curAmbient = Color.Lerp(_curAmbient, tAmb, s);
            _curSkyTop = Color.Lerp(_curSkyTop, tTop, s);
            _curSkyMid = Color.Lerp(_curSkyMid, tMid, s);
            _curSkyHorizon = Color.Lerp(_curSkyHorizon, tHor, s);
            _curSunColor = Color.Lerp(_curSunColor, tSun, s);
            _curSunIntensity = Mathf.Lerp(_curSunIntensity, tInt, s);
            ApplyColors();
        }

        private void GetTargets(
            out Color fog, out Color amb, out Color skyTop, out Color skyMid, out Color skyHor,
            out Color sunCol, out float sunInt)
        {
            float bloomT = _fullBloom ? 1f : _awakenedNotes * 0.22f;

            if (_fullBloom)
            {
                fog = new Color(0.54f, 0.38f, 0.44f);
                amb = new Color(0.32f, 0.24f, 0.30f);
                skyTop = new Color(0.24f, 0.28f, 0.46f);
                skyMid = new Color(0.86f, 0.56f, 0.64f);
                skyHor = new Color(1.00f, 0.84f, 0.64f);
                sunCol = new Color(1.00f, 0.90f, 0.78f);
                sunInt = 1.65f;
                return;
            }

            switch (_currentZone)
            {
                case SanctuaryZone.BossSanctum:
                    fog = new Color(0.14f, 0.11f, 0.22f);
                    amb = new Color(0.14f, 0.12f, 0.22f);
                    skyTop = new Color(0.06f, 0.06f, 0.14f);
                    skyMid = new Color(0.18f, 0.13f, 0.28f);
                    skyHor = new Color(0.36f, 0.22f, 0.36f);
                    sunCol = new Color(0.66f, 0.58f, 0.95f);
                    sunInt = 0.95f;
                    break;
                case SanctuaryZone.SilentBridge:
                    fog = Color.Lerp(new Color(0.17f, 0.19f, 0.29f), new Color(0.26f, 0.30f, 0.44f), bloomT);
                    amb = new Color(0.16f, 0.18f, 0.28f);
                    skyTop = new Color(0.09f, 0.12f, 0.24f);
                    skyMid = new Color(0.26f, 0.30f, 0.45f);
                    skyHor = new Color(0.56f, 0.54f, 0.66f);
                    sunCol = new Color(0.78f, 0.84f, 1.00f);
                    sunInt = 1.15f;
                    break;
                case SanctuaryZone.LanternTerrace:
                    fog = Color.Lerp(new Color(0.28f, 0.18f, 0.20f), new Color(0.45f, 0.28f, 0.24f), bloomT);
                    amb = new Color(0.24f, 0.16f, 0.18f);
                    skyTop = new Color(0.14f, 0.10f, 0.20f);
                    skyMid = new Color(0.48f, 0.24f, 0.26f);
                    skyHor = new Color(0.88f, 0.56f, 0.36f);
                    sunCol = new Color(1.00f, 0.78f, 0.52f);
                    sunInt = 1.35f;
                    break;
                case SanctuaryZone.ChimeGorge:
                    fog = Color.Lerp(new Color(0.16f, 0.27f, 0.34f), new Color(0.24f, 0.36f, 0.44f), bloomT);
                    amb = new Color(0.16f, 0.24f, 0.30f);
                    skyTop = new Color(0.11f, 0.16f, 0.30f);
                    skyMid = new Color(0.26f, 0.44f, 0.52f);
                    skyHor = new Color(0.76f, 0.84f, 0.78f);
                    sunCol = new Color(0.92f, 0.96f, 0.90f);
                    sunInt = 1.36f;
                    break;
                default: // Courtyard & SpringGarden — warm misty cherry-blossom golden twilight (Ori contrast!)
                    fog = Color.Lerp(new Color(0.26f, 0.20f, 0.28f), new Color(0.44f, 0.30f, 0.38f), bloomT);
                    amb = Color.Lerp(new Color(0.20f, 0.17f, 0.24f), new Color(0.28f, 0.22f, 0.28f), bloomT);
                    skyTop = new Color(0.12f, 0.13f, 0.25f);
                    skyMid = Color.Lerp(new Color(0.40f, 0.26f, 0.36f), new Color(0.68f, 0.42f, 0.52f), bloomT);
                    skyHor = Color.Lerp(new Color(0.76f, 0.56f, 0.52f), new Color(0.96f, 0.76f, 0.62f), bloomT);
                    sunCol = new Color(1.00f, 0.86f, 0.76f);
                    sunInt = 1.28f + bloomT * 0.22f;
                    break;
            }
        }

        private void ApplyColors()
        {
            RenderSettings.fogColor = _curFog;
            RenderSettings.ambientLight = _curAmbient;

            if (directionalLight != null)
            {
                directionalLight.color = _curSunColor;
                directionalLight.intensity = _curSunIntensity;
            }

            if (skyMaterial != null)
            {
                if (skyMaterial.HasProperty("_TopColor")) skyMaterial.SetColor("_TopColor", _curSkyTop);
                if (skyMaterial.HasProperty("_MidColor")) skyMaterial.SetColor("_MidColor", _curSkyMid);
                if (skyMaterial.HasProperty("_HorizonColor")) skyMaterial.SetColor("_HorizonColor", _curSkyHorizon);
            }
        }
    }
}

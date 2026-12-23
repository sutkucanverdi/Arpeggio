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
        private bool _titleDusk;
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
            _titleDusk = gameObject.scene.name == GameManager.SceneMainMenu;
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
            RenderSettings.fogStartDistance = 22f;
            RenderSettings.fogEndDistance = 80f;

            GetTargets(out _curFog, out _curAmbient, out _curSkyTop, out _curSkyMid, out _curSkyHorizon, out _curSunColor, out _curSunIntensity);
            ApplyColors();
        }

        public void SetZone(SanctuaryZone zone) => _currentZone = zone;

        private SanctuaryZone? _film;

        /// <summary>A film shot brings its own light at once. Null gives the light back to the game.</summary>
        public void SetFilmLight(SanctuaryZone? zone)
        {
            _film = zone;
            GetTargets(out _curFog, out _curAmbient, out _curSkyTop, out _curSkyMid, out _curSkyHorizon, out _curSunColor, out _curSunIntensity);
            ApplyColors();
        }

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

            if (_fullBloom && !_film.HasValue)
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

            skyTop = new Color(0.12f, 0.13f, 0.25f);
            skyMid = new Color(0.40f, 0.26f, 0.36f);
            skyHor = new Color(0.76f, 0.56f, 0.52f);

            // Fog takes the color of the painting behind it, so far 3D shapes melt into the picture.
            switch (_film ?? (_titleDusk ? SanctuaryZone.KoiLanterns : _currentZone))
            {
                case SanctuaryZone.KoiLanterns: // lake at dusk, lit by lanterns
                    fog = new Color(0.42f, 0.36f, 0.56f);
                    amb = new Color(0.30f, 0.28f, 0.44f);
                    sunCol = new Color(0.98f, 0.74f, 0.70f);
                    sunInt = 1.12f;
                    break;
                case SanctuaryZone.WaterfallTemple:
                    fog = new Color(0.24f, 0.50f, 0.52f);
                    amb = new Color(0.24f, 0.36f, 0.40f);
                    sunCol = new Color(1.00f, 0.94f, 0.80f);
                    sunInt = 1.3f;
                    break;
                case SanctuaryZone.BambooPass:
                    fog = new Color(0.34f, 0.52f, 0.42f);
                    amb = new Color(0.24f, 0.34f, 0.30f);
                    sunCol = new Color(0.98f, 0.98f, 0.76f);
                    sunInt = 1.18f;
                    break;
                case SanctuaryZone.PillowTown: // lavender night
                    fog = new Color(0.40f, 0.34f, 0.62f);
                    amb = new Color(0.32f, 0.29f, 0.50f);
                    sunCol = new Color(0.86f, 0.82f, 1.00f);
                    sunInt = 1.12f;
                    break;
                case SanctuaryZone.SummitPath:
                    fog = new Color(0.32f, 0.28f, 0.54f);
                    amb = new Color(0.28f, 0.26f, 0.46f);
                    sunCol = new Color(0.84f, 0.84f, 1.00f);
                    sunInt = 1.1f;
                    break;
                case SanctuaryZone.BossSanctum:
                    fog = new Color(0.20f, 0.17f, 0.34f);
                    amb = new Color(0.20f, 0.18f, 0.32f);
                    sunCol = new Color(0.80f, 0.76f, 1.00f);
                    sunInt = 1.15f;
                    break;
                case SanctuaryZone.ElderSakura:
                    fog = new Color(0.80f, 0.50f, 0.56f); amb = new Color(0.40f, 0.30f, 0.38f); sunCol = new Color(1.00f, 0.84f, 0.74f); sunInt = 1.38f;
                    break;
                case SanctuaryZone.LanternPagoda:
                    fog = new Color(0.40f, 0.30f, 0.46f); amb = new Color(0.32f, 0.26f, 0.38f); sunCol = new Color(1.00f, 0.74f, 0.58f); sunInt = 1.0f;
                    break;
                case SanctuaryZone.EchoCaves:
                    fog = new Color(0.07f, 0.09f, 0.22f); amb = new Color(0.17f, 0.19f, 0.36f); sunCol = new Color(0.56f, 0.66f, 1.00f); sunInt = 0.34f;
                    break;
                case SanctuaryZone.BambooCrown:
                    fog = new Color(0.46f, 0.62f, 0.44f); amb = new Color(0.28f, 0.38f, 0.30f); sunCol = new Color(1.00f, 0.98f, 0.72f); sunInt = 1.34f;
                    break;
                case SanctuaryZone.MoonWall:
                    fog = new Color(0.28f, 0.28f, 0.54f); amb = new Color(0.27f, 0.27f, 0.48f); sunCol = new Color(0.80f, 0.84f, 1.00f); sunInt = 1.08f;
                    break;
                default: // Sakura Courtyard at golden hour
                    fog = new Color(0.66f, 0.44f, 0.46f);
                    amb = new Color(0.34f, 0.27f, 0.34f);
                    sunCol = new Color(1.00f, 0.86f, 0.72f);
                    sunInt = 1.32f;
                    break;
            }
            // The valley warms up with every voice that comes home.
            amb = Color.Lerp(amb, amb * 1.18f, bloomT);
            sunInt += bloomT * 0.16f;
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

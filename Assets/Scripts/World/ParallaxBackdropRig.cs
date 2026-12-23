using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Moves the large painted Ori-style backdrop quad smoothly with the camera at gentle parallax
    /// depth (0.12x X/Y offset feel), smoothly crossfades _Blend from 0 (Sanctuary Valley) to 1
    /// (Chime Waterfall Gorge) when camera.x is between 42 and 74, and supports gentle breathing
    /// drift on the live Main Menu.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class ParallaxBackdropRig : MonoBehaviour
    {
        [Header("Backdrop References")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private MeshRenderer quadRenderer;

        [Header("Parallax Positioning")]
        [SerializeField] private float backdropZ = 52f;
        [SerializeField] private float parallaxFactor = 0.12f;
        [SerializeField] private float referenceX = 64f;
        [SerializeField] private float referenceY = 6f;
        [SerializeField] private float verticalOffset = 1.4f;

        [Header("Valley -> Waterfall Gorge Crossfade")]
        [SerializeField] private bool enableScrollCrossfade = true;
        [SerializeField] private float blendStartX = 42f;
        [SerializeField] private float blendEndX = 74f;

        [System.Serializable]
        public struct Region
        {
            public float startX, endX, centerY;
            public Texture2D painting;
            public Color tint;
            public bool mirror;
        }

        [Header("Long World: One Painting Per Region")]
        [SerializeField] private Region[] regions;
        [SerializeField] private float regionBlend = 16f;

        [Header("Main Menu Breathing Drift")]
        [SerializeField] private bool enableBreathingDrift = false;
        [SerializeField] private float driftAmplitudeX = 0.9f;
        [SerializeField] private float driftAmplitudeY = 0.45f;
        [SerializeField] private float scalePulseAmount = 0.015f;

        private static readonly int BlendPropId = Shader.PropertyToID("_Blend");
        private MaterialPropertyBlock _mpb;
        private Vector3 _baseScale;
        private bool _baseScaleCaptured;

        public void Configure(
            Camera cam,
            MeshRenderer rend,
            float zDepth,
            float parallax,
            float refX,
            float refY,
            float vertOffset,
            bool crossfade,
            float startX = 42f,
            float endX = 74f,
            bool breathingDrift = false)
        {
            targetCamera = cam;
            quadRenderer = rend;
            backdropZ = zDepth;
            parallaxFactor = parallax;
            referenceX = refX;
            referenceY = refY;
            verticalOffset = vertOffset;
            enableScrollCrossfade = crossfade;
            blendStartX = startX;
            blendEndX = endX;
            enableBreathingDrift = breathingDrift;
            _baseScale = transform.localScale;
            _baseScaleCaptured = true;
        }

        public void ConfigureRegions(Region[] list) => regions = list;

        // --- Films: the camera may turn, so the painting is hung straight in front of it and slides against the turn.
        private Region? _film;
        private Vector3 _filmHome;
        private Quaternion _restRotation;

        public void BeginFilm(Texture2D painting, Color tint, bool mirror, Vector3 home)
        {
            if (!_film.HasValue) _restRotation = transform.rotation;
            _film = new Region { painting = painting, tint = tint, mirror = mirror }; _filmHome = home;
        }

        public void EndFilm()
        {
            if (!_film.HasValue) return;
            _film = null; transform.rotation = _restRotation; transform.localScale = _baseScale;
            quadRenderer.SetPropertyBlock(null); _mpb = null;
            SyncImmediate(targetCamera);
        }

        private void SyncFilm(Camera cam)
        {
            const float dist = 120f, wide = 0.78f;
            Transform c = cam.transform; float h = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.03f;
            transform.SetPositionAndRotation(c.position + c.forward * dist, c.rotation);
            transform.localScale = new Vector3(h * cam.aspect, h, 1f);
            float yaw = Mathf.DeltaAngle(0f, c.eulerAngles.y), pitch = -Mathf.DeltaAngle(0f, c.eulerAngles.x), zoom = Mathf.Min(0.96f, wide * cam.fieldOfView / 42f), room = (1f - zoom) * 0.5f;
            Vector3 p = c.position - _filmHome;
            float u = Mathf.Clamp(yaw * 0.0045f + p.x * 0.0016f, -room, room), v = Mathf.Clamp(pitch * 0.0070f + p.y * 0.0020f, -room, room); var r = _film.Value;
            var st = r.mirror ? new Vector4(-zoom, zoom, 1f - room - u, room + v) : new Vector4(zoom, zoom, room + u, room + v);
            _mpb ??= new MaterialPropertyBlock(); quadRenderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(BlendPropId, 0f); _mpb.SetTexture("_MainTex", r.painting); _mpb.SetVector("_MainTex_ST", st); _mpb.SetColor("_Tint", r.tint); quadRenderer.SetPropertyBlock(_mpb);
        }

        private void Awake()
        {
            if (quadRenderer == null) quadRenderer = GetComponent<MeshRenderer>();
            if (targetCamera == null) targetCamera = Camera.main;
            _baseScale = transform.localScale;
            _baseScaleCaptured = true;
        }

        private void Start()
        {
            SyncImmediate(targetCamera);
        }

        private void LateUpdate()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            if (_film.HasValue) { SyncFilm(targetCamera); return; }
            SyncImmediate(targetCamera);

            if (enableBreathingDrift)
            {
                if (!_baseScaleCaptured)
                {
                    _baseScale = transform.localScale;
                    _baseScaleCaptured = true;
                }

                float t = Time.time;
                Vector3 pos = transform.position;
                pos.x += Mathf.Sin(t * 0.28f) * driftAmplitudeX;
                pos.y += Mathf.Cos(t * 0.22f) * driftAmplitudeY;
                transform.position = pos;

                float pulse = 1f + (Mathf.Sin(t * 0.35f) * 0.5f + 0.5f) * scalePulseAmount;
                transform.localScale = _baseScale * pulse;
            }
        }

        private void SyncRegions(Vector3 camPos)
        {
            if (quadRenderer == null) return;
            int a = 0;
            while (a < regions.Length - 1 && camPos.x > regions[a].endX + regionBlend) a++;
            int b = Mathf.Min(a + 1, regions.Length - 1);
            float blend = a == b ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(regions[a].endX - regionBlend, regions[a].endX + regionBlend, camPos.x));

            _mpb ??= new MaterialPropertyBlock();
            quadRenderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(BlendPropId, blend);
            _mpb.SetTexture("_MainTex", regions[a].painting);
            _mpb.SetTexture("_SecondTex", regions[b].painting);
            _mpb.SetVector("_MainTex_ST", RegionOffset(regions[a], camPos));
            _mpb.SetVector("_SecondTex_ST", RegionOffset(regions[b], camPos));
            _mpb.SetColor("_Tint", Color.Lerp(regions[a].tint, regions[b].tint, blend));
            quadRenderer.SetPropertyBlock(_mpb);
        }

        /// <summary>The painting slides slowly from one side to the other while the cat crosses its region.</summary>
        private static Vector4 RegionOffset(Region r, Vector3 cam)
        {
            const float reach = 0.115f; // the quad is this much wider than the view, so its edge never shows
            float half = Mathf.Max(1f, (r.endX - r.startX) * 0.5f);
            float u = Mathf.Clamp((cam.x - (r.startX + half)) / half, -1f, 1f) * reach;
            float v = Mathf.Clamp((cam.y - r.centerY) * 0.006f, -reach, reach);
            return r.mirror ? new Vector4(-1f, 1f, 1f - u, v) : new Vector4(1f, 1f, u, v);
        }

        public void SyncImmediate(Camera cam)
        {
            if (cam == null) return;
            targetCamera = cam;
            if (quadRenderer == null) quadRenderer = GetComponent<MeshRenderer>();

            Vector3 camPos = cam.transform.position;
            float distZ = Mathf.Max(1f, backdropZ - camPos.z);

            // Account for camera pitch so the painted horizon stays centered in the frustum
            float pitchRad = cam.transform.eulerAngles.x;
            if (pitchRad > 180f) pitchRad -= 360f;
            float opticalCenterY = camPos.y - Mathf.Tan(pitchRad * Mathf.Deg2Rad) * distZ;

            if (regions != null && regions.Length > 0)
            {
                transform.position = new Vector3(camPos.x, opticalCenterY, backdropZ);
                SyncRegions(camPos);
                return;
            }

            float offsetX = -(camPos.x - referenceX) * parallaxFactor;
            float offsetY = -(camPos.y - referenceY) * parallaxFactor;

            transform.position = new Vector3(
                camPos.x + offsetX,
                opticalCenterY + verticalOffset + offsetY,
                backdropZ);

            float blend = 0f;
            if (enableScrollCrossfade)
            {
                float raw = Mathf.InverseLerp(blendStartX, blendEndX, camPos.x);
                blend = Mathf.SmoothStep(0f, 1f, raw);
            }

            if (quadRenderer != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                quadRenderer.GetPropertyBlock(_mpb);
                _mpb.SetFloat(BlendPropId, blend);
                quadRenderer.SetPropertyBlock(_mpb);
            }
        }
    }
}

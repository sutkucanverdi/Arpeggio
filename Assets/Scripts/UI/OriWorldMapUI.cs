using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// Ori-inspired translucent midnight-teal Sanctuary World Map toggled with [M] or [Tab].
    /// Features fog-of-war chamber discovery, live pulsing Samurai Cat marker, Sacred Note markers,
    /// Ability Shrine icons, Chime Bounce markers, Boss Sanctum crest, and smooth Pan & Zoom.
    /// </summary>
    public class OriWorldMapUI : MonoBehaviour
    {
        [SerializeField] private GameObject mapRoot;
        [SerializeField] private RectTransform mapContent;
        [SerializeField] private RectTransform playerMarker;
        [SerializeField] private Image[] zoneNodes = new Image[6];
        [SerializeField] private Image[] noteMarkers = new Image[4];
        [SerializeField] private Image[] shrineMarkers = new Image[3];
        [SerializeField] private Text statusFooterText;

        [Header("World-to-Map Mapping")]
        [SerializeField] private float worldMinX = -10f;
        [SerializeField] private float worldMaxX = 134f;
        [SerializeField] private float mapSpanX = 940f;
        [SerializeField] private bool isBossSanctumScene;
        [SerializeField] private float bossSceneMinX = -4f;
        [SerializeField] private float bossSceneMaxX = 34f;

        public void ConfigureBounds(float minX, float maxX, float spanX, bool bossScene = false, float bossMin = -4f, float bossMax = 34f)
        {
            worldMinX = minX;
            worldMaxX = maxX;
            mapSpanX = spanX;
            isBossSanctumScene = bossScene;
            bossSceneMinX = bossMin;
            bossSceneMaxX = bossMax;
        }

        private float _zoom = 1f;
        private Vector2 _panOffset;
        private bool _dragging;
        private Vector2 _lastMousePos;

        private static readonly Color ZoneRevealed = new Color(0.22f, 0.62f, 0.72f, 0.78f);
        private static readonly Color ZoneCurrent = new Color(0.45f, 0.92f, 1.00f, 0.95f);
        private static readonly Color ZoneHidden = new Color(0.10f, 0.14f, 0.22f, 0.32f);
        private static readonly Color NotePending = new Color(1.00f, 0.85f, 0.30f, 1.00f);
        private static readonly Color NoteCollected = new Color(0.45f, 0.95f, 0.58f, 0.45f);

        public void Bind(
            GameObject root, RectTransform content, RectTransform catMarker,
            Image[] zones, Image[] notes, Image[] shrines, Text footer)
        {
            mapRoot = root;
            mapContent = content;
            playerMarker = catMarker;
            zoneNodes = zones;
            noteMarkers = notes;
            shrineMarkers = shrines;
            statusFooterText = footer;
        }

        private bool _iconsApplied;
        private bool _hasShownOnce;

        private void Start()
        {
            EnsureIcons();
            if (mapRoot != null && !_hasShownOnce) mapRoot.SetActive(false);
        }

        private void EnsureIcons()
        {
            if (_iconsApplied) return;
            _iconsApplied = true;
            if (playerMarker != null && playerMarker.TryGetComponent<Image>(out var pm))
                pm.sprite = ProceduralUiIcons.GlowOrb;
            foreach (var n in noteMarkers) if (n != null) n.sprite = ProceduralUiIcons.NoteGlyph;
            foreach (var s in shrineMarkers) if (s != null) s.sprite = ProceduralUiIcons.Diamond;
        }

        public void SetMapVisible(bool visible)
        {
            _hasShownOnce = true;
            EnsureIcons();
            if (mapRoot != null) mapRoot.SetActive(visible);
            if (visible)
            {
                _panOffset = Vector2.zero;
                _zoom = 1f;
                RefreshMap();
            }
        }

        private void Update()
        {
            if (mapRoot == null || !mapRoot.activeSelf) return;

            HandlePanAndZoom();
            RefreshMap();

            // Gentle Ori pulse on live player marker
            if (playerMarker != null)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.16f;
                playerMarker.localScale = Vector3.one * s;
            }
        }

        private void HandlePanAndZoom()
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;

            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    _zoom = Mathf.Clamp(_zoom + Mathf.Sign(scroll) * 0.12f, 0.75f, 1.85f);

                if (mouse.leftButton.wasPressedThisFrame)
                {
                    _dragging = true;
                    _lastMousePos = mouse.position.ReadValue();
                }
                else if (mouse.leftButton.wasReleasedThisFrame)
                {
                    _dragging = false;
                }

                if (_dragging)
                {
                    Vector2 cur = mouse.position.ReadValue();
                    _panOffset += (cur - _lastMousePos);
                    _lastMousePos = cur;
                }
            }

            if (kb != null)
            {
                float panSpd = 380f * Time.unscaledDeltaTime;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) _panOffset.x += panSpd;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) _panOffset.x -= panSpd;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) _panOffset.y -= panSpd;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) _panOffset.y += panSpd;
            }

            _panOffset.x = Mathf.Clamp(_panOffset.x, -420f, 420f);
            _panOffset.y = Mathf.Clamp(_panOffset.y, -220f, 220f);

            if (mapContent != null)
            {
                mapContent.localScale = Vector3.one * _zoom;
                mapContent.anchoredPosition = _panOffset;
            }
        }

        private void RefreshMap()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            for (int i = 0; i < zoneNodes.Length && i < 6; i++)
            {
                if (zoneNodes[i] == null) continue;
                var z = (SanctuaryZone)i;
                if (gm.CurrentZone == z) zoneNodes[i].color = ZoneCurrent;
                else if (gm.IsZoneDiscovered(z)) zoneNodes[i].color = ZoneRevealed;
                else zoneNodes[i].color = ZoneHidden;
            }

            for (int i = 0; i < noteMarkers.Length && i < 4; i++)
            {
                if (noteMarkers[i] == null) continue;
                bool has = gm.HasNote((NoteId)i);
                noteMarkers[i].color = has ? NoteCollected : NotePending;
                float s = has ? 0.78f : (1f + Mathf.Sin(Time.unscaledTime * 4f + i) * 0.14f);
                noteMarkers[i].rectTransform.localScale = Vector3.one * s;
            }

            AbilityType[] abilities = { AbilityType.WindDash, AbilityType.SpiritArc, AbilityType.ChordSmash };
            for (int i = 0; i < shrineMarkers.Length && i < 3; i++)
            {
                if (shrineMarkers[i] == null) continue;
                bool unlocked = gm.IsAbilityUnlocked(abilities[i]);
                shrineMarkers[i].color = unlocked
                    ? new Color(0.35f, 0.85f, 1f, 0.35f)
                    : new Color(0.45f, 0.96f, 1f, 0.95f);
            }

            if (playerMarker != null && gm.Player != null)
            {
                if (isBossSanctumScene)
                {
                    float bt = Mathf.InverseLerp(bossSceneMinX, bossSceneMaxX, gm.Player.transform.position.x);
                    float mx = Mathf.Lerp(355f, 470f, bt);
                    float my = Mathf.Clamp(62f + (gm.Player.transform.position.y - 4.2f) * 8f, 40f, 95f);
                    playerMarker.anchoredPosition = new Vector2(mx, my);
                }
                else
                {
                    float t = Mathf.InverseLerp(worldMinX, worldMaxX, gm.Player.transform.position.x);
                    float mx = Mathf.Lerp(-mapSpanX * 0.5f, 340f, t);
                    float my = Mathf.Clamp((gm.Player.transform.position.y - 1.5f) * 14f, -70f, 85f);
                    playerMarker.anchoredPosition = new Vector2(mx, my);
                }
            }

            if (statusFooterText != null)
            {
                statusFooterText.text = $"SANCTUARY MAP   •   NOTES IN PACK: {gm.CollectedNoteCount}/4   •   DRAG / WASD PAN  •  SCROLL ZOOM  •  [M / TAB] CLOSE";
            }
        }
    }
}

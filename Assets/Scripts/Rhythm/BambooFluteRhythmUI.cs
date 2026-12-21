using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// Pre-Boss Bamboo Flute Rhythm Phase (16 Notes: Do [D], Mi [F], Sol [J], Si [K]).
    /// Styled directly after Group 6's hand-painted concept:
    /// - Lush sakura tree branch overhanging across the top.
    /// - Pink sakura petals carrying clear note names (Do, Mi, Sol, Si) gently sway & drift straight down
    ///   along faint vertical wind threads into the 4 round finger holes of Kuro-Neko's realistic bamboo flute.
    /// - Zero ugly colored lane boxes; Harmony Bar accurately fills 0% -> 100% (turns Gold at >= 75% / 12 of 16).
    /// </summary>
    public class BambooFluteRhythmUI : MonoBehaviour
    {
        public const int TotalNotes = 16;
        public const int GoldThresholdHits = 12; // 12/16 = 75.0%

        private static readonly NoteId[] SongSequence =
        {
            NoteId.Do,  NoteId.Re,  NoteId.Sol, NoteId.La,
            NoteId.Sol, NoteId.Mi,  NoteId.Do,  NoteId.Re,
            NoteId.Sol, NoteId.La,  NoteId.La,  NoteId.Sol,
            NoteId.Mi,  NoteId.Do,  NoteId.Sol, NoteId.La
        };

        private static readonly NoteId[] Pitches = { NoteId.Do, NoteId.Re, NoteId.Mi, NoteId.Sol, NoteId.La };
        private static readonly string[] LaneNoteNames = { "Do", "Re", "Mi", "Sol", "La" };
        private static readonly Color[] PetalTints =
        {
            new Color(1.00f, 0.78f, 0.88f, 0.98f), // Do: Soft Blossom Pink
            new Color(.65f, .95f, .95f),
            new Color(0.92f, 0.88f, 1.00f, 0.98f), // Mi: Moonlit Lavender Petal
            new Color(1.00f, 0.86f, 0.80f, 0.98f), // Sol: Warm Peach Sakura
            new Color(1.00f, 0.94f, 0.72f, 0.98f)  // Si: Golden Dawn Petal
        };

        // Exact X positions matching the 4 circular finger holes on Rhythm_KuroNekoFlute.png (1960x1102 at -40, -210)
        public static readonly float[] FluteHoleXs = { -160f, -65f, 19f, 131f, 219f };
        public const float BranchSpawnY = 235f;
        public const float FluteHitY = -190f;

        [SerializeField] private GameObject rootObj;
        [SerializeField] private RectTransform noteContainer;
        [SerializeField] private Image harmonyFill;
        [SerializeField] private Text harmonyHeaderText;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Image[] fluteHoleRings = new Image[4];
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitleText;
        [SerializeField] private Text resultDetailText;
        [SerializeField] private Button enterBossButton;
        [SerializeField] private Button replaySongButton;

        [Header("Timing")]
        [SerializeField] private float leadInSeconds = 1.5f;
        [SerializeField] private float beatInterval = 0.76f;
        [SerializeField] private float fallDuration = 2.15f;
        [SerializeField] private float hitWindowSeconds = 0.26f;

        private class ActivePetal
        {
            public int Lane;
            public float TargetTime;
            public float SwayPhase;
            public RectTransform RootRect;
            public RectTransform PetalImgRect;
            public bool Resolved;
        }

        private readonly List<ActivePetal> _petals = new List<ActivePetal>();
        private readonly float[] _holeFlashTimers = new float[5];

        private bool _isPlayingSong;
        private bool _isShowingResult;
        private float _songTime;
        private int _hits;
        private int _resolvedCount;
        private float _feedbackTimer;
        private Font _uiFont;
        private Action<int, bool> _onFinished;

        public bool IsOpen => rootObj != null && rootObj.activeSelf;

        public void BindUI(
            GameObject root, RectTransform container, Image barFill, Text headerTxt, Text fbTxt,
            Image[] holeRings, GameObject resPanel, Text resTitle, Text resDetail,
            Button enterBtn, Button replayBtn)
        {
            rootObj = root;
            noteContainer = container;
            harmonyFill = barFill;
            harmonyHeaderText = headerTxt;
            feedbackText = fbTxt;
            fluteHoleRings = holeRings;
            resultPanel = resPanel;
            resultTitleText = resTitle;
            resultDetailText = resDetail;
            enterBossButton = enterBtn;
            replaySongButton = replayBtn;
        }

        private void Awake()
        {
            // Adapt the shipped four-lane scene in memory. Rebuilt scenes already have five.
            if (fluteHoleRings != null && fluteHoleRings.Length == 4 && fluteHoleRings[0] != null)
            {
                Transform parent = fluteHoleRings[0].transform.parent;
                var rings = new Image[5];
                string[] keys = { "D", "F", "Space", "J", "K" };
                foreach (string prefix in new[] { "WindThread_", "FluteHoleRing_", "HoleTick_", "HoleLabel_" })
                {
                    var source = parent.Find(prefix + "0") as RectTransform;
                    if (source == null) continue;
                    for (int i = 0; i < 5; ++i)
                    {
                        var item = i == 4 ? Instantiate(source, parent, false) : parent.Find(prefix + i) as RectTransform;
                        if (item == null) continue;
                        item.name = prefix + i;
                        item.anchoredPosition = new Vector2(FluteHoleXs[i], item.anchoredPosition.y);
                        if (prefix == "FluteHoleRing_") rings[i] = item.GetComponent<Image>();
                        if (prefix == "HoleLabel_") item.GetComponent<Text>().text = LaneNoteNames[i] + "\n[" + keys[i] + "]";
                    }
                }
                fluteHoleRings = rings;
            }
            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // CRITICAL: Unity Image.Type.Filled requires a non-null Sprite to respect fillAmount!
            if (harmonyFill != null)
            {
                harmonyFill.sprite = ProceduralUiIcons.WhiteRect;
                harmonyFill.type = Image.Type.Filled;
                harmonyFill.fillMethod = Image.FillMethod.Horizontal;
                harmonyFill.fillOrigin = 0;
                harmonyFill.fillAmount = 0f;
            }
            if (fluteHoleRings != null)
            {
                for (int i = 0; i < fluteHoleRings.Length; i++)
                {
                    if (fluteHoleRings[i] != null)
                    {
                        fluteHoleRings[i].sprite = ProceduralUiIcons.SoftRing;
                        fluteHoleRings[i].color = new Color(1f, 0.92f, 0.72f, 0.48f);
                    }
                }
            }
            if (rootObj != null && _onFinished == null) rootObj.SetActive(false);
            if (resultPanel != null) resultPanel.SetActive(false);
            if (enterBossButton != null) enterBossButton.onClick.AddListener(ConfirmEnterBoss);
            if (replaySongButton != null) replaySongButton.onClick.AddListener(RestartSong);
        }

        public void BeginRhythmPhase(Action<int, bool> onComplete)
        {
            _onFinished = onComplete;
            if (rootObj != null) rootObj.SetActive(true);
            RestartSong();
        }

        public void RestartSong()
        {
            ClearPetals();
            _hits = 0;
            _resolvedCount = 0;
            _songTime = -3f;
            _isPlayingSong = true;
            _isShowingResult = false;
            if (resultPanel != null) resultPanel.SetActive(false);
            if (feedbackText != null)
            {
                feedbackText.text = "Catch each falling sakura petal on the bamboo flute: D (Do) • F (Re) • Space (Mi) • J (Sol) • K (La)";
                feedbackText.color = new Color(1f, 0.94f, 0.84f);
            }
            _feedbackTimer = 2.4f;

            for (int i = 0; i < SongSequence.Length; i++)
            {
                int lane = Array.IndexOf(Pitches, SongSequence[i]);
                float targetTime = leadInSeconds + i * beatInterval;
                var petal = CreateSakuraNotePetal(lane, i);
                petal.TargetTime = targetTime;
                petal.SwayPhase = i * 1.35f;
                petal.RootRect.gameObject.SetActive(false);
                _petals.Add(petal);
            }

            UpdateHarmonyBarUI();
        }

        private ActivePetal CreateSakuraNotePetal(int lane, int index)
        {
            var rootGo = new GameObject($"SakuraNote_{index}_{LaneNoteNames[lane]}");
            rootGo.transform.SetParent(noteContainer, false);
            var rootRt = rootGo.AddComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.sizeDelta = new Vector2(84f, 64f);
            rootRt.anchoredPosition = new Vector2(FluteHoleXs[lane], BranchSpawnY + 60f);

            // Delicate painted pink Sakura Petal icon
            var petalGo = new GameObject("PetalSprite");
            petalGo.transform.SetParent(rootGo.transform, false);
            var petalRt = petalGo.AddComponent<RectTransform>();
            petalRt.anchorMin = new Vector2(0.5f, 0.5f);
            petalRt.anchorMax = new Vector2(0.5f, 0.5f);
            petalRt.sizeDelta = new Vector2(54f, 54f);
            petalRt.anchoredPosition = Vector2.zero;

            var pImg = petalGo.AddComponent<Image>();
            pImg.sprite = ProceduralUiIcons.Petal;
            pImg.color = PetalTints[lane];
            pImg.raycastTarget = false;

            // Crisp floating Note Name beside/over the sakura petal
            var txtGo = new GameObject("NoteTag");
            txtGo.transform.SetParent(rootGo.transform, false);
            var trt = txtGo.AddComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 0.5f);
            trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.sizeDelta = new Vector2(78f, 34f);
            trt.anchoredPosition = new Vector2(0f, 0f);

            var txt = txtGo.AddComponent<Text>();
            txt.font = _uiFont;
            txt.fontSize = 22;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.18f, 0.08f, 0.14f, 1f);
            txt.text = LaneNoteNames[lane];
            txt.raycastTarget = false;

            var outline = txtGo.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.96f, 0.98f, 0.92f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            rootGo.SetActive(false);
            return new ActivePetal { Lane = lane, RootRect = rootRt, PetalImgRect = petalRt, Resolved = false };
        }

        private void Update()
        {
            if (!IsOpen) return;

            float dt = Time.unscaledDeltaTime;
            var kb = Keyboard.current;

            if (_feedbackTimer > 0f)
            {
                _feedbackTimer -= dt;
                if (_feedbackTimer <= 0f && feedbackText != null && _isPlayingSong)
                    feedbackText.text = string.Empty;
            }

            for (int l = 0; l < 5; l++)
            {
                if (_holeFlashTimers[l] > 0f)
                {
                    _holeFlashTimers[l] -= dt;
                    if (fluteHoleRings != null && l < fluteHoleRings.Length && fluteHoleRings[l] != null)
                    {
                        float t = Mathf.Clamp01(_holeFlashTimers[l] / 0.22f);
                        fluteHoleRings[l].color = Color.Lerp(new Color(1f, 0.92f, 0.72f, 0.48f), new Color(1f, 0.88f, 0.35f, 1f), t);
                        fluteHoleRings[l].rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.48f, t);
                    }
                }
            }

            if (_isShowingResult)
            {
                if (kb != null)
                {
                    if (kb.rKey.wasPressedThisFrame) RestartSong();
                    else if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) ConfirmEnterBoss();
                }
                return;
            }

            if (!_isPlayingSong) return;

            _songTime += dt;
            if (_songTime < 0f)
            {
                if (feedbackText != null) feedbackText.text = Mathf.CeilToInt(-_songTime).ToString();
                return;
            }
            if (_songTime < dt) ShowFeedback("Ready!", Color.white);

            if (kb != null)
            {
                if (kb.dKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame) HandleLanePress(0);
                if (kb.fKey.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame) HandleLanePress(1);
                if (kb.spaceKey.wasPressedThisFrame || kb.digit3Key.wasPressedThisFrame) HandleLanePress(2);
                if (kb.jKey.wasPressedThisFrame || kb.digit4Key.wasPressedThisFrame) HandleLanePress(3);
                if (kb.kKey.wasPressedThisFrame || kb.digit5Key.wasPressedThisFrame) HandleLanePress(4);
            }

            for (int i = 0; i < _petals.Count; i++)
            {
                var p = _petals[i];
                if (p.Resolved) continue;

                float timeUntilHit = p.TargetTime - _songTime;
                if (timeUntilHit > fallDuration)
                {
                    if (p.RootRect.gameObject.activeSelf) p.RootRect.gameObject.SetActive(false);
                    continue;
                }

                if (!p.RootRect.gameObject.activeSelf) p.RootRect.gameObject.SetActive(true);
                float progress = 1f - (timeUntilHit / fallDuration);
                float y = Mathf.Lerp(BranchSpawnY, FluteHitY, progress);
                // Gentle falling sakura sway that settles cleanly onto the flute hole at progress -> 1!
                float swayAmp = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI) * 9f;
                float swayX = Mathf.Sin(_songTime * 4.2f + p.SwayPhase) * swayAmp;
                p.RootRect.anchoredPosition = new Vector2(FluteHoleXs[p.Lane] + swayX, y);
                if (p.PetalImgRect != null)
                {
                    float tilt = Mathf.Sin(_songTime * 3.8f + p.SwayPhase) * 20f;
                    p.PetalImgRect.localRotation = Quaternion.Euler(0f, 0f, tilt);
                }

                if (timeUntilHit < -hitWindowSeconds)
                {
                    p.Resolved = true;
                    _resolvedCount++;
                    p.RootRect.gameObject.SetActive(false);
                    ShowFeedback("Petal drifted past (+0)", new Color(0.95f, 0.62f, 0.66f));
                }
            }

            if (_resolvedCount >= TotalNotes)
            {
                FinishSong();
            }
        }

        private void HandleLanePress(int lane)
        {
            _holeFlashTimers[lane] = 0.22f;

            ActivePetal best = null;
            float bestAbsDiff = float.MaxValue;
            for (int i = 0; i < _petals.Count; i++)
            {
                var p = _petals[i];
                if (p.Resolved || p.Lane != lane) continue;
                float diff = Mathf.Abs(p.TargetTime - _songTime);
                if (diff <= hitWindowSeconds && diff < bestAbsDiff)
                {
                    bestAbsDiff = diff;
                    best = p;
                }
            }

            if (best != null)
            {
                best.Resolved = true;
                _resolvedCount++;
                _hits++;
                best.RootRect.gameObject.SetActive(false);
                ArpeggioMusicManager.Instance?.PlayNoteTone(Pitches[lane], 0.95f);
                UpdateHarmonyBarUI();
                ShowFeedback(bestAbsDiff < 0.11f ? $"PURE HARMONY — {LaneNoteNames[lane]}! (+1)" : $"HARMONY — {LaneNoteNames[lane]} (+1)", new Color(1f, 0.90f, 0.45f));
            }
            else
            {
                ArpeggioMusicManager.Instance?.PlayNoteTone(Pitches[lane], 0.35f);
                ShowFeedback("Off-beat note (+0)", new Color(0.88f, 0.78f, 0.62f));
            }
        }

        private void UpdateHarmonyBarUI()
        {
            float ratio = Mathf.Clamp01((float)_hits / TotalNotes);
            int pct = Mathf.RoundToInt(ratio * 100f);
            bool gold = _hits >= GoldThresholdHits;

            if (harmonyFill != null)
            {
                harmonyFill.fillAmount = ratio;
                harmonyFill.color = gold ? new Color(1f, 0.84f, 0.24f, 1f) : new Color(0.96f, 0.56f, 0.76f, 1f);
            }
            if (harmonyHeaderText != null)
            {
                harmonyHeaderText.text = gold
                    ? $"HARMONY BAR: {_hits}/{TotalNotes} ({pct}%) — GOLDEN HARMONY! SILENCE ARMOR CRACKING!"
                    : $"HARMONY BAR: {_hits}/{TotalNotes} ({pct}%)  •  Reach 75% (12/16) to Shatter Silence Armor";
            }
        }

        private void ShowFeedback(string msg, Color col)
        {
            if (feedbackText == null) return;
            feedbackText.text = msg;
            feedbackText.color = col;
            _feedbackTimer = 0.85f;
        }

        private void FinishSong()
        {
            _isPlayingSong = false;
            _isShowingResult = true;
            ClearPetals();

            bool gold = _hits >= GoldThresholdHits;
            int pct = Mathf.RoundToInt(((float)_hits / TotalNotes) * 100f);

            if (gold)
                ArpeggioMusicManager.Instance?.PlayGateUnseal();
            else
                ArpeggioMusicManager.Instance?.PlayShrineChime();

            if (resultPanel != null) resultPanel.SetActive(true);
            if (resultTitleText != null)
            {
                resultTitleText.text = gold
                    ? $"FULL GOLDEN HARMONY!  ({_hits}/{TotalNotes} — {pct}%)"
                    : $"PARTIAL HARMONY  ({_hits}/{TotalNotes} — {pct}%)";
                resultTitleText.color = gold ? new Color(1f, 0.86f, 0.32f) : new Color(0.86f, 0.90f, 1f);
            }
            if (resultDetailText != null)
            {
                resultDetailText.text = gold
                    ? "• Guardian of Silence's Silence Armor SHATTERED (Starts at 0 Shield!)\n• Kuro-Neko enters the duel with FULL 5/5 Energy\n• Harmonic Critical Hit doubled: 25% -> 50% (1d4: 3 or 4)!\n\n[SPACE] Enter Boss Duel   |   [R] Replay Flute Song"
                    : "• The Sanctum Gate opens (never locked!)\n• Guardian of Silence keeps 4-HP Silence Armor (break with Chord Smash [Q])\n• Kuro-Neko fights with normal 25% Harmonic Crit chance\n\n[SPACE] Enter Boss Duel   |   [R] Replay Flute Song";
            }
        }

        private void ConfirmEnterBoss()
        {
            if (!_isShowingResult) return;
            bool gold = _hits >= GoldThresholdHits;
            int hits = _hits;
            _isShowingResult = false;
            if (resultPanel != null) resultPanel.SetActive(false);
            if (rootObj != null) rootObj.SetActive(false);
            _onFinished?.Invoke(hits, gold);
        }

        private void ClearPetals()
        {
            for (int i = 0; i < _petals.Count; i++)
            {
                if (_petals[i].RootRect != null) Destroy(_petals[i].RootRect.gameObject);
            }
            _petals.Clear();
        }
    }
}

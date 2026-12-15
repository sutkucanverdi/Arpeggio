using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// Pre-Boss Guitar Hero-style 4-Lane Bamboo Flute Rhythm Phase (16 Notes: Do [D], Mi [F], Sol [J], Si [K]).
    /// Zero music-theory prerequisite: note names are printed on both falling sakura/note chips and bottom flute holes.
    /// Reaching >= 75% (12/16) charges Full Golden Harmony: shatters Boss Silence Armor (0 Shield),
    /// grants 5/5 Energy, and doubles Kuro-Neko's Harmonic Critical Hit chance from 25% -> 50%.
    /// Missing notes gives +0 and NEVER halts or softlocks the player; [R] lets the player replay before fighting.
    /// </summary>
    public class BambooFluteRhythmUI : MonoBehaviour
    {
        public const int TotalNotes = 16;
        public const int GoldThresholdHits = 12; // 12/16 = 75.0%

        private static readonly NoteId[] SongSequence =
        {
            NoteId.Do,  NoteId.Mi,  NoteId.Sol, NoteId.Si,
            NoteId.Sol, NoteId.Mi,  NoteId.Do,  NoteId.Mi,
            NoteId.Sol, NoteId.Si,  NoteId.Si,  NoteId.Sol,
            NoteId.Mi,  NoteId.Do,  NoteId.Sol, NoteId.Si
        };

        private static readonly string[] LaneNoteNames = { "Do", "Mi", "Sol", "Si" };
        private static readonly string[] LaneKeyLabels = { "[D]", "[F]", "[J]", "[K]" };
        private static readonly Color[] LaneColors =
        {
            new Color(0.95f, 0.45f, 0.72f, 0.96f), // Do: Sakura Pink
            new Color(0.24f, 0.76f, 0.98f, 0.96f), // Mi: Sky Cyan
            new Color(0.22f, 0.84f, 0.48f, 0.96f), // Sol: Jade Green
            new Color(0.98f, 0.80f, 0.22f, 0.96f)  // Si: Golden Amber
        };

        [SerializeField] private GameObject rootObj;
        [SerializeField] private RectTransform noteContainer;
        [SerializeField] private Image harmonyFill;
        [SerializeField] private Text harmonyHeaderText;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Image[] fluteHoleImages = new Image[4];
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitleText;
        [SerializeField] private Text resultDetailText;
        [SerializeField] private Button enterBossButton;
        [SerializeField] private Button replaySongButton;

        [Header("Timing")]
        [SerializeField] private float leadInSeconds = 1.4f;
        [SerializeField] private float beatInterval = 0.72f;
        [SerializeField] private float fallDuration = 2.0f;
        [SerializeField] private float hitWindowSeconds = 0.24f;

        private class ActiveChip
        {
            public int Lane;
            public float TargetTime;
            public RectTransform Rect;
            public bool Resolved;
        }

        private readonly List<ActiveChip> _chips = new List<ActiveChip>();
        private readonly float[] _holeFlashTimers = new float[4];

        private bool _isPlayingSong;
        private bool _isShowingResult;
        private float _songTime;
        private int _hits;
        private int _resolvedCount;
        private float _feedbackTimer;
        private Font _uiFont;
        private Action<int, bool> _onFinished;

        private const float SpawnY = 260f;
        private const float HitLineY = -220f;
        private static readonly float[] LaneXs = { -255f, -85f, 85f, 255f };

        public bool IsOpen => rootObj != null && rootObj.activeSelf;

        public void BindUI(
            GameObject root, RectTransform container, Image barFill, Text headerTxt, Text fbTxt,
            Image[] holeImgs, GameObject resPanel, Text resTitle, Text resDetail,
            Button enterBtn, Button replayBtn)
        {
            rootObj = root;
            noteContainer = container;
            harmonyFill = barFill;
            harmonyHeaderText = headerTxt;
            feedbackText = fbTxt;
            fluteHoleImages = holeImgs;
            resultPanel = resPanel;
            resultTitleText = resTitle;
            resultDetailText = resDetail;
            enterBossButton = enterBtn;
            replaySongButton = replayBtn;
        }

        private void Awake()
        {
            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (rootObj != null) rootObj.SetActive(false);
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
            ClearChips();
            _hits = 0;
            _resolvedCount = 0;
            _songTime = 0f;
            _isPlayingSong = true;
            _isShowingResult = false;
            if (resultPanel != null) resultPanel.SetActive(false);
            if (feedbackText != null) feedbackText.text = "Match falling notes: D (Do) • F (Mi) • J (Sol) • K (Si)";
            _feedbackTimer = 2.0f;

            for (int i = 0; i < SongSequence.Length; i++)
            {
                int lane = (int)SongSequence[i];
                float targetTime = leadInSeconds + i * beatInterval;
                var chipRect = CreateNoteChip(lane, i);
                _chips.Add(new ActiveChip { Lane = lane, TargetTime = targetTime, Rect = chipRect, Resolved = false });
            }

            UpdateHarmonyBarUI();
        }

        private RectTransform CreateNoteChip(int lane, int index)
        {
            var go = new GameObject($"FluteChip_{index}_{LaneNoteNames[lane]}");
            go.transform.SetParent(noteContainer, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(126f, 44f);
            rt.anchoredPosition = new Vector2(LaneXs[lane], SpawnY + 120f);

            var img = go.AddComponent<Image>();
            img.color = LaneColors[lane];

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            var trt = txtGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            var txt = txtGo.AddComponent<Text>();
            txt.font = _uiFont;
            txt.fontSize = 21;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = lane == 3 ? new Color(0.10f, 0.08f, 0.05f) : Color.white;
            txt.text = $"{LaneNoteNames[lane]} {LaneKeyLabels[lane]}";

            go.SetActive(false);
            return rt;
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

            for (int l = 0; l < 4; l++)
            {
                if (_holeFlashTimers[l] > 0f)
                {
                    _holeFlashTimers[l] -= dt;
                    if (fluteHoleImages != null && l < fluteHoleImages.Length && fluteHoleImages[l] != null)
                    {
                        fluteHoleImages[l].color = _holeFlashTimers[l] > 0f
                            ? new Color(1f, 0.92f, 0.45f, 1f)
                            : new Color(0.96f, 0.95f, 0.92f, 0.95f);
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

            // Read 4 Flute Keys: D (Do), F (Mi), J (Sol), K (Si)
            if (kb != null)
            {
                if (kb.dKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame) HandleLanePress(0);
                if (kb.fKey.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame) HandleLanePress(1);
                if (kb.jKey.wasPressedThisFrame || kb.digit3Key.wasPressedThisFrame) HandleLanePress(2);
                if (kb.kKey.wasPressedThisFrame || kb.digit4Key.wasPressedThisFrame) HandleLanePress(3);
            }

            // Animate falling note chips & resolve misses cleanly (never stops!)
            for (int i = 0; i < _chips.Count; i++)
            {
                var chip = _chips[i];
                if (chip.Resolved) continue;

                float timeUntilHit = chip.TargetTime - _songTime;
                if (timeUntilHit > fallDuration)
                {
                    if (chip.Rect.gameObject.activeSelf) chip.Rect.gameObject.SetActive(false);
                    continue;
                }

                if (!chip.Rect.gameObject.activeSelf) chip.Rect.gameObject.SetActive(true);
                float progress = 1f - (timeUntilHit / fallDuration);
                float y = Mathf.Lerp(SpawnY, HitLineY, progress);
                chip.Rect.anchoredPosition = new Vector2(LaneXs[chip.Lane], y);

                if (timeUntilHit < -hitWindowSeconds)
                {
                    chip.Resolved = true;
                    _resolvedCount++;
                    chip.Rect.gameObject.SetActive(false);
                    ShowFeedback("MISS (+0)", new Color(0.95f, 0.55f, 0.58f));
                }
            }

            if (_resolvedCount >= TotalNotes)
            {
                FinishSong();
            }
        }

        private void HandleLanePress(int lane)
        {
            _holeFlashTimers[lane] = 0.16f;
            if (fluteHoleImages != null && lane < fluteHoleImages.Length && fluteHoleImages[lane] != null)
                fluteHoleImages[lane].color = new Color(1f, 0.92f, 0.45f, 1f);

            ActiveChip best = null;
            float bestAbsDiff = float.MaxValue;
            for (int i = 0; i < _chips.Count; i++)
            {
                var c = _chips[i];
                if (c.Resolved || c.Lane != lane) continue;
                float diff = Mathf.Abs(c.TargetTime - _songTime);
                if (diff <= hitWindowSeconds && diff < bestAbsDiff)
                {
                    bestAbsDiff = diff;
                    best = c;
                }
            }

            if (best != null)
            {
                best.Resolved = true;
                _resolvedCount++;
                _hits++;
                best.Rect.gameObject.SetActive(false);
                ArpeggioMusicManager.Instance?.PlayNoteTone((NoteId)lane, 0.95f);
                UpdateHarmonyBarUI();
                ShowFeedback(bestAbsDiff < 0.10f ? $"PERFECT {LaneNoteNames[lane]}! (+1)" : $"GOOD {LaneNoteNames[lane]}! (+1)", new Color(0.55f, 1f, 0.65f));
            }
            else
            {
                ArpeggioMusicManager.Instance?.PlayNoteTone((NoteId)lane, 0.35f);
                ShowFeedback("Early / Off-Beat (+0)", new Color(0.92f, 0.78f, 0.52f));
            }
        }

        private void UpdateHarmonyBarUI()
        {
            float ratio = (float)_hits / TotalNotes;
            int pct = Mathf.RoundToInt(ratio * 100f);
            bool gold = _hits >= GoldThresholdHits;

            if (harmonyFill != null)
            {
                harmonyFill.fillAmount = ratio;
                harmonyFill.color = gold ? new Color(1f, 0.84f, 0.22f) : new Color(0.36f, 0.84f, 0.96f);
            }
            if (harmonyHeaderText != null)
            {
                harmonyHeaderText.text = gold
                    ? $"HARMONY BAR: {_hits}/{TotalNotes} ({pct}%) — FULL GOLDEN HARMONY!"
                    : $"HARMONY BAR: {_hits}/{TotalNotes} ({pct}%)  |  Goal: 75% (12/16) to Shatter Silence Armor";
            }
        }

        private void ShowFeedback(string msg, Color col)
        {
            if (feedbackText == null) return;
            feedbackText.text = msg;
            feedbackText.color = col;
            _feedbackTimer = 0.75f;
        }

        private void FinishSong()
        {
            _isPlayingSong = false;
            _isShowingResult = true;
            ClearChips();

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
                resultTitleText.color = gold ? new Color(1f, 0.86f, 0.32f) : new Color(0.76f, 0.88f, 1f);
            }
            if (resultDetailText != null)
            {
                resultDetailText.text = gold
                    ? "• Guardian of Silence's Silence Armor SHATTERED (Starts at 0 Shield!)\n• Kuro-Neko begins with FULL 5/5 Energy\n• Harmonic Critical Hit chance doubled: 25% -> 50% (1d4: 3 or 4)!\n\n[SPACE] Enter Boss Duel   |   [R] Replay Flute Song"
                    : "• The Sanctum Gate opens (never locked!)\n• Guardian of Silence keeps 4-HP Silence Armor active (break with Chord Smash [Q])\n• Kuro-Neko fights with normal 25% Harmonic Crit chance (1d4: 4)\n\n[SPACE] Enter Boss Duel   |   [R] Replay Flute Song";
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

        private void ClearChips()
        {
            for (int i = 0; i < _chips.Count; i++)
            {
                if (_chips[i].Rect != null) Destroy(_chips[i].Rect.gameObject);
            }
            _chips.Clear();
        }
    }
}
